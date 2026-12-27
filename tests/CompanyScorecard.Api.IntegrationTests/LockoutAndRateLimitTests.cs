using System.Net;

namespace CompanyScorecard.Api.IntegrationTests;

/// <summary>spec 0002, AC-8: 5 başarısız denemede 15 dakika kapanma; istemci adresi başına dakikada 20 istek.</summary>
[Trait("Category", "Integration")]
public sealed class LockoutAndRateLimitTests : IAsyncDisposable
{
    private readonly ScorecardApiFactory factory;
    private readonly AuthClient client;

    public LockoutAndRateLimitTests(PostgresFixture postgres)
    {
        factory = new ScorecardApiFactory(postgres.ConnectionString);
        client = new AuthClient(factory.CreateHttpsClient());
    }

    [Fact]
    public async Task FifthFailure_Locks15Minutes()
    {
        var owner = await RegisterAsync();

        for (var attempt = 1; attempt <= 4; attempt++)
        {
            await AssertLoginAsync(owner.Email, "yanlis-parola-uzun", HttpStatusCode.Unauthorized, "invalid_credentials");
        }

        await AssertLoginAsync(owner.Email, "yanlis-parola-uzun", HttpStatusCode.TooManyRequests, "login_locked");
        await AssertLoginAsync(owner.Email, owner.Password, HttpStatusCode.TooManyRequests, "login_locked");

        factory.Time.Advance(TimeSpan.FromMinutes(15) - TimeSpan.FromSeconds(1));
        await AssertLoginAsync(owner.Email, owner.Password, HttpStatusCode.TooManyRequests, "login_locked");

        factory.Time.Advance(TimeSpan.FromSeconds(1));
        await AssertLoginAsync(owner.Email, owner.Password, HttpStatusCode.OK, code: null);
    }

    [Fact]
    public async Task ParallelFailures_StillLock_AndNeverFail500()
    {
        // Review round 1, H-2: eş zamanlı hatalar sayacı birbirinin üzerine yazamaz; ilk satır yarışı 500 vermez.
        var owner = await RegisterAsync();
        var clients = Enumerable.Range(0, 10).Select(_ => new AuthClient(factory.CreateHttpsClient())).ToList();
        foreach (var c in clients)
        {
            await c.RefreshCsrfAsync();
        }

        var responses = await Task.WhenAll(clients.Select(c => c.Http.PostAsync(
            new Uri("/api/auth/login", UriKind.Relative),
            System.Net.Http.Json.JsonContent.Create(new { email = owner.Email, password = "yanlis-parola-uzun" }),
            TestContext.Current.CancellationToken)));

        Assert.All(responses, r => Assert.True(
            r.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.TooManyRequests,
            $"beklenmeyen durum: {(int)r.StatusCode}"));
        Assert.True(responses.Count(r => r.StatusCode == HttpStatusCode.Unauthorized) <= 4, "kapanmadan önce en fazla 4 hata 401 alır");
        foreach (var r in responses)
        {
            r.Dispose();
        }

        clients.ForEach(c => c.Dispose());
        await AssertLoginAsync(owner.Email, owner.Password, HttpStatusCode.TooManyRequests, "login_locked");
    }

    [Fact]
    public async Task SuccessAfterFour_ResetsCounter()
    {
        var owner = await RegisterAsync();

        for (var attempt = 1; attempt <= 4; attempt++)
        {
            await AssertLoginAsync(owner.Email, "yanlis-parola-uzun", HttpStatusCode.Unauthorized, "invalid_credentials");
        }

        await AssertLoginAsync(owner.Email, owner.Password, HttpStatusCode.OK, code: null);

        for (var attempt = 1; attempt <= 4; attempt++)
        {
            await AssertLoginAsync(owner.Email, "yanlis-parola-uzun", HttpStatusCode.Unauthorized, "invalid_credentials");
        }

        await AssertLoginAsync(owner.Email, "yanlis-parola-uzun", HttpStatusCode.TooManyRequests, "login_locked");
    }

    [Fact]
    public async Task UnknownEmail_LocksTheSame()
    {
        var unknown = AuthClient.NewEmail();

        for (var attempt = 1; attempt <= 4; attempt++)
        {
            await AssertLoginAsync(unknown, "yanlis-parola-uzun", HttpStatusCode.Unauthorized, "invalid_credentials");
        }

        var problem = await AssertLoginAsync(unknown.ToUpperInvariant(), "yanlis-parola-uzun", HttpStatusCode.TooManyRequests, "login_locked");
        Assert.Equal("Çok fazla deneme. 15 dakika sonra tekrar deneyin.", problem?.GetProperty("title").GetString());
    }

    [Fact]
    public async Task TwentyFirstRequestPerMinute_Returns429()
    {
        // Giriş ve kayıt aynı sayacı paylaşır: 20 giriş, ardından 21. istek olarak kayıt.
        await client.RefreshCsrfAsync();
        for (var request = 1; request <= 20; request++)
        {
            await AssertLoginAsync(AuthClient.NewEmail(), "yanlis-parola-uzun", HttpStatusCode.Unauthorized, "invalid_credentials");
        }

        using var twentyFirst = await client.RegisterAsync($"Sınır {Guid.NewGuid():N}", "Ayşe", AuthClient.NewEmail(), AuthClient.NewPassword());

        Assert.Equal(HttpStatusCode.TooManyRequests, twentyFirst.StatusCode);
        var problem = await AuthClient.ProblemAsync(twentyFirst);
        Assert.Equal("rate_limited", problem.GetProperty("code").GetString());
        Assert.Equal("Çok fazla istek. Biraz sonra tekrar deneyin.", problem.GetProperty("title").GetString());
    }

    public async ValueTask DisposeAsync()
    {
        client.Dispose();
        await factory.DisposeAsync();
    }

    private async Task<AuthClient.Registered> RegisterAsync()
    {
        // Kayıt ayrı bir istemciden: bu sınıfın istemcisi oturumsuz kalır.
        using var registrar = new AuthClient(factory.CreateHttpsClient());
        return await registrar.RegisterOwnerAsync();
    }

    private async Task<System.Text.Json.JsonElement?> AssertLoginAsync(string email, string password, HttpStatusCode status, string? code)
    {
        using var response = await client.LoginAsync(email, password);
        Assert.Equal(status, response.StatusCode);
        if (code is null)
        {
            await client.LogoutAsync();
            return null;
        }

        var problem = await AuthClient.ProblemAsync(response);
        Assert.Equal(code, problem.GetProperty("code").GetString());
        return problem;
    }
}
