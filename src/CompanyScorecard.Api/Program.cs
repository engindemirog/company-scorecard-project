using System.Threading.RateLimiting;
using CompanyScorecard.Api;
using CompanyScorecard.Api.Auth;
using CompanyScorecard.Api.Errors;
using CompanyScorecard.Api.Health;
using CompanyScorecard.Api.Tenancy;
using CompanyScorecard.Customers.Infrastructure;
using CompanyScorecard.Identity;
using CompanyScorecard.Identity.Infrastructure;
using CompanyScorecard.SharedKernel.Tenancy;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Scorecard") ?? string.Empty;

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Varsayılan ret: politikası olmayan uç nokta kimlik ister; açık uç noktalar AllowAnonymous taşır (docs/security.md).
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(SessionValidation.Configure);
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
    .AddPolicy(AuthEndpoints.SignedInPolicy, p => p.RequireAuthenticatedUser());

// CSRF (spec 0002, Gereksinim 12): önyüz belirteci /api/auth/csrf'ten alır, X-CSRF-TOKEN başlığıyla gönderir.
builder.Services.AddAntiforgery(o =>
{
    o.HeaderName = "X-CSRF-TOKEN";
    o.Cookie.Name = "sk_csrf";
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.Strict;
});

// Aynı istemci adresinden giriş + kayıt: dakikada 20 (spec 0002, Gereksinim 7).
builder.Services.AddRateLimiter(o =>
{
    o.OnRejected = (ctx, _) => new ValueTask(ApiProblems.WriteAsync(
        ctx.HttpContext, StatusCodes.Status429TooManyRequests, ApiProblems.RateLimited, "Çok fazla istek. Biraz sonra tekrar deneyin."));
    o.AddPolicy(AuthEndpoints.RateLimitPolicy, http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantContext, SessionTenantContext>();
builder.Services.AddDbContext<IdentityDbContext>(o => o.UseScorecardPostgres(connectionString, IdentityDbContext.Schema));
builder.Services.AddDbContext<CustomersDbContext>(o => o.UseScorecardPostgres(connectionString, CustomersDbContext.Schema));
builder.Services.AddIdentityModule(o => o.UseScorecardPostgres(connectionString, IdentityModule.CredentialsSchema));

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>(HealthResponse.DatabaseCheckName, timeout: DatabaseHealthCheck.Timeout);

var app = builder.Build();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapScorecardHealth();
app.MapAuth();

if (app.Environment.IsDevelopment())
{
    await app.MigrateScorecardDatabaseAsync();
}

await app.RunAsync();

/// <summary>WebApplicationFactory için görünür giriş noktası.</summary>
public partial class Program;
