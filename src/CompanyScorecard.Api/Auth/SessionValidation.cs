using System.Security.Claims;
using CompanyScorecard.Identity.Application;
using CompanyScorecard.Identity.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace CompanyScorecard.Api.Auth;

/// <summary>
/// Oturum çerezi ve her istekteki sunucu tarafı denetimi (spec 0002, Gereksinim 8–9; plan 0002, R-4).
/// Çerezin kendi ömrü 7 günlük üst sınırdan uzundur: kararı her zaman oturum kaydı verir.
/// </summary>
public static class SessionValidation
{
    public const string CookieName = "sk_session";

    private const string ExpiredItemKey = "sk.session-expired";

    public static void Configure(CookieAuthenticationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Cookie.Name = CookieName;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = SessionService.AbsoluteTimeout + TimeSpan.FromDays(1);
        options.SlidingExpiration = false;
        options.Events.OnValidatePrincipal = ValidateAsync;

        // API: giriş sayfasına yönlendirme yok; 401 / 403 + ProblemDetails döner.
        options.Events.OnRedirectToLogin = ctx =>
        {
            var expired = ctx.HttpContext.Items.ContainsKey(ExpiredItemKey);
            return ApiProblems.WriteAsync(
                ctx.HttpContext,
                StatusCodes.Status401Unauthorized,
                expired ? ApiProblems.SessionExpired : ApiProblems.Unauthenticated,
                expired ? "Oturumunuz sona erdi." : "Giriş yapmanız gerekiyor.");
        };
        options.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
    }

    public static ClaimsPrincipal Principal(Guid userId, Guid organizationId, Guid sessionId) =>
        new(new ClaimsIdentity(
            [
                new Claim(SessionClaims.UserId, userId.ToString()),
                new Claim(SessionClaims.OrganizationId, organizationId.ToString()),
                new Claim(SessionClaims.SessionId, sessionId.ToString()),
            ],
            CookieAuthenticationDefaults.AuthenticationScheme,
            SessionClaims.UserId,
            roleType: null));

    public static bool TryRead(ClaimsPrincipal principal, out Guid userId, out Guid organizationId, out Guid sessionId)
    {
        ArgumentNullException.ThrowIfNull(principal);
        organizationId = Guid.Empty;
        sessionId = Guid.Empty;
        return Guid.TryParse(principal.FindFirst(SessionClaims.UserId)?.Value, out userId)
            && Guid.TryParse(principal.FindFirst(SessionClaims.OrganizationId)?.Value, out organizationId)
            && Guid.TryParse(principal.FindFirst(SessionClaims.SessionId)?.Value, out sessionId);
    }

    private static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        if (context.Principal is null || !TryRead(context.Principal, out var userId, out var organizationId, out var sessionId))
        {
            context.RejectPrincipal();
            return;
        }

        var sessions = context.HttpContext.RequestServices.GetRequiredService<SessionService>();
        var state = await sessions.ValidateAsync(sessionId, userId, organizationId, context.HttpContext.RequestAborted);
        if (state == SessionState.Active)
        {
            return;
        }

        if (state == SessionState.Expired)
        {
            context.HttpContext.Items[ExpiredItemKey] = true;
        }

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
