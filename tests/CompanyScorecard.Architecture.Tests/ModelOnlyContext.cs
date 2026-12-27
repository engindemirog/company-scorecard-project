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
        // Kiracı-üstü kimlik deposu (ADR-0002) yalnız seçenek alır; diğerleri kiracı bağlamı da alır.
        return contextType.GetConstructors().Any(c => c.GetParameters().Length == 1)
            ? (DbContext)Activator.CreateInstance(contextType, builder.Options)!
            : (DbContext)Activator.CreateInstance(contextType, builder.Options, new NoTenant())!;
    }

    private sealed class NoTenant : ITenantContext
    {
        public Guid? OrganizationId => null;
    }
}
