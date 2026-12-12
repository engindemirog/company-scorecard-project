using Microsoft.AspNetCore.Mvc;

namespace CompanyScorecard.Api.Auth;

/// <summary>Kimlik akışının sabit hata kodları (docs/security.md: ProblemDetails + sabit kod).</summary>
public static class ApiProblems
{
    public const string InvalidCredentials = "invalid_credentials";
    public const string LoginLocked = "login_locked";
    public const string RateLimited = "rate_limited";
    public const string RegistrationFailed = "registration_failed";
    public const string ValidationFailed = "validation_failed";
    public const string CsrfInvalid = "csrf_invalid";
    public const string Unauthenticated = "unauthenticated";
    public const string SessionExpired = "session_expired";

    public static IResult Result(int status, string code, string title, IDictionary<string, object?>? extensions = null)
    {
        var problem = new Dictionary<string, object?>(StringComparer.Ordinal) { ["code"] = code };
        if (extensions is not null)
        {
            foreach (var (key, value) in extensions)
            {
                problem[key] = value;
            }
        }

        return Results.Problem(statusCode: status, title: title, extensions: problem);
    }

    public static async Task WriteAsync(HttpContext httpContext, int status, string code, string title)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        httpContext.Response.StatusCode = status;
        var service = httpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
        var details = new ProblemDetails { Status = status, Title = title };
        details.Extensions["code"] = code;
        await service.WriteAsync(new ProblemDetailsContext { HttpContext = httpContext, ProblemDetails = details });
    }
}
