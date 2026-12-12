using System.Net;
using System.Text.Json;
using CompanyScorecard.Identity.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CompanyScorecard.Api.IntegrationTests;

/// <summary>spec 0002, AC-1, AC-2, AC-3, AC-5.</summary>
[Trait("Category", "Integration")]
public sealed class RegistrationTests : IAsyncDisposable
{
    private readonly ScorecardApiFactory factory;
    private readonly AuthClient client;

    public RegistrationTests(PostgresFixture postgres)
    {
        factory = new ScorecardApiFactory(postgres.ConnectionString);
        client = new AuthClient(factory.CreateHttpsClient());
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Register_ValidInput_CreatesOwnerAndSignsIn()
    {
        var email = AuthClient.NewEmail();
        var organization = $"Atlas Mühendislik {Guid.NewGuid():N}";

        using var response = await client.RegisterAsync($"  {organization} ", " Ayşe Yılmaz ", email, AuthClient.NewPassword());
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(AuthClient.SessionCookie(response));

        using var me = await client.MeAsync();
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        using var json = JsonDocument.Parse(await me.Content.ReadAsStringAsync(Ct));
        Assert.Equal("Ayşe Yılmaz", json.RootElement.GetProperty("fullName").GetString());
        Assert.Equal("owner", json.RootElement.GetProperty("role").GetString());
        Assert.Equal(organization, json.RootElement.GetProperty("organizationName").GetString());
        Assert.Equal(email, json.RootElement.GetProperty("email").GetString());
    }

    [Fact]
    public async Task Register_NewOrganization_HasDefaultSettings()
    {
        var owner = await client.RegisterOwnerAsync();

        var organization = await OrganizationAsync(owner.OrganizationName);

        Assert.NotNull(organization);
        Assert.Equal("TRY", organization.Currency);
        Assert.Equal(1, organization.FiscalYearStartMonth);
        Assert.Equal("Europe/Istanbul", organization.TimeZone);
        Assert.Equal(factory.Time.GetUtcNow(), organization.CreatedAt);
    }

    [Theory]
    [InlineData("organizationName", "", "required")]
    [InlineData("organizationName", "   ", "required")]
    [InlineData("organizationName", "101", "too_long")]
    [InlineData("fullName", "", "required")]
    [InlineData("fullName", "101", "too_long")]
    [InlineData("email", "", "required")]
    [InlineData("email", "ayse@atlas", "invalid_format")]
    [InlineData("email", "255", "too_long")]
    [InlineData("password", "", "required")]
    [InlineData("password", "11", "too_short")]
    [InlineData("password", "129", "too_long")]
    [InlineData("password", "password1234", "breached")]
    public async Task Register_InvalidField_CreatesNothing(string field, string value, string code)
    {
        var marker = $"Geçersiz {Guid.NewGuid():N}";
        var fields = new Dictionary<string, string>
        {
            ["organizationName"] = marker,
            ["fullName"] = "Ayşe Yılmaz",
            ["email"] = AuthClient.NewEmail(),
            ["password"] = AuthClient.NewPassword(),
        };
        fields[field] = value switch
        {
            "101" => new string('k', 101),
            "255" => new string('a', 255 - "@atlas.com".Length) + "@atlas.com",
            "11" => new string('p', 11),
            "129" => new string('p', 129),
            _ => value,
        };
        using var response = await client.RegisterAsync(fields["organizationName"], fields["fullName"], fields["email"], fields["password"]);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await AuthClient.ProblemAsync(response);
        Assert.Equal("validation_failed", problem.GetProperty("code").GetString());
        Assert.Equal(code, problem.GetProperty("errors").GetProperty(field).GetString());
        Assert.Null(AuthClient.SessionCookie(response));
        if (field == "organizationName")
        {
            // Kurum adı geçersizken e-posta ve parola geçerli: kayıt olsaydı bunlarla giriş yapılabilirdi.
            using var other = new AuthClient(factory.CreateHttpsClient());
            using var login = await other.LoginAsync(fields["email"], fields["password"]);
            Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
        }
        else
        {
            Assert.Null(await OrganizationAsync(marker));
        }
    }

    [Fact]
    public async Task Register_BoundaryLengths_AreAccepted()
    {
        var organization = Guid.NewGuid().ToString("N") + new string('k', 100 - 32);
        var email = Guid.NewGuid().ToString("N") + new string('a', 254 - 32 - "@atlas.com".Length) + "@atlas.com";

        using var atMax = await client.RegisterAsync(organization, new string('a', 100), email, new string('ş', 64) + new string('z', 64));
        Assert.Equal(HttpStatusCode.OK, atMax.StatusCode);

        using var other = new AuthClient(factory.CreateHttpsClient());
        using var atMin = await other.RegisterAsync($"Kısa {Guid.NewGuid():N}", "A", AuthClient.NewEmail(), "çok-uzun-giz");
        Assert.Equal(HttpStatusCode.OK, atMin.StatusCode);
    }

    [Fact]
    public async Task Register_ExistingEmailAnyCase_GenericResponse()
    {
        var owner = await client.RegisterOwnerAsync();
        var secondName = $"İkinci {Guid.NewGuid():N}";

        using var second = new AuthClient(factory.CreateHttpsClient());
        using var response = await second.RegisterAsync(secondName, "Başka Kişi", owner.Email.ToUpperInvariant(), AuthClient.NewPassword());
        var body = await response.Content.ReadAsStringAsync(Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await AuthClient.ProblemAsync(response);
        Assert.Equal("registration_failed", problem.GetProperty("code").GetString());
        Assert.Equal("Kayıt tamamlanamadı. Bu e-postayla bir hesabınız varsa giriş yapın.", problem.GetProperty("title").GetString());
        Assert.DoesNotContain(owner.Email, body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("kayıtlı", body, StringComparison.OrdinalIgnoreCase);
        Assert.Null(AuthClient.SessionCookie(response));
        Assert.Null(await OrganizationAsync(secondName));
    }

    [Fact]
    public async Task Register_ConcurrentSameEmail_OnlyOneSucceeds()
    {
        var email = AuthClient.NewEmail();
        var names = Enumerable.Range(0, 4).Select(i => $"Yarış {i} {Guid.NewGuid():N}").ToList();
        var clients = Enumerable.Range(0, 4).Select(_ => new AuthClient(factory.CreateHttpsClient())).ToList();
        foreach (var c in clients)
        {
            await c.RefreshCsrfAsync();
        }

        var responses = await Task.WhenAll(clients.Select((c, i) =>
            c.Http.PostAsync(
                new Uri("/api/auth/register", UriKind.Relative),
                System.Net.Http.Json.JsonContent.Create(new { organizationName = names[i], fullName = "Ayşe", email, password = AuthClient.NewPassword() }),
                Ct)));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(3, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        foreach (var r in responses)
        {
            r.Dispose();
        }

        clients.ForEach(c => c.Dispose());

        // Kaybeden kayıtların kurum ve kullanıcısı da geri alınır: iki depo tek işlemde (review round 1, L-5).
        var created = 0;
        foreach (var name in names)
        {
            created += await OrganizationAsync(name) is null ? 0 : 1;
        }

        Assert.Equal(1, created);
    }

    public async ValueTask DisposeAsync()
    {
        client.Dispose();
        await factory.DisposeAsync();
    }

    private async Task<CompanyScorecard.Identity.Domain.Organization?> OrganizationAsync(string name)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        return await db.Organizations.SingleOrDefaultAsync(o => o.Name == name.Trim(), Ct);
    }
}
