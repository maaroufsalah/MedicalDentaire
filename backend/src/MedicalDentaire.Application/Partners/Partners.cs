using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Partners;
using MedicalDentaire.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Partners;

public sealed record ContactDto(Guid? Id, string Name, string? Role, string? Phone, string? Email);

public sealed record AddressDto(Guid? Id, AddressKind Kind, string Line1, string? Line2, string City, string? PostalCode, string Country);

public sealed record PartnerDto(
    Guid? Id, string? Code, string Name, string? Ice, string? IdentifiantFiscal, string? Rc, string? Email, string? Phone, string? City,
    Guid? PaymentTermId, string? PaymentTermName, string? Notes, bool IsActive,
    CustomerType? Type, Guid? PriceListId, string? PriceListName, decimal CreditLimit,
    IReadOnlyList<ContactDto> Contacts, IReadOnlyList<AddressDto> Addresses);

public sealed record PartnerRow(Guid Id, string Code, string Name, CustomerType? Type, string? Ice, string? Phone, string? Email, string? City, bool IsActive, decimal Balance);

public enum PartnerKind { Customer, Supplier }

public sealed record ListPartners(PartnerKind Kind, PageRequest Page, CustomerType? Type, bool? Active) : IQuery<PagedResult<PartnerRow>>;

public sealed record GetPartner(PartnerKind Kind, Guid Id) : IQuery<PartnerDto>;

public sealed record SavePartner(PartnerKind Kind, PartnerDto Partner) : ICommand<PartnerDto>;

public sealed record DeletePartner(PartnerKind Kind, Guid Id) : ICommand<Unit>;

public sealed record TypePriceListDto(CustomerType Type, Guid? PriceListId);

public sealed record ListTypePriceLists : IQuery<IReadOnlyList<TypePriceListDto>>;

public sealed record SaveTypePriceLists(IReadOnlyList<TypePriceListDto> Items) : ICommand<IReadOnlyList<TypePriceListDto>>;

internal sealed class SavePartnerValidator : AbstractValidator<SavePartner>
{
    public SavePartnerValidator()
    {
        RuleFor(x => x.Partner.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Partner.Code).MaximumLength(30);
        RuleFor(x => x.Partner.Ice).Ice();
        RuleFor(x => x.Partner.IdentifiantFiscal).MaximumLength(20);
        RuleFor(x => x.Partner.Rc).MaximumLength(50);
        RuleFor(x => x.Partner.Email).OptionalEmail();
        RuleFor(x => x.Partner.Phone).Phone();
        RuleFor(x => x.Partner.City).MaximumLength(100);
        RuleFor(x => x.Partner.Notes).MaximumLength(ValidationRules.Text);
        RuleFor(x => x.Partner.Type).NotNull().When(x => x.Kind == PartnerKind.Customer);
        RuleFor(x => x.Partner.CreditLimit).GreaterThanOrEqualTo(0);
        RuleForEach(x => x.Partner.Contacts).ChildRules(c =>
        {
            c.RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
            c.RuleFor(x => x.Role).MaximumLength(100);
            c.RuleFor(x => x.Phone).Phone();
            c.RuleFor(x => x.Email).OptionalEmail();
        });
        RuleForEach(x => x.Partner.Addresses).ChildRules(a =>
        {
            a.RuleFor(x => x.Line1).NotEmpty().MaximumLength(200);
            a.RuleFor(x => x.Line2).MaximumLength(200);
            a.RuleFor(x => x.City).NotEmpty().MaximumLength(100);
            a.RuleFor(x => x.PostalCode).MaximumLength(10);
            a.RuleFor(x => x.Country).NotEmpty().Length(2);
        });
    }
}

