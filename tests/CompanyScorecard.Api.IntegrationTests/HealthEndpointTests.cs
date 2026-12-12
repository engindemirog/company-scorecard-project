using System.Net;
using System.Text.Json;

namespace CompanyScorecard.Api.IntegrationTests;

[Trait("Category", "Integration")]
public sealed class HealthEndpointTests
{
    private const string UnreachableDatabase = "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=1";

    private readonly PostgresFixture postgres;

    public HealthEndpointTests(PostgresFixture postgres)
    {
        this.postgres = postgres;
    }

    [Fact]
    public async Task Health_DatabaseUp_ReportsBothUp()
    {
        await using var factory = new ScorecardApiFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/health", UriKind.Relative), TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("""{"api":"up","database":"up"}""", body);
    }

    [Fact]
    public async Task Health_DatabaseDown_Returns503()
    {
        await using var factory = new ScorecardApiFactory(UnreachableDatabase);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/health", UriKind.Relative), TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("""{"api":"up","database":"down"}""", body);
    }

    [Fact]
    public async Task Health_DatabaseDown_BodyHasOnlyComponentStatus()
    {
        await using var factory = new ScorecardApiFactory(UnreachableDatabase);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/health", UriKind.Relative), TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        using var json = JsonDocument.Parse(body);
        var keys = json.RootElement.EnumerateObject().Select(p => p.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        Assert.Equal(["api", "database"], keys);
        foreach (var leak in new[] { "127.0.0.1", "Host", "Npgsql", "Exception", "Password", "version" })
        {
            Assert.DoesNotContain(leak, body, StringComparison.OrdinalIgnoreCase);
        }
    }
}
