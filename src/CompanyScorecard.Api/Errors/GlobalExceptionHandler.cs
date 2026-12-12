using CompanyScorecard.SharedKernel.Tenancy;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CompanyScorecard.Api.Errors;

/// <summary>
/// Beklenmeyen her hata: 500 + ProblemDetails + traceId. Yığın izi, SQL ya da iç ayrıntı
/// kullanıcıya gitmez; loga kişisel veri yazılmaz (docs/conventions.md, Error handling).
/// </summary>
public sealed partial class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService problemDetails;
    private readonly ILogger<GlobalExceptionHandler> logger;

    public GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger)
    {
        this.problemDetails = problemDetails;
        this.logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        if (FindTenantContextMissing(exception) is not null)
        {
            LogTenantContextMissing(logger, httpContext.TraceIdentifier);
        }
        else
        {
            LogUnhandled(logger, exception.GetType().Name, httpContext.TraceIdentifier);
        }

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Beklenmeyen bir hata oluştu.",
            },
        });
    }

    private static TenantContextMissingException? FindTenantContextMissing(Exception? exception)
    {
        for (var e = exception; e is not null; e = e.InnerException)
        {
            if (e is TenantContextMissingException missing)
            {
                return missing;
            }
        }

        return null;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "tenant context missing (trace {TraceId})")]
    private static partial void LogTenantContextMissing(ILogger logger, string traceId);

    [LoggerMessage(Level = LogLevel.Error, Message = "unhandled {ExceptionType} (trace {TraceId})")]
    private static partial void LogUnhandled(ILogger logger, string exceptionType, string traceId);
}
