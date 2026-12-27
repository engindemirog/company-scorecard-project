using CompanyScorecard.Identity.Contracts;
using CompanyScorecard.SharedKernel.Tenancy;

namespace CompanyScorecard.Api.Tenancy;

/// <summary>
/// Organizasyon kimliğini yalnız oturumdan okur (docs/security.md): doğrulanmış çerezdeki talep ya da
/// kayıt anında sunucunun açtığı <see cref="TenantScope"/>. İstek gövdesi, adres ve başlıklar okunmaz.
/// </summary>
public sealed class SessionTenantContext : ITenantContext
{
    private readonly IHttpContextAccessor httpContextAccessor;
    private readonly TenantScope tenantScope;

    public SessionTenantContext(IHttpContextAccessor httpContextAccessor, TenantScope tenantScope)
    {
        this.httpContextAccessor = httpContextAccessor;
        this.tenantScope = tenantScope;
    }

    public Guid? OrganizationId
    {
        get
        {
            if (tenantScope.OrganizationId is { } scoped)
            {
                return scoped;
            }

            var user = httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true)
            {
                return null;
            }

            return Guid.TryParse(user.FindFirst(SessionClaims.OrganizationId)?.Value, out var id) ? id : null;
        }
    }
}
