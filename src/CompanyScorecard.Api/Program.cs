using CompanyScorecard.Api;
using CompanyScorecard.Api.Errors;
using CompanyScorecard.Api.Health;
using CompanyScorecard.Api.Tenancy;
using CompanyScorecard.Customers.Infrastructure;
using CompanyScorecard.Identity.Infrastructure;
using CompanyScorecard.SharedKernel.Tenancy;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Scorecard") ?? string.Empty;

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Varsayılan ret: politikası olmayan uç nokta kimlik ister; açık uç noktalar AllowAnonymous taşır (docs/security.md).
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    // API: giriş sayfasına yönlendirme yok; 401 / 403 döner.
    o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
});
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddScoped<ITenantContext, SessionTenantContext>();
builder.Services.AddDbContext<IdentityDbContext>(o => o.UseScorecardPostgres(connectionString, IdentityDbContext.Schema));
builder.Services.AddDbContext<CustomersDbContext>(o => o.UseScorecardPostgres(connectionString, CustomersDbContext.Schema));

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>(HealthResponse.DatabaseCheckName, timeout: DatabaseHealthCheck.Timeout);

var app = builder.Build();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();

app.MapScorecardHealth();

if (app.Environment.IsDevelopment())
{
    await app.MigrateScorecardDatabaseAsync();
}

await app.RunAsync();

/// <summary>WebApplicationFactory için görünür giriş noktası.</summary>
public partial class Program;
