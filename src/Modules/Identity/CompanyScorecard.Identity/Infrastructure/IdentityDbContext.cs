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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.Entity<Organization>(b =>
        {
            b.HasKey(o => o.Id);
            b.Property(o => o.Name).HasMaxLength(200).IsRequired();
        });
        base.OnModelCreating(modelBuilder);
    }
}
