using CompanyScorecard.SharedKernel.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace CompanyScorecard.Architecture.Tests;

/// <summary>Bir DbContext'in modelini veritabanına bağlanmadan kurar (yalnız model incelemesi için).</summary>
internal static class ModelOnlyContext
{
    public static DbContext Create(Type contextType)
    {
        var optionsType = typeof(DbContextOptionsBuilder<>).MakeGenericType(contextType);
        var builder = (DbContextOptionsBuilder)Activator.CreateInstance(optionsType)!;
        builder.UseNpgsql("Host=model-only");
        return (DbContext)Activator.CreateInstance(contextType, builder.Options, new NoTenant())!;
    }

    private sealed class NoTenant : ITenantContext
    {
        public Guid? OrganizationId => null;
    }
}
