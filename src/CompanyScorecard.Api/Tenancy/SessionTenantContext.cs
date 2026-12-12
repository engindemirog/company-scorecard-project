using CompanyScorecard.SharedKernel.Tenancy;

namespace CompanyScorecard.Api.Tenancy;

/// <summary>
/// Organizasyon kimliğini yalnız oturumdan okur (docs/security.md). Walking skeleton'da giriş
/// olmadığından bağlam her zaman boştur; giriş spec'i burayı oturumdaki talepten doldurur.
/// </summary>
public sealed class SessionTenantContext : ITenantContext
{
    public Guid? OrganizationId => null;
}
