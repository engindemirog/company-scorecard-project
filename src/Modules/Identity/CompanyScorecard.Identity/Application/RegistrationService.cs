using CompanyScorecard.Identity.Credentials;
using CompanyScorecard.Identity.Domain;
using CompanyScorecard.Identity.Infrastructure;
using CompanyScorecard.SharedKernel.Tenancy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace CompanyScorecard.Identity.Application;

public sealed record RegisterCommand(string? OrganizationName, string? FullName, string? Email, string? Password);

public abstract record RegistrationResult
{
    public sealed record Registered(Guid UserId, Guid OrganizationId) : RegistrationResult;

    /// <summary>Alan adı (camelCase) → hata kodu.</summary>
    public sealed record Invalid(IReadOnlyDictionary<string, string> Errors) : RegistrationResult;

    /// <summary>Genel ret: e-postanın kayıtlı olduğunu söylemez (spec 0002, Gereksinim 5).</summary>
    public sealed record Rejected : RegistrationResult;
}

/// <summary>Kurum + Sahip kullanıcı + kimlik bilgisi tek işlemde (spec 0002, Gereksinim 1–5).</summary>
public sealed partial class RegistrationService
{
    private readonly IdentityDbContext identity;
    private readonly CredentialsDbContext credentials;
    private readonly TenantScope tenantScope;
    private readonly PasswordPolicy passwordPolicy;
    private readonly IPasswordHasher<Credential> hasher;
    private readonly TimeProvider time;
    private readonly ILogger<RegistrationService> logger;

    public RegistrationService(
        IdentityDbContext identity,
        CredentialsDbContext credentials,
        TenantScope tenantScope,
        PasswordPolicy passwordPolicy,
        IPasswordHasher<Credential> hasher,
        TimeProvider time,
        ILogger<RegistrationService> logger)
    {
        this.identity = identity;
        this.credentials = credentials;
        this.tenantScope = tenantScope;
        this.passwordPolicy = passwordPolicy;
        this.hasher = hasher;
        this.time = time;
        this.logger = logger;
    }

    public async Task<RegistrationResult> RegisterAsync(RegisterCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var organizationName = (command.OrganizationName ?? string.Empty).Trim();
        var fullName = (command.FullName ?? string.Empty).Trim();
        var email = (command.Email ?? string.Empty).Trim();
        var password = (command.Password ?? string.Empty).Trim();

        var errors = Validate(organizationName, fullName, email, password);
        if (errors.Count > 0)
        {
            return new RegistrationResult.Invalid(errors);
        }

        // Özet her durumda hesaplanır: kayıtlı e-postada yanıt süresi farklılaşmaz (plan 0002, R-6).
        var passwordHash = hasher.HashPassword(null!, password);
        var emailNormalized = EmailAddress.Normalize(email);
        if (await credentials.Credentials.AnyAsync(c => c.EmailNormalized == emailNormalized, cancellationToken))
        {
            LogRejected(logger);
            return new RegistrationResult.Rejected();
        }

        var now = time.GetUtcNow();
        var organization = Organization.Register(Guid.CreateVersion7(), organizationName, now);
        var user = new User(Guid.CreateVersion7(), organization.Id, fullName, Role.Owner, now);
        tenantScope.Enter(organization.Id);

        // İki depo tek bağlantı ve tek işlemde: ya üçü birden yazılır ya hiçbiri.
        await using var transaction = await credentials.Database.BeginTransactionAsync(cancellationToken);
        identity.Database.SetDbConnection(credentials.Database.GetDbConnection());
        await identity.Database.UseTransactionAsync(transaction.GetDbTransaction(), cancellationToken);
        try
        {
            identity.Organizations.Add(organization);
            identity.Users.Add(user);
            await identity.SaveChangesAsync(cancellationToken);
            credentials.Credentials.Add(new Credential(user.Id, organization.Id, email, emailNormalized, passwordHash));
            await credentials.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Aynı e-postayla eş zamanlı kayıt: biri kazanır, diğeri genel reddi görür (spec 0002, AC-5).
            await transaction.RollbackAsync(cancellationToken);
            LogRejected(logger);
            return new RegistrationResult.Rejected();
        }

        LogRegistered(logger, organization.Id, EmailAddress.Mask(email));
        return new RegistrationResult.Registered(user.Id, organization.Id);
    }

    private Dictionary<string, string> Validate(string organizationName, string fullName, string email, string password)
    {
        var errors = new Dictionary<string, string>(StringComparer.Ordinal);
        AddLengthError(errors, "organizationName", organizationName, Organization.NameMaxLength);
        AddLengthError(errors, "fullName", fullName, User.FullNameMaxLength);
        if (email.Length == 0)
        {
            errors["email"] = FieldErrors.Required;
        }
        else if (email.Length > EmailAddress.MaxLength)
        {
            errors["email"] = FieldErrors.TooLong;
        }
        else if (!EmailAddress.IsValidFormat(email))
        {
            errors["email"] = FieldErrors.InvalidFormat;
        }

        if (passwordPolicy.Check(password) is { } passwordError)
        {
            errors["password"] = passwordError;
        }

        return errors;
    }

    private static void AddLengthError(Dictionary<string, string> errors, string field, string value, int max)
    {
        if (value.Length == 0)
        {
            errors[field] = FieldErrors.Required;
        }
        else if (value.Length > max)
        {
            errors[field] = FieldErrors.TooLong;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "organization registered {OrganizationId} by {EmailMasked}")]
    private static partial void LogRegistered(ILogger logger, Guid organizationId, string emailMasked);

    [LoggerMessage(Level = LogLevel.Information, Message = "registration rejected")]
    private static partial void LogRejected(ILogger logger);
}
