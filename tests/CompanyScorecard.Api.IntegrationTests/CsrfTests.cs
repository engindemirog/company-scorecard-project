using System.Net;

namespace CompanyScorecard.Api.IntegrationTests;

/// <summary>spec 0002, AC-12: CSRF belirteci olmayan kayıt, giriş ve çıkış reddedilir; durum değişmez.</summary>
[Trait("Category", "Integration")]
public sealed class CsrfTests : IAsyncDisposable
{
    private readonly ScorecardApiFactory factory;

    public CsrfTests(PostgresFixture postgres)
    {
        factory = new ScorecardApiFactory(postgres.ConnectionString);
    }

    [Fact]
    public async Task StateChangingAuthRequests_WithoutToken_AreRejected()
    {
        // Kayıt: belirteçsiz istek kurum açmaz.
        using var anonymous = new AuthClient(factory.CreateHttpsClient());
        var email = AuthClient.NewEmail();
        var password = AuthClient.NewPassword();
        using (var register = await anonymous.RegisterAsync($"CSRF {Guid.NewGuid():N}", "Ayşe", email, password, withCsrf: false))
        {
            await AssertRejectedAsync(register);
        }

        using (var login = await anonymous.LoginAsync(email, password))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
        }

        // Giriş: doğru bilgilerle bile belirteçsiz istek oturum açmaz.
        using var owner = new AuthClient(factory.CreateHttpsClient());
        var registered = await owner.RegisterOwnerAsync();
        using var other = new AuthClient(factory.CreateHttpsClient());
        using (var login = await other.LoginAsync(registered.Email, registered.Password, withCsrf: false))
        {
            await AssertRejectedAsync(login);
        }

        using (var me = await other.MeAsync())
        {
            Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
        }

        // Çıkış: belirteçsiz istek oturumu kapatmaz.
        using (var logout = await owner.LogoutAsync(withCsrf: false))
        {
            await AssertRejectedAsync(logout);
        }

        using (var me = await owner.MeAsync())
        {
            Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        }
    }

    [Fact]
    public async Task TokenIssuedToAnotherBrowser_IsRejected()
    {
        using var attacker = new AuthClient(factory.CreateHttpsClient());
        await attacker.RefreshCsrfAsync();
        var stolen = attacker.Http.DefaultRequestHeaders.GetValues(AuthClient.CsrfHeader).Single();

        using var victim = new AuthClient(factory.CreateHttpsClient());
        var registered = await victim.RegisterOwnerAsync();
        victim.Http.DefaultRequestHeaders.Remove(AuthClient.CsrfHeader);
        victim.Http.DefaultRequestHeaders.Add(AuthClient.CsrfHeader, stolen);
        using var logout = await victim.Http.PostAsync(new Uri("/api/auth/logout", UriKind.Relative), content: null, TestContext.Current.CancellationToken);

        await AssertRejectedAsync(logout);
        Assert.NotNull(registered.SessionCookie);
    }

    public async ValueTask DisposeAsync() => await factory.DisposeAsync();

    private static async Task AssertRejectedAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await AuthClient.ProblemAsync(response);
        Assert.Equal("csrf_invalid", problem.GetProperty("code").GetString());
        Assert.Null(AuthClient.SessionCookie(response));
    }
}
