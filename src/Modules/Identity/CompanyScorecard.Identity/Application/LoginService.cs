using CompanyScorecard.Identity.Credentials;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CompanyScorecard.Identity.Application;

public abstract record LoginResult
{
    public sealed record SignedIn(Guid UserId, Guid OrganizationId) : LoginResult;

    /// <summary>Hatalı parola ve kayıtlı olmayan e-posta aynı sonucu alır (spec 0002, Gereksinim 6).</summary>
    public sealed record WrongCredentials : LoginResult;

    public sealed record Locked : LoginResult;
}

/// <summary>E-posta + parola girişi, art arda 5 hatada 15 dakika kapanma (spec 0002, Gereksinim 6–7).</summary>
public sealed partial class LoginService
{
    public const int FailureThreshold = 5;
    public static readonly TimeSpan Lockout = TimeSpan.FromMinutes(15);

    /// <summary>Uygulama içi varsayılan sayfa: karne.</summary>
    public const string DefaultReturnUrl = "/";

    private readonly CredentialsDbContext credentials;
    private readonly IPasswordHasher<Credential> hasher;
    private readonly TimeProvider time;
    private readonly ILogger<LoginService> logger;

    /// <summary>
    /// Zamanlama eşitleyici sahte özet: süreç başına bir kez üretilir. Servis istek başına oluşturulduğu
    /// için örnek alanında tutulsaydı her istekte yeniden hesaplanır ve süre farkı doğardı (review round 1, H-1).
    /// </summary>
    private static string? dummyHash;

    public LoginService(CredentialsDbContext credentials, IPasswordHasher<Credential> hasher, TimeProvider time, ILogger<LoginService> logger)
    {
        this.credentials = credentials;
        this.hasher = hasher;
        this.time = time;
        this.logger = logger;
    }

    private string DummyHash =>
        LazyInitializer.EnsureInitialized(ref dummyHash, () => hasher.HashPassword(null!, "timing-equaliser-not-a-password"));

    public async Task<LoginResult> LoginAsync(string? email, string? password, CancellationToken cancellationToken)
    {
        var trimmedEmail = (email ?? string.Empty).Trim();
        var trimmedPassword = (password ?? string.Empty).Trim();
        if (trimmedEmail.Length == 0 || trimmedPassword.Length == 0)
        {
            return new LoginResult.WrongCredentials();
        }

        var key = EmailAddress.ThrottleKey(trimmedEmail);
        var keyHint = key[..8];
        var now = time.GetUtcNow();
        var throttle = await credentials.LoginThrottles.SingleOrDefaultAsync(t => t.EmailKey == key, cancellationToken);
        if (throttle is not null && throttle.IsLocked(now))
        {
            // Kapanma sürerken doğru parola da reddedilir; özet yine hesaplanır (plan 0002, R-6).
            hasher.VerifyHashedPassword(null!, DummyHash, trimmedPassword);
            LogRefusedWhileLocked(logger, keyHint);
            return new LoginResult.Locked();
        }

        var normalized = EmailAddress.Normalize(trimmedEmail);
        var credential = await credentials.Credentials.SingleOrDefaultAsync(c => c.EmailNormalized == normalized, cancellationToken);
        var verdict = hasher.VerifyHashedPassword(credential!, credential?.PasswordHash ?? DummyHash, trimmedPassword);
        if (credential is not null && verdict != PasswordVerificationResult.Failed)
        {
            if (verdict == PasswordVerificationResult.SuccessRehashNeeded)
            {
                credential.ReplaceHash(hasher.HashPassword(credential, trimmedPassword));
            }

            if (throttle is not null)
            {
                credentials.LoginThrottles.Remove(throttle);
            }

            await credentials.SaveChangesAsync(cancellationToken);
            return new LoginResult.SignedIn(credential.UserId, credential.OrganizationId);
        }

        if (throttle is null)
        {
            throttle = new LoginThrottle(key);
            credentials.LoginThrottles.Add(throttle);
        }

        var locked = throttle.RegisterFailure(now, FailureThreshold, Lockout);
        await credentials.SaveChangesAsync(cancellationToken);
        if (locked)
        {
            LogLocked(logger, keyHint);
            return new LoginResult.Locked();
        }

        LogFailed(logger, keyHint);
        return new LoginResult.WrongCredentials();
    }

    /// <summary>
    /// Girişten sonra dönülecek adres: yalnız uygulamanın kendi yolu. Mutlak adres, "//" ya da "/\" ile
    /// başlayan (başka siteye giden) ya da kontrol karakteri taşıyan değer karneye düşer (spec 0002, AC-9).
    /// </summary>
    public static string SafeReturnUrl(string? returnUrl)
    {
        if (string.IsNullOrEmpty(returnUrl) || returnUrl.Length > 2048 || returnUrl[0] != '/')
        {
            return DefaultReturnUrl;
        }

        if (returnUrl.Length > 1 && returnUrl[1] is '/' or '\\')
        {
            return DefaultReturnUrl;
        }

        if (returnUrl.Any(c => char.IsControl(c) || c == '\\'))
        {
            return DefaultReturnUrl;
        }

        var path = returnUrl.Split('?', '#')[0];
        return path is "/giris" or "/kayit" ? DefaultReturnUrl : returnUrl;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "login failed (key {KeyHint})")]
    private static partial void LogFailed(ILogger logger, string keyHint);

    [LoggerMessage(Level = LogLevel.Warning, Message = "login locked for 15 minutes (key {KeyHint})")]
    private static partial void LogLocked(ILogger logger, string keyHint);

    [LoggerMessage(Level = LogLevel.Warning, Message = "login refused while locked (key {KeyHint})")]
    private static partial void LogRefusedWhileLocked(ILogger logger, string keyHint);
}
