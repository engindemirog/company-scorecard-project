using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(CompanyScorecard.Api.IntegrationTests.PostgresFixture))]

namespace CompanyScorecard.Api.IntegrationTests;

/// <summary>
/// Her test çalıştırması için temiz bir PostgreSQL 18 konteyneri; sonunda dispose edilir
/// (docs/testing.md, Resource hygiene 1 ve 5).
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer container = new PostgreSqlBuilder("postgres:18-alpine")
        .Build();

    public string ConnectionString => container.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await container.StartAsync();
        await using var factory = new ScorecardApiFactory(ConnectionString);
        await factory.MigrateAsync();
    }

    public async ValueTask DisposeAsync() => await container.DisposeAsync();
}
