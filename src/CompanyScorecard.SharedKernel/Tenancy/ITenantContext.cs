namespace CompanyScorecard.SharedKernel.Tenancy;

/// <summary>
/// İsteğin organizasyon bağlamı. Organizasyon kimliği yalnız oturumdan gelir, istek gövdesinden
/// veya URL'den asla (docs/security.md, AuthN / AuthZ). Bağlam yoksa <c>null</c>.
/// </summary>
public interface ITenantContext
{
    Guid? OrganizationId { get; }
}