internal sealed class SaveTypePriceListsValidator : AbstractValidator<SaveTypePriceLists>
{
    public SaveTypePriceListsValidator()
    {
        RuleForEach(x => x.Items).ChildRules(i => i.RuleFor(x => x.Type).IsInEnum());
        RuleFor(x => x.Items).Must(i => i.Select(x => x.Type).Distinct().Count() == i.Count)
            .WithErrorCode(ValidationCodes.DuplicateEntries).WithMessage("A customer type appears twice.");
    }
}

/// <summary>Price list applying to a customer: its own, else its type's, else the default list.</summary>
public interface ICustomerPricing
{
    Task<Guid?> PriceListForAsync(Guid customerId, CancellationToken cancellationToken);
}

internal sealed class CustomerPricing(IAppDbContext db) : ICustomerPricing
{
    // Scoped service: one request (e.g. a counter sale pricing its cart, then saving the order) asks several times.
    private readonly Dictionary<Guid, Guid?> _resolved = [];

    public async Task<Guid?> PriceListForAsync(Guid customerId, CancellationToken ct)
    {
        if (_resolved.TryGetValue(customerId, out var known)) return known;
        return _resolved[customerId] = await LookupAsync(customerId, ct);
    }

    private async Task<Guid?> LookupAsync(Guid customerId, CancellationToken ct)
    {
        // Own list, else the list of the customer type, else the default list: one query.
        var customer = await db.Customers.AsNoTracking().Where(c => c.Id == customerId)
            .Select(c => new
            {
                PriceListId = c.PriceListId
                    ?? db.CustomerTypePriceLists.Where(m => m.CustomerType == c.Type).Select(m => (Guid?)m.PriceListId).FirstOrDefault()
                    ?? db.PriceLists.Where(p => p.IsDefault).Select(p => (Guid?)p.Id).FirstOrDefault(),
            }).FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Customer", customerId);
        return customer.PriceListId;
    }
}

