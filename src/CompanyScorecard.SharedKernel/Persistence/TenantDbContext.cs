using System.Linq.Expressions;
using CompanyScorecard.SharedKernel.Domain;
using CompanyScorecard.SharedKernel.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace CompanyScorecard.SharedKernel.Persistence;

/// <summary>
/// Her modül DbContext'inin tabanı. <see cref="ITenantOwned"/> uygulayan her varlığa global kiracı
/// filtresi ekler; bağlam yokken böyle bir varlığı sorgulamak <see cref="TenantContextMissingException"/>
/// fırlatır. Filtreyi atlatmak (IgnoreQueryFilters, ham SQL) yasaktır (docs/conventions.md, Known traps).
/// </summary>
public abstract class TenantDbContext : DbContext
{
    /// <summary>
    /// Kiracı filtresinin adı. İsimli filtre, türetilmiş bir context'in isimsiz bir filtreyle onu sessizce
    /// ezmesini engeller: EF isimli ve isimsiz filtrelerin karışmasına model kurulumunda izin vermez.
    /// </summary>
    public const string TenantFilterName = "tenant";

    private readonly ITenantContext tenantContext;

    protected TenantDbContext(DbContextOptions options, ITenantContext tenantContext)
        : base(options)
    {
        this.tenantContext = tenantContext;
    }

    /// <summary>Sorgu filtresinin okuduğu değer; bağlam yoksa sorgu anında istisna fırlatır.</summary>
    protected Guid CurrentOrganizationId =>
        tenantContext.OrganizationId ?? throw new TenantContextMissingException();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        base.OnModelCreating(modelBuilder);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(ITenantOwned).IsAssignableFrom(entityType.ClrType))
            {
                var method = typeof(TenantDbContext)
                    .GetMethod(nameof(ApplyTenantFilter), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                    .MakeGenericMethod(entityType.ClrType);
                method.Invoke(this, [modelBuilder]);
            }
        }
    }

    private void ApplyTenantFilter<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, ITenantOwned
    {
        Expression<Func<TEntity, bool>> filter = e => e.OrganizationId == CurrentOrganizationId;
        modelBuilder.Entity<TEntity>().HasQueryFilter(TenantFilterName, filter);
    }
}
