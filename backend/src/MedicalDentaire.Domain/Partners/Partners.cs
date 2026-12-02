using MedicalDentaire.Domain.Common;

namespace MedicalDentaire.Domain.Partners;

/// <summary>Healthcare customer types: each one gets a default price list.</summary>
public enum CustomerType { DentalOffice, Doctor, Clinic, Laboratory, Reseller, Individual }

public enum AddressKind { Billing, Shipping, Other }

/// <summary>Fields shared by customers and suppliers (Moroccan company identifiers included).</summary>
public abstract class Partner : ReferenceEntity
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Ice { get; set; }
    public string? IdentifiantFiscal { get; set; }
    public string? Rc { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? City { get; set; }
    public Guid? PaymentTermId { get; set; }
    public Settings.PaymentTerm? PaymentTerm { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class Customer : Partner
{
    public CustomerType Type { get; set; } = CustomerType.DentalOffice;

    /// <summary>Explicit price list; null means "the default list of the customer type".</summary>
    public Guid? PriceListId { get; set; }
    public Catalog.PriceList? PriceList { get; set; }
    public decimal CreditLimit { get; set; }
    public List<Contact> Contacts { get; } = [];
    public List<Address> Addresses { get; } = [];
}

public sealed class Supplier : Partner
{
    public List<Contact> Contacts { get; } = [];
    public List<Address> Addresses { get; } = [];
}

/// <summary>Contact person of a customer or a supplier (exactly one of the two, enforced by a check constraint).</summary>
public sealed class Contact : TenantEntity
{
    public Guid? CustomerId { get; set; }
    public Guid? SupplierId { get; set; }
    public string Name { get; set; } = "";
    public string? Role { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
}

public sealed class Address : TenantEntity
{
    public Guid? CustomerId { get; set; }
    public Guid? SupplierId { get; set; }
    public AddressKind Kind { get; set; }
    public string Line1 { get; set; } = "";
    public string? Line2 { get; set; }
    public string City { get; set; } = "";
    public string? PostalCode { get; set; }
    public string Country { get; set; } = "MA";
}

public sealed class CustomerTypePriceList : TenantEntity
{
    public CustomerType CustomerType { get; set; }
    public Guid PriceListId { get; set; }
}
