using CompanyScorecard.Customers.Infrastructure;
using CompanyScorecard.Identity.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CompanyScorecard.Api;

public static class PersistenceExtensions
{
    /// <summary>Tek veritabanı, modül başına şema; snake_case adlar (docs/conventions.md).</summary>
    public static DbContextOptionsBuilder UseScorecardPostgres(this DbContextOptionsBuilder options, string connectionString, string schema)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", schema))
            .UseSnakeCaseNamingConvention();
    }

    public static async Task MigrateScorecardDatabaseAsync(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<CustomersDbContext>().Database.MigrateAsync();
    }
}
