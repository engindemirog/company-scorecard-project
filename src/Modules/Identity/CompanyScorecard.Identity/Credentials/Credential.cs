namespace CompanyScorecard.Identity.Credentials;

/// <summary>Bir kullanıcının giriş bilgisi. Kiracı-üstüdür: giriş, kurum bilinmeden e-postayla yapılır (ADR-0002).</summary>
public sealed class Credential
{
    public Credential(Guid userId, Guid organizationId, string email, string emailNormalized, string passwordHash)
    {
        UserId = userId;
        OrganizationId = organizationId;
        Email = email;
        EmailNormalized = emailNormalized;
        PasswordHash = passwordHash;
    }

    public Guid UserId { get; private set; }

    public Guid OrganizationId { get; private set; }

    /// <summary>Kullanıcının yazdığı biçim (kırpılmış); gösterim için.</summary>
    public string Email { get; private set; }

    /// <summary>Tekillik ve arama anahtarı: <c>ToUpperInvariant</c> (docs/conventions.md, Known traps).</summary>
    public string EmailNormalized { get; private set; }

    public string PasswordHash { get; private set; }

    public void ReplaceHash(string passwordHash) => PasswordHash = passwordHash;
}
