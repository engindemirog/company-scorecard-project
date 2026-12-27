using System.Net;
using System.Text.Json;
using CompanyScorecard.Customers.Domain;
using CompanyScorecard.Customers.Infrastructure;
using CompanyScorecard.SharedKernel.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace CompanyScorecard.Api.IntegrationTests;

/// <summary>Kiracı izolasyonu (spec 0001, AC-10; spec 0002, AC-11; docs/domain.md, Sensitive areas).</summary>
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

    [Fact]
    public async Task TwoOrganizations_SeeOnlyTheirOwnData()
    {
        await using var factory = new ScorecardApiFactory(postgres.ConnectionString);
        using var a = new AuthClient(factory.CreateHttpsClient());
        using var b = new AuthClient(factory.CreateHttpsClient());
        var ownerA = await a.RegisterOwnerAsync();
        var ownerB = await b.RegisterOwnerAsync();
        await SeedCustomersAsync(ownerA.OrganizationId, 3);
        await SeedCustomersAsync(ownerB.OrganizationId, 1);

        Assert.Equal("3", await ProbeAsync(a.Http, HttpMethod.Get, string.Empty, content: null));
        Assert.Equal("1", await ProbeAsync(b.Http, HttpMethod.Get, string.Empty, content: null));

        using var meA = await a.MeAsync();
        var bodyA = await meA.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains(ownerA.OrganizationName, bodyA, StringComparison.Ordinal);
        Assert.DoesNotContain(ownerB.OrganizationName, bodyA, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OrganizationIdInBodyOrRoute_IsIgnored()
    {
        await using var factory = new ScorecardApiFactory(postgres.ConnectionString);
        using var a = new AuthClient(factory.CreateHttpsClient());
        using var b = new AuthClient(factory.CreateHttpsClient());
        var ownerA = await a.RegisterOwnerAsync();
        var ownerB = await b.RegisterOwnerAsync();
        await SeedCustomersAsync(ownerA.OrganizationId, 2);

        // B, A'nın kimliğini adreste, başlıkta ve gövdede gönderir: sonuç yine B'nin verisidir (0 kayıt).
        var id = ownerA.OrganizationId.ToString();
        using var body = new StringContent($"{{\"organizationId\":\"{id}\",\"OrganizationId\":\"{id}\"}}", System.Text.Encoding.UTF8, "application/json");
        b.Http.DefaultRequestHeaders.Add("X-Organization-Id", id);

        Assert.Equal("0", await ProbeAsync(b.Http, HttpMethod.Get, $"/{id}?organizationId={id}&org={id}", content: null));
        Assert.Equal("0", await ProbeAsync(b.Http, HttpMethod.Post, $"?organizationId={id}", body));
        Assert.NotEqual(ownerA.OrganizationId, ownerB.OrganizationId);
    }

    [Fact]
    public async Task NoSession_Returns401()
    {
        await using var factory = new ScorecardApiFactory(postgres.ConnectionString);
        using var client = factory.CreateHttpsClient();

        using var response = await client.GetAsync(new Uri("/api/auth/me", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problem = await AuthClient.ProblemAsync(response);
        Assert.Equal("unauthenticated", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task WriteForOtherTenant_Throws()
    {
        // Yazma koruması (B-10): bağlam A iken B adına kayıt yazılamaz; bağlamsız da yazılamaz.
        await using (var db = Context(organizationA))
        {
            db.Customers.Add(new Customer(Guid.CreateVersion7(), organizationB, "B-sızma"));
            await Assert.ThrowsAsync<TenantContextMissingException>(() => db.SaveChangesAsync(TestContext.Current.CancellationToken));
        }

        await using (var db = Context(organizationId: null))
        {
            db.Customers.Add(new Customer(Guid.CreateVersion7(), organizationB, "bağlamsız"));
            await Assert.ThrowsAsync<TenantContextMissingException>(() => db.SaveChangesAsync(TestContext.Current.CancellationToken));
        }

        await using var check = Context(organizationB);
        Assert.Equal(0, await check.Customers.CountAsync(c => c.DisplayName == "B-sızma" || c.DisplayName == "bağlamsız", TestContext.Current.CancellationToken));
    }

    private async Task SeedCustomersAsync(Guid organizationId, int count)
    {
        await using var db = Context(organizationId);
        for (var i = 0; i < count; i++)
        {
            db.Customers.Add(new Customer(Guid.CreateVersion7(), organizationId, $"Müşteri {i}"));
        }

        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<string> ProbeAsync(HttpClient client, HttpMethod method, string suffix, HttpContent? content)
    {
        using var request = new HttpRequestMessage(method, ScorecardApiFactory.TenantProbePath + suffix) { Content = content };
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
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
