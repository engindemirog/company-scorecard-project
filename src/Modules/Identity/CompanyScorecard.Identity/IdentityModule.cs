using CompanyScorecard.Identity.Application;
using CompanyScorecard.Identity.Credentials;
using CompanyScorecard.Identity.Infrastructure;
using CompanyScorecard.SharedKernel.Tenancy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CompanyScorecard.Identity;

/// <summary>Identity modülünün kaydı. Kimlik deposu (ADR-0002) modülün dışına yalnız buradan bağlanır (F-5).</summary>
public static class IdentityModule
{
    public const string CredentialsSchema = CredentialsDbContext.Schema;

    /// <param name="configureCredentials">Kimlik deposunun bağlantısı (şema: <see cref="CredentialsSchema"/>).</param>
    public static IServiceCollection AddIdentityModule(this IServiceCollection services, Action<DbContextOptionsBuilder> configureCredentials)
    {
        services.AddDbContext<CredentialsDbContext>(configureCredentials);
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<TenantScope>();
        services.AddSingleton(_ => BreachedPasswords.LoadEmbedded());
        services.AddSingleton<PasswordPolicy>();
        services.AddSingleton<IPasswordHasher<Credential>, PasswordHasher<Credential>>();
        services.AddScoped<RegistrationService>();
        services.AddScoped<LoginService>();
        services.AddScoped<SessionService>();
        return services;
    }

    public static async Task MigrateAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);
        await services.GetRequiredService<IdentityDbContext>().Database.MigrateAsync(cancellationToken);
        await services.GetRequiredService<CredentialsDbContext>().Database.MigrateAsync(cancellationToken);
    }
}
