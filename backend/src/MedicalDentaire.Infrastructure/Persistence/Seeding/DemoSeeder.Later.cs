using MedicalDentaire.Domain.Partners;
using MedicalDentaire.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Infrastructure.Persistence.Seeding;

public sealed partial class DemoSeeder
{
    private async partial Task SeedModulesAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        await SeedPartnersAsync(cancellationToken);
        await SeedOperationsAsync(cancellationToken);
    }

    /// <summary>Warehouses, stock and documents: appended by the stock and sales modules.</summary>
    private partial Task SeedOperationsAsync(CancellationToken cancellationToken);

    private async Task SeedPartnersAsync(CancellationToken ct)
    {
        if (await db.Customers.AnyAsync(ct)) return;
        var lists = await db.PriceLists.ToDictionaryAsync(p => p.Code, ct);
        var terms = await db.PaymentTerms.ToDictionaryAsync(p => p.Name, ct);
        db.CustomerTypePriceLists.AddRange(
            new CustomerTypePriceList { CustomerType = CustomerType.Reseller, PriceListId = lists["REVENDEUR"].Id },
            new CustomerTypePriceList { CustomerType = CustomerType.Clinic, PriceListId = lists["REVENDEUR"].Id },
            new CustomerTypePriceList { CustomerType = CustomerType.Laboratory, PriceListId = lists["GROSSISTE"].Id });

        var customers = new (string Name, CustomerType Type, string City, string? Ice, string Phone, string Email)[]
        {
            ("Cabinet Dentaire Dr. Alaoui", CustomerType.DentalOffice, "Casablanca", null, "+212 661 10 20 30", "cabinet.alaoui@demo.ma"),
            ("Centre Dentaire Al Amal", CustomerType.DentalOffice, "Rabat", "002345678000012", "+212 537 11 22 33", "contact@alamal-dentaire.demo.ma"),
            ("Dr. Benjelloun — Médecine générale", CustomerType.Doctor, "Fès", null, "+212 662 44 55 66", "dr.benjelloun@demo.ma"),
            ("Clinique Ibn Rochd", CustomerType.Clinic, "Marrakech", "003456789000023", "+212 524 30 40 50", "achats@ibnrochd.demo.ma"),
            ("Laboratoire de Prothèse Atlas", CustomerType.Laboratory, "Agadir", "004567890000034", "+212 528 60 70 80", "labo.atlas@demo.ma"),
            ("Médi-Distribution Nord", CustomerType.Reseller, "Tanger", "005678901000045", "+212 539 90 10 20", "commandes@medinord.demo.ma"),
            ("Mme Karima Idrissi", CustomerType.Individual, "Casablanca", null, "+212 670 00 11 22", "k.idrissi@demo.ma"),
        };
        foreach (var c in customers)
        {
            var customer = new Customer
            {
                Code = await numbers.NextAsync(DocumentType.Customer, new DateOnly(1, 1, 1), ct), Name = c.Name, Type = c.Type, City = c.City, Ice = c.Ice,
                Phone = c.Phone, Email = c.Email, PaymentTermId = c.Type is CustomerType.Individual ? terms["Comptant"].Id : terms["30 jours"].Id,
                CreditLimit = c.Type is CustomerType.Clinic or CustomerType.Reseller ? 100_000 : 20_000,
            };
            customer.Addresses.Add(new Address { Kind = AddressKind.Billing, Line1 = "Adresse de démonstration", City = c.City });
            customer.Contacts.Add(new Contact { Name = "Responsable achats", Phone = c.Phone, Email = c.Email });
            db.Customers.Add(customer);
        }

        foreach (var (name, city, ice) in new[]
                 {
                     ("Septodont Maroc", "Casablanca", "006789012000056"), ("3M Santé Maghreb", "Casablanca", "007890123000067"),
                     ("Hartmann Distribution", "Rabat", "008901234000078"), ("Omron Healthcare MEA", "Casablanca", "009012345000089"),
                 })
        {
            var supplier = new Supplier
            {
                Code = await numbers.NextAsync(DocumentType.Supplier, new DateOnly(1, 1, 1), ct), Name = name, City = city, Ice = ice,
                PaymentTermId = terms["60 jours"].Id, Email = "commandes@" + name.Split(' ')[0].ToLowerInvariant() + ".demo.ma",
            };
            supplier.Contacts.Add(new Contact { Name = "Service commercial" });
            db.Suppliers.Add(supplier);
        }

        await db.SaveChangesAsync(ct);
    }
}
