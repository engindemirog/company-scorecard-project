using Microsoft.AspNetCore.Antiforgery;

namespace CompanyScorecard.Api.Auth;

/// <summary>Durum değiştiren uç noktanın CSRF denetimi taşıdığını gösterir; mimari testi bunu arar (spec 0002, AC-12).</summary>
public sealed class CsrfProtectedMetadata;

/// <summary>
/// İstekteki <c>X-CSRF-TOKEN</c> başlığını çerezdeki belirteçle doğrular; geçersizse uç nokta hiç
/// çalışmaz ve 400 + <c>csrf_invalid</c> döner (spec 0002, Gereksinim 12).
/// </summary>
public sealed class AntiforgeryFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);
        var antiforgery = context.HttpContext.RequestServices.GetRequiredService<IAntiforgery>();
        if (!await antiforgery.IsRequestValidAsync(context.HttpContext))
        {
            return ApiProblems.Result(StatusCodes.Status400BadRequest, ApiProblems.CsrfInvalid, "İstek doğrulanamadı. Sayfayı yenileyip yeniden deneyin.");
        }

        return await next(context);
    }
}

public static class AntiforgeryFilterExtensions
{
    public static TBuilder RequireCsrf<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        builder.WithMetadata(new CsrfProtectedMetadata());
        builder.AddEndpointFilter<TBuilder, AntiforgeryFilter>();
        return builder;
    }
}
