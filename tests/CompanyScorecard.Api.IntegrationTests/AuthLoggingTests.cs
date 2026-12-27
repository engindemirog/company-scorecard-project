using CompanyScorecard.Identity.Application;

namespace CompanyScorecard.Api.IntegrationTests;

/// <summary>spec 0002, AC-16: parola hiç, e-posta yalnız maskeli loglanır; başarısız giriş ve kapanma kişisel veri taşımaz.</summary>
[Trait("Category", "Integration")]
public sealed class AuthLoggingTests : IAsyncDisposable
{
    private readonly ScorecardApiFactory factory;

    public AuthLoggingTests(PostgresFixture postgres)
    {
        factory = new ScorecardApiFactory(postgres.ConnectionString);
    }

    [Fact]
    public async Task Logs_NeverContainPassword_EmailMasked()
    {
        var local = $"selin{Guid.NewGuid():N}";
        var email = $"{local}@atlasmuhendislik.com.tr";
        var password = $"Gizli-Parola-{Guid.NewGuid():N}";
        var unknown = $"bilinmeyen{Guid.NewGuid():N}@atlas.com";

        using (var owner = new AuthClient(factory.CreateHttpsClient()))
        {
            using var register = await owner.RegisterAsync($"Log {Guid.NewGuid():N}", "Selin Kaya", email, password);
            Assert.Equal(System.Net.HttpStatusCode.OK, register.StatusCode);
        }

        using var client = new AuthClient(factory.CreateHttpsClient());
        for (var attempt = 1; attempt <= 5; attempt++)
        {
            using var wrong = await client.LoginAsync(email, password + "-yanlis");
            using var none = await client.LoginAsync(unknown, password);
        }

        using var locked = await client.LoginAsync(email, password);
        using var duplicate = await client.RegisterAsync($"Log2 {Guid.NewGuid():N}", "Selin Kaya", email, password);

        var lines = factory.Logs.Lines.ToList();
        Assert.NotEmpty(lines);
        Assert.DoesNotContain(lines, l => l.Contains(password, StringComparison.Ordinal));
        Assert.DoesNotContain(lines, l => l.Contains(local, StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(lines, l => l.Contains("bilinmeyen", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(lines, l => l.Contains("organization registered", StringComparison.Ordinal) && l.Contains("s***@atlasmuhendislik.com.tr", StringComparison.Ordinal));

        var loginEvents = lines.Where(l => l.Contains("login ", StringComparison.Ordinal)).ToList();
        Assert.Contains(loginEvents, l => l.Contains("login failed", StringComparison.Ordinal));
        Assert.Contains(loginEvents, l => l.Contains("login locked", StringComparison.Ordinal));
        Assert.Contains(loginEvents, l => l.Contains("login refused while locked", StringComparison.Ordinal));
        Assert.All(loginEvents, l => Assert.DoesNotContain("@", l, StringComparison.Ordinal));

        // E-postadan türetilen değer (kısıtlama anahtarı ya da öneki) de loglanmaz (review round 1, M-1).
        foreach (var derived in new[] { EmailAddress.ThrottleKey(email), EmailAddress.ThrottleKey(unknown) })
        {
            Assert.DoesNotContain(lines, l => l.Contains(derived[..8], StringComparison.OrdinalIgnoreCase));
        }
    }

    public async ValueTask DisposeAsync() => await factory.DisposeAsync();
}
