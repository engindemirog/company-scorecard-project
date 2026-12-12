namespace CompanyScorecard.Identity.Credentials;

/// <summary>
/// Bir e-posta için art arda başarısız giriş sayacı ve kapanma süresi. Anahtar e-postanın SHA-256
/// özetidir; e-posta saklanmaz, kayıtlı olmayan e-posta da aynı şekilde sayılır (plan 0002, R-5).
/// </summary>
public sealed class LoginThrottle
{
    public LoginThrottle(string emailKey)
    {
        EmailKey = emailKey;
    }

    public string EmailKey { get; private set; }

    public int FailedCount { get; private set; }

    public DateTimeOffset? LockedUntil { get; private set; }

    public bool IsLocked(DateTimeOffset now) => LockedUntil is { } until && until > now;

    /// <summary>Başarısız denemeyi sayar; eşiğe ulaşınca kapanır ve <c>true</c> döner.</summary>
    public bool RegisterFailure(DateTimeOffset now, int threshold, TimeSpan lockout)
    {
        if (LockedUntil is { } until && until <= now)
        {
            LockedUntil = null;
            FailedCount = 0;
        }

        FailedCount++;
        if (FailedCount < threshold)
        {
            return false;
        }

        FailedCount = 0;
        LockedUntil = now + lockout;
        return true;
    }
}
