namespace CompanyScorecard.SharedKernel.Domain;

/// <summary>
/// Bir organizasyona (kiracıya) ait olan her varlık bu arayüzü uygular. <see cref="Persistence.TenantDbContext"/>
/// bu varlıklara otomatik kiracı filtresi uygular (docs/architecture.md, F-4).
/// </summary>
public interface ITenantOwned
{
    Guid OrganizationId { get; }
}
