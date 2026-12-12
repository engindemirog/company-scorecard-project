using System.Net;
using System.Text.Json;

namespace CompanyScorecard.Api.IntegrationTests;

/// <summary>spec 0002, AC-6, AC-7.</summary>
[Trait("Category", "Integration")]
public sealed class LoginTests : IAsyncDisposable
{
    private readonly ScorecardApiFactory factory;

    public LoginTests(PostgresFixture postgres)
    {
        factory = new ScorecardApiFactory(postgres.ConnectionString);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Login_Valid_SetsHardenedCookie()
    {
        var owner = await RegisterAsync();
        using var client = new AuthClient(factory.CreateHttpsClient());

        using var response = await client.LoginAsync($"  {owner.Email.ToUpperInvariant()} ", owner.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cookie = AuthClient.SessionCookie(response);
        Assert.NotNull(cookie);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        Assert.Equal("/", json.RootElement.GetProperty("redirectTo").GetString());
        Assert.Equal(owner.OrganizationName, json.RootElement.GetProperty("user").GetProperty("organizationName").GetString());

        using var me = await client.MeAsync();
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Theory]
    [InlineData("/karne?ceyrek=4", "/karne?ceyrek=4")]
    [InlineData("https://kotu.example/", "/")]
    [InlineData("//kotu.example", "/")]
    public async Task Login_ReturnUrl_OnlyInternal(string returnUrl, string expected)
    {
        var owner = await RegisterAsync();
        using var client = new AuthClient(factory.CreateHttpsClient());

        using var response = await client.LoginAsync(owner.Email, owner.Password, returnUrl);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        Assert.Equal(expected, json.RootElement.GetProperty("redirectTo").GetString());
    }

    [Fact]
    public async Task WrongPassword_And_UnknownEmail_AreIndistinguishable()
    {
        var owner = await RegisterAsync();
        using var client = new AuthClient(factory.CreateHttpsClient());

        using var wrongPassword = await client.LoginAsync(owner.Email, owner.Password + "x");
        using var unknownEmail = await client.LoginAsync(AuthClient.NewEmail(), owner.Password);

        foreach (var response in new[] { wrongPassword, unknownEmail })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            Assert.Null(AuthClient.SessionCookie(response));
        }

        var a = await AuthClient.ProblemAsync(wrongPassword);
        var b = await AuthClient.ProblemAsync(unknownEmail);
        Assert.Equal("invalid_credentials", a.GetProperty("code").GetString());
        Assert.Equal("E-posta veya parola hatalı.", a.GetProperty("title").GetString());
        Assert.Equal(Shape(a), Shape(b));
    }

    public async ValueTask DisposeAsync() => await factory.DisposeAsync();

    /// <summary>İsteğe özgü traceId dışındaki her alan.</summary>
    private static string Shape(JsonElement problem) =>
        string.Join("|", problem.EnumerateObject().Where(p => p.Name != "traceId").Select(p => $"{p.Name}={p.Value}"));

    private async Task<AuthClient.Registered> RegisterAsync()
    {
        using var registrar = new AuthClient(factory.CreateHttpsClient());
        return await registrar.RegisterOwnerAsync();
    }
}
