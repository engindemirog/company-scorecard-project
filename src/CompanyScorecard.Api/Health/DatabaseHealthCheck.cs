using CompanyScorecard.Identity.Infrastructure;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CompanyScorecard.Api.Health;

/// <summary>Veritabanına bağlanılabiliyor mu? Ayrıntı döndürmez (spec 0001, AC-9).</summary>
public sealed class DatabaseHealthCheck : IHealthCheck
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

    private readonly IdentityDbContext db;

    public DatabaseHealthCheck(IdentityDbContext db)
    {
        this.db = db;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            return await db.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy();
        }
#pragma warning disable CA1031 // Sağlık kontrolü her hatayı "down" olarak raporlar; ayrıntı bilerek atılır.
        catch (Exception)
#pragma warning restore CA1031
        {
            return HealthCheckResult.Unhealthy();
        }
    }
}
