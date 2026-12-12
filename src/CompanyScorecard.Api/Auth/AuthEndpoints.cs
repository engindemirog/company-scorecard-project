using CompanyScorecard.Identity.Application;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace CompanyScorecard.Api.Auth;

public sealed record RegisterRequest(string? OrganizationName, string? FullName, string? Email, string? Password);

public sealed record LoginRequest(string? Email, string? Password, string? ReturnUrl);

/// <summary>Kayıt, giriş, çıkış ve oturumdaki kullanıcı (spec 0002). Organizasyon kimliği istekten okunmaz.</summary>
public static class AuthEndpoints
{
    public const string RateLimitPolicy = "auth";

    /// <summary>Oturum açık her kullanıcı. Rol bazlı politikalar spec 0003 ile gelir.</summary>
    public const string SignedInPolicy = "signed-in";

    public static IEndpointRouteBuilder MapAuth(this IEndpointRouteBuilder endpoints)
    {
        var auth = endpoints.MapGroup("/api/auth").AddEndpointFilter(async (context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            return await next(context);
        });

        auth.MapGet("/csrf", (HttpContext http, IAntiforgery antiforgery) =>
            Results.Ok(new { token = antiforgery.GetAndStoreTokens(http).RequestToken })).AllowAnonymous();

        auth.MapPost("/register", RegisterAsync).AllowAnonymous().RequireRateLimiting(RateLimitPolicy).RequireCsrf();
        auth.MapPost("/login", LoginAsync).AllowAnonymous().RequireRateLimiting(RateLimitPolicy).RequireCsrf();
        auth.MapPost("/logout", LogoutAsync).RequireAuthorization(SignedInPolicy).RequireCsrf();
        auth.MapGet("/me", MeAsync).RequireAuthorization(SignedInPolicy);
        return endpoints;
    }

    private static async Task<IResult> RegisterAsync(
        RegisterRequest request, HttpContext http, RegistrationService registration, SessionService sessions, CancellationToken cancellationToken)
    {
        var result = await registration.RegisterAsync(
            new RegisterCommand(request.OrganizationName, request.FullName, request.Email, request.Password), cancellationToken);
        return result switch
        {
            RegistrationResult.Registered ok => await SignInAsync(http, sessions, ok.UserId, ok.OrganizationId, LoginService.DefaultReturnUrl, cancellationToken),
            RegistrationResult.Invalid invalid => ApiProblems.Result(
                StatusCodes.Status400BadRequest,
                ApiProblems.ValidationFailed,
                "Bazı alanlar geçersiz.",
                new Dictionary<string, object?>(StringComparer.Ordinal) { ["errors"] = invalid.Errors }),
            _ => ApiProblems.Result(
                StatusCodes.Status409Conflict,
                ApiProblems.RegistrationFailed,
                "Kayıt tamamlanamadı. Bu e-postayla bir hesabınız varsa giriş yapın."),
        };
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request, HttpContext http, LoginService login, SessionService sessions, CancellationToken cancellationToken)
    {
        var result = await login.LoginAsync(request.Email, request.Password, cancellationToken);
        return result switch
        {
            LoginResult.SignedIn ok => await SignInAsync(http, sessions, ok.UserId, ok.OrganizationId, LoginService.SafeReturnUrl(request.ReturnUrl), cancellationToken),
            LoginResult.Locked => ApiProblems.Result(
                StatusCodes.Status429TooManyRequests, ApiProblems.LoginLocked, "Çok fazla deneme. 15 dakika sonra tekrar deneyin."),
            _ => ApiProblems.Result(
                StatusCodes.Status401Unauthorized, ApiProblems.InvalidCredentials, "E-posta veya parola hatalı."),
        };
    }

    private static async Task<IResult> LogoutAsync(HttpContext http, SessionService sessions, CancellationToken cancellationToken)
    {
        if (SessionValidation.TryRead(http.User, out _, out _, out var sessionId))
        {
            await sessions.EndAsync(sessionId, cancellationToken);
        }

        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Results.NoContent();
    }

    private static async Task<IResult> MeAsync(HttpContext http, SessionService sessions, CancellationToken cancellationToken)
    {
        if (!SessionValidation.TryRead(http.User, out var userId, out _, out _))
        {
            return Results.Unauthorized();
        }

        var user = await sessions.GetCurrentUserAsync(userId, cancellationToken);
        return user is null ? Results.Unauthorized() : Results.Ok(user);
    }

    private static async Task<IResult> SignInAsync(
        HttpContext http, SessionService sessions, Guid userId, Guid organizationId, string redirectTo, CancellationToken cancellationToken)
    {
        // Önceki oturum (varsa) kapanır; yeni oturum yeni kimlikle açılır.
        if (SessionValidation.TryRead(http.User, out _, out _, out var previous))
        {
            await sessions.EndAsync(previous, cancellationToken);
        }

        var sessionId = await sessions.StartAsync(userId, organizationId, cancellationToken);
        var principal = SessionValidation.Principal(userId, organizationId, sessionId);
        await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, new AuthenticationProperties { IsPersistent = false });

        // Kullanıcı kartı yeni oturumun kurumuyla okunur (kiracı bağlamı talepten gelir).
        http.User = principal;
        var user = await sessions.GetCurrentUserAsync(userId, cancellationToken);
        return Results.Ok(new { user, redirectTo });
    }
}
