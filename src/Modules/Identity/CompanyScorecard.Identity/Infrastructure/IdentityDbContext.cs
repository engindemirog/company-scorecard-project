using CompanyScorecard.Identity.Domain;
using CompanyScorecard.SharedKernel.Persistence;
using CompanyScorecard.SharedKernel.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace CompanyScorecard.Identity.Infrastructure;

public sealed class IdentityDbContext : TenantDbContext
{
    public const string Schema = "identity";

    public IdentityDbContext(DbContextOptions<IdentityDbContext> options, ITenantContext tenantContext)
        : base(options, tenantContext)
    {
    }

    public DbSet<Organization> Organizations => Set<Organization>();

    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.Entity<Organization>(b =>
        {
            b.HasKey(o => o.Id);
            b.Property(o => o.Name).HasMaxLength(200).IsRequired();
            b.Property(o => o.Currency).HasMaxLength(3).IsRequired();
            b.Property(o => o.TimeZone).HasMaxLength(64).IsRequired();
        });
        modelBuilder.Entity<User>(b =>
        {
            b.HasKey(u => u.Id);
            b.HasIndex(u => u.OrganizationId);
            b.Property(u => u.FullName).HasMaxLength(User.FullNameMaxLength).IsRequired();
            b.Property(u => u.Role).HasConversion<string>().HasMaxLength(32);
        });
        base.OnModelCreating(modelBuilder);
    }
}