internal sealed partial class PartnerHandlers(IAppDbContext db, INumberSequence numbers, IAuditTrail audit)
    : IQueryHandler<ListPartners, PagedResult<PartnerRow>>, IQueryHandler<GetPartner, PartnerDto>, ICommandHandler<SavePartner, PartnerDto>,
        ICommandHandler<DeletePartner, Unit>, IQueryHandler<ListTypePriceLists, IReadOnlyList<TypePriceListDto>>,
        ICommandHandler<SaveTypePriceLists, IReadOnlyList<TypePriceListDto>>
{
    public async Task<PagedResult<PartnerRow>> Handle(ListPartners q, CancellationToken ct)
    {
        var like = q.Page.Like;
        PagedResult<PartnerRow> page;
        if (q.Kind == PartnerKind.Customer)
        {
            var src = db.Customers.AsNoTracking();
            if (q.Type is { } type) src = src.Where(c => c.Type == type);
            if (q.Active is { } active) src = src.Where(c => c.IsActive == active);
            if (like != null) src = src.Where(c => EF.Functions.ILike(c.Name, like) || EF.Functions.ILike(c.Code, like) || (c.Ice != null && EF.Functions.ILike(c.Ice, like))
                || (c.Phone != null && EF.Functions.ILike(c.Phone, like)) || (c.Email != null && EF.Functions.ILike(c.Email, like)));
            page = await (q.Page.Descending ? src.OrderByDescending(c => c.Name) : src.OrderBy(c => c.Name))
                .Select(c => new PartnerRow(c.Id, c.Code, c.Name, c.Type, c.Ice, c.Phone, c.Email, c.City, c.IsActive, 0)).ToPageAsync(q.Page, ct);
        }
        else
        {
            var src = db.Suppliers.AsNoTracking();
            if (q.Active is { } active) src = src.Where(c => c.IsActive == active);
            if (like != null) src = src.Where(c => EF.Functions.ILike(c.Name, like) || EF.Functions.ILike(c.Code, like) || (c.Ice != null && EF.Functions.ILike(c.Ice, like)));
            page = await (q.Page.Descending ? src.OrderByDescending(c => c.Name) : src.OrderBy(c => c.Name))
                .Select(c => new PartnerRow(c.Id, c.Code, c.Name, null, c.Ice, c.Phone, c.Email, c.City, c.IsActive, 0)).ToPageAsync(q.Page, ct);
        }

        var balances = await BalancesAsync(q.Kind, page.Items.Select(r => r.Id).ToList(), ct);
        return page with { Items = page.Items.Select(r => r with { Balance = balances.GetValueOrDefault(r.Id) }).ToList() };
    }

    /// <summary>Open balance per partner (invoices − credit notes − allocated payments); filled in by the payments module.</summary>
    private partial Task<Dictionary<Guid, decimal>> BalancesAsync(PartnerKind kind, List<Guid> ids, CancellationToken ct);

    public async Task<PartnerDto> Handle(GetPartner q, CancellationToken ct)
    {
        if (q.Kind == PartnerKind.Customer)
        {
            var c = await db.Customers.AsNoTracking().Include(x => x.Contacts).Include(x => x.Addresses).Include(x => x.PriceList).Include(x => x.PaymentTerm)
                .AsSplitQuery().FirstOrDefaultAsync(x => x.Id == q.Id, ct) ?? throw new NotFoundException("Customer", q.Id);
            return ToDto(c, c.Type, c.PriceListId, c.PriceList?.Name, c.CreditLimit, c.Contacts, c.Addresses);
        }

        var s = await db.Suppliers.AsNoTracking().Include(x => x.Contacts).Include(x => x.Addresses).Include(x => x.PaymentTerm)
            .AsSplitQuery().FirstOrDefaultAsync(x => x.Id == q.Id, ct) ?? throw new NotFoundException("Supplier", q.Id);
        return ToDto(s, null, null, null, 0, s.Contacts, s.Addresses);
    }

    public async Task<PartnerDto> Handle(SavePartner c, CancellationToken ct)
    {
        var p = c.Partner;
        Partner entity;
        List<Contact> contacts;
        List<Address> addresses;
        if (c.Kind == PartnerKind.Customer)
        {
            var customer = p.Id is { } id
                ? await db.Customers.Include(x => x.Contacts).Include(x => x.Addresses).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Customer", id)
                : db.Customers.Add(new Customer { Code = await numbers.NextAsync(DocumentType.Customer, new DateOnly(1, 1, 1), ct) }).Entity;
            customer.Type = p.Type!.Value;
            customer.PriceListId = p.PriceListId;
            customer.CreditLimit = p.CreditLimit;
            (entity, contacts, addresses) = (customer, customer.Contacts, customer.Addresses);
        }
        else
        {
            var supplier = p.Id is { } id
                ? await db.Suppliers.Include(x => x.Contacts).Include(x => x.Addresses).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Supplier", id)
                : db.Suppliers.Add(new Supplier { Code = await numbers.NextAsync(DocumentType.Supplier, new DateOnly(1, 1, 1), ct) }).Entity;
            (entity, contacts, addresses) = (supplier, supplier.Contacts, supplier.Addresses);
        }

        entity.Name = p.Name.Trim();
        entity.Ice = Blank(p.Ice);
        entity.IdentifiantFiscal = Blank(p.IdentifiantFiscal);
        entity.Rc = Blank(p.Rc);
        entity.Email = Blank(p.Email)?.ToLowerInvariant();
        entity.Phone = Blank(p.Phone);
        entity.City = Blank(p.City);
        entity.PaymentTermId = p.PaymentTermId;
        entity.Notes = Blank(p.Notes);
        entity.IsActive = p.IsActive;

        var keepContacts = p.Contacts.Where(x => x.Id != null).Select(x => x.Id!.Value).ToHashSet();
        contacts.RemoveAll(x => !keepContacts.Contains(x.Id));
        foreach (var dto in p.Contacts)
        {
            var contact = dto.Id is { } cid ? contacts.First(x => x.Id == cid) : Add(contacts, new Contact());
            contact.Name = dto.Name.Trim();
            contact.Role = Blank(dto.Role);
            contact.Phone = Blank(dto.Phone);
            contact.Email = Blank(dto.Email);
        }

        var keepAddresses = p.Addresses.Where(x => x.Id != null).Select(x => x.Id!.Value).ToHashSet();
        addresses.RemoveAll(x => !keepAddresses.Contains(x.Id));
        foreach (var dto in p.Addresses)
        {
            var address = dto.Id is { } aid ? addresses.First(x => x.Id == aid) : Add(addresses, new Address());
            address.Kind = dto.Kind;
            address.Line1 = dto.Line1.Trim();
            address.Line2 = Blank(dto.Line2);
            address.City = dto.City.Trim();
            address.PostalCode = Blank(dto.PostalCode);
            address.Country = string.IsNullOrWhiteSpace(dto.Country) ? "MA" : dto.Country.Trim().ToUpperInvariant();
        }

        audit.Record(p.Id is null ? $"{c.Kind}Created" : $"{c.Kind}Updated", c.Kind.ToString(), entity.Id);
        await db.SaveChangesAsync(ct);
        return await Handle(new GetPartner(c.Kind, entity.Id), ct);
    }

    public async Task<Unit> Handle(DeletePartner c, CancellationToken ct)
    {
        Partner entity = c.Kind == PartnerKind.Customer
            ? await db.Customers.FirstOrDefaultAsync(x => x.Id == c.Id, ct) ?? throw new NotFoundException("Customer", c.Id)
            : await db.Suppliers.FirstOrDefaultAsync(x => x.Id == c.Id, ct) ?? throw new NotFoundException("Supplier", c.Id);
        db.Remove(entity);
        await db.SaveChangesAsync(ct);
        return Unit.Value;
    }

    public async Task<IReadOnlyList<TypePriceListDto>> Handle(ListTypePriceLists q, CancellationToken ct)
    {
        var map = await db.CustomerTypePriceLists.AsNoTracking().ToDictionaryAsync(m => m.CustomerType, m => m.PriceListId, ct);
        return Enum.GetValues<CustomerType>().Select(t => new TypePriceListDto(t, map.TryGetValue(t, out var id) ? id : null)).ToList();
    }

    public async Task<IReadOnlyList<TypePriceListDto>> Handle(SaveTypePriceLists c, CancellationToken ct)
    {
        var existing = await db.CustomerTypePriceLists.ToListAsync(ct);
        foreach (var item in c.Items)
        {
            var row = existing.FirstOrDefault(e => e.CustomerType == item.Type);
            if (item.PriceListId is null)
            {
                if (row is not null) db.Remove(row);
            }
            else if (row is null)
            {
                db.CustomerTypePriceLists.Add(new CustomerTypePriceList { CustomerType = item.Type, PriceListId = item.PriceListId.Value });
            }
            else
            {
                row.PriceListId = item.PriceListId.Value;
            }
        }

        await db.SaveChangesAsync(ct);
        return await Handle(new ListTypePriceLists(), ct);
    }

    private static T Add<T>(List<T> list, T item)
    {
        list.Add(item);
        return item;
    }

    private static PartnerDto ToDto(Partner p, CustomerType? type, Guid? priceListId, string? priceListName, decimal creditLimit, List<Contact> contacts, List<Address> addresses) => new(
        p.Id, p.Code, p.Name, p.Ice, p.IdentifiantFiscal, p.Rc, p.Email, p.Phone, p.City, p.PaymentTermId, p.PaymentTerm?.Name, p.Notes, p.IsActive,
        type, priceListId, priceListName, creditLimit,
        contacts.Select(x => new ContactDto(x.Id, x.Name, x.Role, x.Phone, x.Email)).ToList(),
        addresses.Select(x => new AddressDto(x.Id, x.Kind, x.Line1, x.Line2, x.City, x.PostalCode, x.Country)).ToList());

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
