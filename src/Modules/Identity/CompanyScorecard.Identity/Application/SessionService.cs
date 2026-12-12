using CompanyScorecard.Identity.Contracts;
using CompanyScorecard.Identity.Credentials;
using CompanyScorecard.Identity.Domain;
using CompanyScorecard.Identity.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CompanyScorecard.Identity.Application;

public enum SessionState
{
    Active,
    Expired,
    Ended,
}

/// <summary>
/// Sunucu tarafı oturum (plan 0002, R-4): 8 saat hareketsizlik, kullanımdan bağımsız 7 gün üst sınır,
/// çıkışta iptal (spec 0002, Gereksinim 8–9).
/// </summary>
public sealed class SessionService
{
    public static readonly TimeSpan IdleTimeout = TimeSpan.FromHours(8);
    public static readonly TimeSpan AbsoluteTimeout = TimeSpan.FromDays(7);

    /// <summary>Son görülme en çok bu aralıkla yazılır; hareketsizlik hesabındaki sapma bu kadardır.</summary>
    public static readonly TimeSpan TouchInterval = TimeSpan.FromMinutes(5);

    private readonly CredentialsDbContext credentials;
    private readonly IdentityDbContext identity;
    private readonly TimeProvider time;

    public SessionService(CredentialsDbContext credentials, IdentityDbContext identity, TimeProvider time)
    {
        this.credentials = credentials;
        this.identity = identity;
        this.time = time;
    }

    public async Task<Guid> StartAsync(Guid userId, Guid organizationId, CancellationToken cancellationToken)
    {
        var session = new Session(Guid.CreateVersion7(), userId, organizationId, time.GetUtcNow());
        credentials.Sessions.Add(session);
        await credentials.SaveChangesAsync(cancellationToken);
        return session.Id;
    }

    public async Task<SessionState> ValidateAsync(Guid sessionId, Guid userId, Guid organizationId, CancellationToken cancellationToken)
    {
        var session = await credentials.Sessions.SingleOrDefaultAsync(s => s.Id == sessionId, cancellationToken);
        if (session is null || session.RevokedAt is not null || session.UserId != userId || session.OrganizationId != organizationId)
        {
            return SessionState.Ended;
        }

        var now = time.GetUtcNow();
        // Süresi dolan oturum kapatılmaz: durum zamandan türetilir, aynı çerezle gelen her istek "süresi doldu"
        // yanıtını alır (eş zamanlı istekler, yenileme, ikinci sekme). Yalnız çıkış oturumu kapatır (VERIFY round 1, L-1).
        if (now - session.LastSeenAt >= IdleTimeout || now - session.CreatedAt >= AbsoluteTimeout)
        {
            return SessionState.Expired;
        }

        if (now - session.LastSeenAt >= TouchInterval)
        {
            session.Touch(now);
            await credentials.SaveChangesAsync(cancellationToken);
        }

        return SessionState.Active;
    }

    public async Task EndAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var session = await credentials.Sessions.SingleOrDefaultAsync(s => s.Id == sessionId, cancellationToken);
        if (session is not null)
        {
            session.Revoke(time.GetUtcNow());
            await credentials.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>Kabuğun kullanıcı bilgisi. Kullanıcı kartı kiracı filtresiyle okunur: bağlam oturumdan gelir.</summary>
    public async Task<CurrentUser?> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await identity.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var organization = await identity.Organizations.SingleAsync(o => o.Id == user.OrganizationId, cancellationToken);
        var credential = await credentials.Credentials.SingleAsync(c => c.UserId == user.Id, cancellationToken);
        return new CurrentUser(user.Id, organization.Id, organization.Name, user.FullName, RoleCode(user.Role), credential.Email);
    }

    private static string RoleCode(Role role) => role switch
    {
        Role.Owner => "owner",
        _ => throw new ArgumentOutOfRangeException(nameof(role)),
    };
}
