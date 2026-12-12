namespace CompanyScorecard.SharedKernel.Tenancy;

/// <summary>
/// Organizasyon bağlamı olmadan organizasyona ait veri sorgulandı. Bu bir programlama hatasıdır;
/// boş sonuç döndürülmez (spec 0001, Gereksinim 8).
/// </summary>
public sealed class TenantContextMissingException : InvalidOperationException
{
    public TenantContextMissingException()
        : base("tenant context missing")
    {
    }

    public TenantContextMissingException(string message)
        : base(message)
    {
    }

    public TenantContextMissingException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
