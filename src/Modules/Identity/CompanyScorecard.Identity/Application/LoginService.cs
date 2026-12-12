using CompanyScorecard.Identity.Credentials;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace CompanyScorecard.Identity.Application;

public abstract record LoginResult
{
    public sealed record SignedIn(Guid UserId, Guid OrganizationId) : LoginResult;

    /// <summary>Hatalı parola ve kayıtlı olmayan e-posta aynı sonucu alır (spec 0002, Gereksinim 6).</summary>
    public sealed record WrongCredentials : LoginResult;

    public sealed record Locked : LoginResult;
}

/// <summary>
/// Başarısız giriş ve kapanma olayları e-postadan türetilen hiçbir değer taşımadan loglanır: tuzsuz özetin
/// bir öneki bile aday e-postayı doğrulatır (spec 0002, AC-16; review round 1, M-1).
/// </summary>
/// <remarks>E-posta + parola girişi, art arda 5 hatada 15 dakika kapanma (spec 0002, Gereksinim 6–7).</remarks>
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
        var now = time.GetUtcNow();
        var throttle = await credentials.LoginThrottles.SingleOrDefaultAsync(t => t.EmailKey == key, cancellationToken);
        if (throttle is not null && throttle.IsLocked(now))
        {
            // Kapanma sürerken doğru parola da reddedilir; özet yine hesaplanır (plan 0002, R-6).
            hasher.VerifyHashedPassword(null!, DummyHash, trimmedPassword);
            LogRefusedWhileLocked(logger);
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
                await credentials.SaveChangesAsync(cancellationToken);
            }

            await credentials.LoginThrottles.Where(t => t.EmailKey == key).ExecuteDeleteAsync(cancellationToken);
            return new LoginResult.SignedIn(credential.UserId, credential.OrganizationId);
        }

        return await RegisterFailureAsync(key, now, cancellationToken);
    }

    /// <summary>
    /// Başarısız denemeyi veritabanında atomik sayar (review round 1, H-2): her adım tek bir UPDATE'tir,
    /// eş zamanlı istekler aynı satırda sıraya girer; eşiğe ulaşan satırı yalnız bir istek kapatır ve karar
    /// bellekteki kopyaya değil veritabanındaki değere göre verilir.
    /// </summary>
    private async Task<LoginResult> RegisterFailureAsync(string key, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var throttles = credentials.LoginThrottles;
        if (!await throttles.AnyAsync(t => t.EmailKey == key, cancellationToken))
        {
            throttles.Add(new LoginThrottle(key));
            try
            {
                await credentials.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                // Aynı anahtar için eş zamanlı ilk hata satırı zaten açtı.
            }
            finally
            {
                credentials.ChangeTracker.Clear();
            }
        }

        await throttles.Where(t => t.EmailKey == key && t.LockedUntil != null && t.LockedUntil <= now)
            .ExecuteUpdateAsync(u => u.SetProperty(t => t.LockedUntil, (DateTimeOffset?)null).SetProperty(t => t.FailedCount, 0), cancellationToken);
        await throttles.Where(t => t.EmailKey == key && t.LockedUntil == null)
            .ExecuteUpdateAsync(u => u.SetProperty(t => t.FailedCount, t => t.FailedCount + 1), cancellationToken);
        var lockedNow = await throttles.Where(t => t.EmailKey == key && t.LockedUntil == null && t.FailedCount >= FailureThreshold)
            .ExecuteUpdateAsync(u => u.SetProperty(t => t.LockedUntil, now + Lockout).SetProperty(t => t.FailedCount, 0), cancellationToken);
        if (lockedNow > 0)
        {
            LogLocked(logger);
            return new LoginResult.Locked();
        }

        var current = await throttles.AsNoTracking().SingleOrDefaultAsync(t => t.EmailKey == key, cancellationToken);
        if (current is not null && current.IsLocked(now))
        {
            LogRefusedWhileLocked(logger);
            return new LoginResult.Locked();
        }

        LogFailed(logger);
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "login failed")]
    private static partial void LogFailed(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "login locked for 15 minutes")]
    private static partial void LogLocked(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "login refused while locked")]
    private static partial void LogRefusedWhileLocked(ILogger logger);
}
