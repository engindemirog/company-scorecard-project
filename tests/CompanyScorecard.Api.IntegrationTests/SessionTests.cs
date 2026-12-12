using System.Net;

namespace CompanyScorecard.Api.IntegrationTests;

/// <summary>spec 0002, AC-9 (hareketsizlik ve 7 gün üst sınır), AC-10 (çıkış).</summary>
[Trait("Category", "Integration")]
public sealed class SessionTests : IAsyncDisposable
{
    private readonly ScorecardApiFactory factory;
    private readonly AuthClient client;

    public SessionTests(PostgresFixture postgres)
    {
        factory = new ScorecardApiFactory(postgres.ConnectionString);
        client = new AuthClient(factory.CreateHttpsClient());
    }

    [Fact]
    public async Task Idle8Hours_Expires()
    {
        var owner = await client.RegisterOwnerAsync();
        Assert.NotNull(owner.SessionCookie);
        var cookie = owner.SessionCookie.Split(';')[0];

        factory.Time.Advance(TimeSpan.FromHours(8) - TimeSpan.FromMinutes(1));
        await AssertMeAsync(HttpStatusCode.OK, code: null);

        factory.Time.Advance(TimeSpan.FromHours(8));

        // Aynı çerezle gelen her istek "süresi doldu" der: eş zamanlı iki istek ya da yenileme mesajı kaybettirmez
        // (VERIFY round 1, L-1). Süresi dolan oturum geri gelmez.
        using var replay = factory.CreateHttpsClient(handleCookies: false);
        foreach (var attempt in Enumerable.Range(1, 2))
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
            request.Headers.Add("Cookie", cookie);
            using var response = await replay.SendAsync(request, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal("session_expired", (await AuthClient.ProblemAsync(response)).GetProperty("code").GetString());
        }

        // Çerezi silinmiş tarayıcı artık oturumsuzdur.
        await AssertMeAsync(HttpStatusCode.Unauthorized, "session_expired");
        await AssertMeAsync(HttpStatusCode.Unauthorized, "unauthenticated");
    }

    [Fact]
    public async Task ActiveUse_Lasts_ButNotPast7Days()
    {
        await client.RegisterOwnerAsync();

        // Her 7 saatte bir kullanılan oturum hareketsizlikten düşmez: 23 × 7 = 161 saat.
        for (var use = 1; use <= 23; use++)
        {
            factory.Time.Advance(TimeSpan.FromHours(7));
            await AssertMeAsync(HttpStatusCode.OK, code: null);
        }

        // 24 × 7 = 168 saat = 7 gün: kullanımdan bağımsız üst sınır.
        factory.Time.Advance(TimeSpan.FromHours(7));
        await AssertMeAsync(HttpStatusCode.Unauthorized, "session_expired");
    }

    [Fact]
    public async Task AfterLogout_OldCookie_Gets401()
    {
        var owner = await client.RegisterOwnerAsync();
        Assert.NotNull(owner.SessionCookie);
        var oldCookie = owner.SessionCookie.Split(';')[0];

        using var logout = await client.LogoutAsync();
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        await AssertMeAsync(HttpStatusCode.Unauthorized, "unauthenticated");

        // Çıkıştan önce kopyalanmış çerez de artık geçersizdir: oturum sunucuda kapandı.
        using var replay = factory.CreateHttpsClient(handleCookies: false);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Add("Cookie", oldCookie);
        using var response = await replay.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore, "kimlik yanıtları önbelleğe alınmaz");
    }

    public async ValueTask DisposeAsync()
    {
        client.Dispose();
        await factory.DisposeAsync();
    }

    private async Task AssertMeAsync(HttpStatusCode status, string? code)
    {
        using var response = await client.MeAsync();
        Assert.Equal(status, response.StatusCode);
        if (code is not null)
        {
            var problem = await AuthClient.ProblemAsync(response);
            Assert.Equal(code, problem.GetProperty("code").GetString());
        }
    }
}
