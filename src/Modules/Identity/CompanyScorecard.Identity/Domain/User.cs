using CompanyScorecard.SharedKernel.Domain;

namespace CompanyScorecard.Identity.Domain;

/// <summary>Kurumun kullanıcı kartı (ad, rol). Organizasyona aittir; kimlik bilgisi ayrı depodadır (ADR-0002).</summary>
public sealed class User : ITenantOwned
{
    public const int FullNameMaxLength = 100;

    public User(Guid id, Guid organizationId, string fullName, Role role, DateTimeOffset createdAt)
    {
        Id = id;
        OrganizationId = organizationId;
        FullName = fullName;
        Role = role;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid OrganizationId { get; private set; }

    public string FullName { get; private set; }

    public Role Role { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
