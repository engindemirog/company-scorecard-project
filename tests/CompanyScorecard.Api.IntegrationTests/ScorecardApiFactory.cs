using System.Collections.Concurrent;
using CompanyScorecard.Customers.Infrastructure;
using CompanyScorecard.Identity;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

namespace CompanyScorecard.Api.IntegrationTests;

/// <summary>
/// Gerçek API host'u; bağlantı dizesi testten gelir. Ortam: Testing (startup'ta migration yok).
/// Zaman <see cref="Time"/> ile ilerletilir (plan 0002, adım 5); loglar <see cref="Logs"/>'ta toplanır.
/// </summary>
public sealed class ScorecardApiFactory : WebApplicationFactory<Program>
{
    /// <summary>
    /// Yalnız testte eklenen sonda: oturumun kiracı bağlamıyla organizasyona ait veri sayar (plan 0001, R-4).
    /// Oturum yoksa bağlam boştur ve sorgu kiracı hatasıyla düşer.
    /// </summary>
    public const string TenantProbePath = "/test/tenant-probe";

    private readonly string connectionString;

    public ScorecardApiFactory(string connectionString)
    {
        this.connectionString = connectionString;
    }

    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 12, 12, 9, 0, 0, TimeSpan.Zero));

    public CapturedLogs Logs { get; } = new();

    public async Task MigrateAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        await IdentityModule.MigrateAsync(scope.ServiceProvider);
        await scope.ServiceProvider.GetRequiredService<CustomersDbContext>().Database.MigrateAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Scorecard", connectionString);
        builder.ConfigureLogging(logging => logging.AddProvider(Logs));
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Time);
            services.AddTransient<IStartupFilter, TenantProbeStartupFilter>();
        });
    }

    private sealed class TenantProbeStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            // Sonda ana hattın önünde dallanır (yetki zorunluluğu dışında) ama oturum çerezini gerçek
            // kimlik doğrulamasıyla okur; hata işleme gerçek GlobalExceptionHandler ile yapılır.
            app.Map(TenantProbePath, probe =>
            {
                probe.UseExceptionHandler();
                probe.UseAuthentication();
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

public static class ScorecardApiFactoryExtensions
{
    /// <summary>HTTPS adresli istemci: Secure çerezler yalnız HTTPS'te gönderilir.</summary>
    public static HttpClient CreateHttpsClient(this WebApplicationFactory<Program> factory, bool handleCookies = true)
    {
        ArgumentNullException.ThrowIfNull(factory);
        return factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = handleCookies,
        });
    }
}

/// <summary>Host'un yazdığı her log satırı: biçimlenmiş mesaj, yapılandırılmış değerler ve istisna (AC-16).</summary>
public sealed class CapturedLogs : ILoggerProvider
{
    private readonly ConcurrentQueue<string> lines = new();

    public IReadOnlyCollection<string> Lines => lines;

    public ILogger CreateLogger(string categoryName) => new Logger(categoryName, lines);

    public void Dispose()
    {
    }

    private sealed class Logger(string category, ConcurrentQueue<string> lines) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var values = state is IEnumerable<KeyValuePair<string, object?>> pairs
                ? string.Join(";", pairs.Select(p => $"{p.Key}={p.Value}"))
                : string.Empty;
            lines.Enqueue($"{logLevel}|{category}|{formatter(state, exception)}|{values}|{exception}");
        }
    }
}
