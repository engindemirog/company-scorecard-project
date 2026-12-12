using System.Net.Http.Json;
using System.Text.Json;

namespace CompanyScorecard.Api.IntegrationTests;

/// <summary>Önyüzün yaptığını yapan istemci: CSRF belirtecini alır, X-CSRF-TOKEN başlığıyla gönderir, çerezleri tutar.</summary>
public sealed class AuthClient : IDisposable
{
    public const string CsrfHeader = "X-CSRF-TOKEN";

    public AuthClient(HttpClient http)
    {
        Http = http;
    }

    public HttpClient Http { get; }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static string NewEmail() => $"sahip-{Guid.NewGuid():N}@atlas.com.tr";

    public static string NewPassword() => $"Uzun-Parola-{Guid.NewGuid():N}";

    public async Task RefreshCsrfAsync()
    {
        using var response = await Http.GetAsync(new Uri("/api/auth/csrf", UriKind.Relative), Ct);
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        Http.DefaultRequestHeaders.Remove(CsrfHeader);
        Http.DefaultRequestHeaders.Add(CsrfHeader, json.RootElement.GetProperty("token").GetString());
    }

    public async Task<HttpResponseMessage> RegisterAsync(string organizationName, string fullName, string email, string password, bool withCsrf = true)
    {
        await PrepareAsync(withCsrf);
        return await Http.PostAsJsonAsync("/api/auth/register", new { organizationName, fullName, email, password }, Ct);
    }

    public async Task<HttpResponseMessage> LoginAsync(string email, string password, string? returnUrl = null, bool withCsrf = true)
    {
        await PrepareAsync(withCsrf);
        return await Http.PostAsJsonAsync("/api/auth/login", new { email, password, returnUrl }, Ct);
    }

    public async Task<HttpResponseMessage> LogoutAsync(bool withCsrf = true)
    {
        await PrepareAsync(withCsrf);
        return await Http.PostAsync(new Uri("/api/auth/logout", UriKind.Relative), content: null, Ct);
    }

    public Task<HttpResponseMessage> MeAsync() => Http.GetAsync(new Uri("/api/auth/me", UriKind.Relative), Ct);

    /// <summary>Geçerli bir kayıt; kullanıcı oturum açık kalır.</summary>
    public async Task<Registered> RegisterOwnerAsync(string? organizationName = null)
    {
        var email = NewEmail();
        var password = NewPassword();
        var organization = organizationName ?? $"Atlas Mühendislik {Guid.NewGuid():N}";
        using var response = await RegisterAsync(organization, "Ayşe Yılmaz", email, password);
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        var organizationId = json.RootElement.GetProperty("user").GetProperty("organizationId").GetGuid();
        return new Registered(email, password, organization, organizationId, SessionCookie(response));
    }

    public static async Task<JsonElement> ProblemAsync(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        return json.RootElement.Clone();
    }

    public static string? SessionCookie(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var cookies)
            ? cookies.FirstOrDefault(c => c.StartsWith("sk_session=", StringComparison.Ordinal) && !c.StartsWith("sk_session=;", StringComparison.Ordinal))
            : null;

    public void Dispose() => Http.Dispose();

    private async Task PrepareAsync(bool withCsrf)
    {
        if (withCsrf)
        {
            await RefreshCsrfAsync();
        }
        else
        {
            Http.DefaultRequestHeaders.Remove(CsrfHeader);
        }
    }

    public sealed record Registered(string Email, string Password, string OrganizationName, Guid OrganizationId, string? SessionCookie);
}
