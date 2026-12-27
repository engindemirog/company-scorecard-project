namespace CompanyScorecard.SharedKernel.Tenancy;

/// <summary>
/// Oturum henüz yokken (kayıt anında) organizasyon bağlamını sunucunun ürettiği kimlikle açar.
/// Değer istekten asla okunmaz (docs/security.md); bir istek içinde yalnız bir kez açılabilir.
/// </summary>
public sealed class TenantScope
{
    public Guid? OrganizationId { get; private set; }

    public void Enter(Guid organizationId)
    {
        if (OrganizationId is { } current && current != organizationId)
        {
            throw new InvalidOperationException("tenant scope already entered");
        }

        OrganizationId = organizationId;
    }
}
