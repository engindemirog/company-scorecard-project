using System.Net;
using System.Text.Json;
using CompanyScorecard.Customers.Domain;
using CompanyScorecard.Customers.Infrastructure;
using CompanyScorecard.SharedKernel.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace CompanyScorecard.Api.IntegrationTests;

/// <summary>Kiracı izolasyonu (spec 0001, AC-10; docs/domain.md, Sensitive areas).</summary>
[Trait("Category", "Integration")]
public sealed class TenantIsolationTests
{
    private readonly PostgresFixture postgres;
    private readonly Guid organizationA = Guid.CreateVersion7();
    private readonly Guid organizationB = Guid.CreateVersion7();

    public TenantIsolationTests(PostgresFixture postgres)
    {
        this.postgres = postgres;
    }

    [Fact]
    public async Task QueryInTenantA_ReturnsOnlyA()
    {
        await SeedAsync();
        await using var db = Context(organizationA);

        var names = await db.Customers.Select(c => c.DisplayName).OrderBy(n => n).ToListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["A-1", "A-2"], names);
    }

    [Fact]
    public async Task QueryInTenantB_ReturnsOnlyB()
    {
        await SeedAsync();
        await using var db = Context(organizationB);

        var customers = await db.Customers.ToListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["B-1"], customers.Select(c => c.DisplayName));
        Assert.All(customers, c => Assert.Equal(organizationB, c.OrganizationId));
    }

    [Fact]
    public async Task QueryWithoutTenant_Throws()
    {
        await SeedAsync();
        await using var db = Context(organizationId: null);

        var error = await Assert.ThrowsAnyAsync<Exception>(() => db.Customers.ToListAsync(TestContext.Current.CancellationToken));

        Assert.True(Chain(error).Any(e => e is TenantContextMissingException), $"Beklenen TenantContextMissingException, gelen: {error}");
    }

    [Fact]
    public async Task QueryWithoutTenant_Api500WithTraceId()
    {
        await SeedAsync();
        await using var factory = new ScorecardApiFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(ScorecardApiFactory.TenantProbePath, UriKind.Relative), TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(body);
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("traceId").GetString()));
        foreach (var leak in new[] { "tenant", "Exception", "Npgsql", "at Compan", "SELECT" })
        {
            Assert.DoesNotContain(leak, body, StringComparison.OrdinalIgnoreCase);
        }
    }

    private async Task SeedAsync()
    {
        await using var a = Context(organizationA);
        a.Customers.AddRange(new Customer(Guid.CreateVersion7(), organizationA, "A-1"), new Customer(Guid.CreateVersion7(), organizationA, "A-2"));
        await a.SaveChangesAsync(TestContext.Current.CancellationToken);

        await using var b = Context(organizationB);
        b.Customers.Add(new Customer(Guid.CreateVersion7(), organizationB, "B-1"));
        await b.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private CustomersDbContext Context(Guid? organizationId)
    {
        var options = new DbContextOptionsBuilder<CustomersDbContext>()
            .UseScorecardPostgres(postgres.ConnectionString, CustomersDbContext.Schema)
            .Options;
        return new CustomersDbContext((DbContextOptions<CustomersDbContext>)options, new FixedTenant(organizationId));
    }

    private static IEnumerable<Exception> Chain(Exception error)
    {
        for (Exception? e = error; e is not null; e = e.InnerException)
        {
            yield return e;
        }
    }

    private sealed class FixedTenant(Guid? organizationId) : ITenantContext
    {
        public Guid? OrganizationId { get; } = organizationId;
    }
}
