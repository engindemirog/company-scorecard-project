using CompanyScorecard.Customers.Domain;
using CompanyScorecard.SharedKernel.Persistence;
using CompanyScorecard.SharedKernel.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace CompanyScorecard.Customers.Infrastructure;

public sealed class CustomersDbContext : TenantDbContext
{
    public const string Schema = "customers";

    public CustomersDbContext(DbContextOptions<CustomersDbContext> options, ITenantContext tenantContext)
        : base(options, tenantContext)
    {
    }

    public DbSet<Customer> Customers => Set<Customer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.Entity<Customer>(b =>
        {
            b.HasKey(c => c.Id);
            b.Property(c => c.DisplayName).HasMaxLength(200).IsRequired();
            b.HasIndex(c => c.OrganizationId);
        });
        base.OnModelCreating(modelBuilder);
    }
}
