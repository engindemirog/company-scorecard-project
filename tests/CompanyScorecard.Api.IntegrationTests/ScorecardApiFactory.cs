using CompanyScorecard.Customers.Infrastructure;
using CompanyScorecard.Identity.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CompanyScorecard.Api.IntegrationTests;

/// <summary>Gerçek API host'u; bağlantı dizesi testten gelir. Ortam: Testing (startup'ta migration yok).</summary>
public sealed class ScorecardApiFactory : WebApplicationFactory<Program>
{
    /// <summary>Yalnız testte eklenen sonda: organizasyon bağlamı olmadan organizasyona ait veri sorgular (plan 0001, R-4).</summary>
    public const string TenantProbePath = "/test/tenant-probe";

    private readonly string connectionString;

    public ScorecardApiFactory(string connectionString)
    {
        this.connectionString = connectionString;
    }

    public async Task MigrateAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<CustomersDbContext>().Database.MigrateAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Scorecard", connectionString);
        builder.ConfigureServices(services => services.AddTransient<IStartupFilter, TenantProbeStartupFilter>());
    }

    private sealed class TenantProbeStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            // Sonda ana hattın önünde dallanır (kimlik zorunluluğu dışında); hata işleme gerçek
            // GlobalExceptionHandler ve ProblemDetails servisiyle yapılır.
            app.Map(TenantProbePath, probe =>
            {
                probe.UseExceptionHandler();
                probe.Run(async context =>
                {
                    var db = context.RequestServices.GetRequiredService<CustomersDbContext>();
                    var count = await db.Customers.CountAsync();
                    await context.Response.WriteAsync(count.ToString(System.Globalization.CultureInfo.InvariantCulture));
                });
            });
            next(app);
        };
    }
}
