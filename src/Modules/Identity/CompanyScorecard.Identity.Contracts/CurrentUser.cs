namespace CompanyScorecard.Identity.Contracts;

/// <summary>Oturumdaki kullanıcı: kabuğun gösterdiği bilgiler (spec 0002, Gereksinim 11).</summary>
public sealed record CurrentUser(
    Guid UserId,
    Guid OrganizationId,
    string OrganizationName,
    string FullName,
    string Role,
    string Email);

/// <summary>Oturum çerezindeki talep adları. Organizasyon kimliği yalnız buradan okunur (docs/security.md).</summary>
public static class SessionClaims
{
    public const string UserId = "sub";
    public const string OrganizationId = "org";
    public const string SessionId = "sid";
}
