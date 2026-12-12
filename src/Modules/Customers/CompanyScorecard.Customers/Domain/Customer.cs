using CompanyScorecard.SharedKernel.Domain;

namespace CompanyScorecard.Customers.Domain;

/// <summary>Hafif müşteri kartı (docs/domain.md). Walking skeleton'da yalnız kiracı filtresini kanıtlamak için en küçük hali.</summary>
public sealed class Customer : ITenantOwned
{
    public Customer(Guid id, Guid organizationId, string displayName)
    {
        Id = id;
        OrganizationId = organizationId;
        DisplayName = displayName;
    }

    public Guid Id { get; private set; }

    public Guid OrganizationId { get; private set; }

    public string DisplayName { get; private set; }
}
