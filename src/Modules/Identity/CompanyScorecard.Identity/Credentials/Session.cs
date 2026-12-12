namespace CompanyScorecard.Identity.Credentials;

/// <summary>Sunucu tarafı oturum kaydı: çıkış ve hareketsizlik çerezden bağımsız uygulanır (plan 0002, R-4).</summary>
public sealed class Session
{
    public Session(Guid id, Guid userId, Guid organizationId, DateTimeOffset createdAt)
    {
        Id = id;
        UserId = userId;
        OrganizationId = organizationId;
        CreatedAt = createdAt;
        LastSeenAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public Guid OrganizationId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset LastSeenAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public void Touch(DateTimeOffset now) => LastSeenAt = now;

    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;
}
