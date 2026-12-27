using Microsoft.EntityFrameworkCore;

namespace CompanyScorecard.Identity.Credentials;

/// <summary>
/// Kiracı-üstü kimlik deposu — TenantDbContext'ten türemeyen tek DbContext (ADR-0002). Yalnız e-posta,
/// özet ya da oturum kimliğiyle tek kayıt okunur; iş verisi buraya girmez.
/// </summary>
public sealed class CredentialsDbContext : DbContext
{
    public const string Schema = "credentials";

    public CredentialsDbContext(DbContextOptions<CredentialsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Credential> Credentials => Set<Credential>();

    public DbSet<LoginThrottle> LoginThrottles => Set<LoginThrottle>();

    public DbSet<Session> Sessions => Set<Session>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.Entity<Credential>(b =>
        {
            b.HasKey(c => c.UserId);
            b.Property(c => c.Email).HasMaxLength(254).IsRequired();
            b.Property(c => c.EmailNormalized).HasMaxLength(254).IsRequired();
            b.HasIndex(c => c.EmailNormalized).IsUnique();
            b.Property(c => c.PasswordHash).HasMaxLength(512).IsRequired();
        });
        modelBuilder.Entity<LoginThrottle>(b =>
        {
            b.HasKey(t => t.EmailKey);
            b.Property(t => t.EmailKey).HasMaxLength(64);
        });
        modelBuilder.Entity<Session>(b =>
        {
            b.HasKey(s => s.Id);
            b.HasIndex(s => s.UserId);
        });
        base.OnModelCreating(modelBuilder);
    }
}
