namespace CompanyScorecard.Identity.Application;

/// <summary>Parola kuralı: 12–128 karakter ve sızdırılmış listede olmamak; karakter sınıfı kuralı yok (spec 0002, Gereksinim 4).</summary>
public sealed class PasswordPolicy
{
    public const int MinLength = 12;
    public const int MaxLength = 128;

    private readonly BreachedPasswords breached;

    public PasswordPolicy(BreachedPasswords breached)
    {
        this.breached = breached;
    }

    /// <summary>Kırpılmış parolayı denetler; geçerliyse <c>null</c>, değilse hata kodu (<see cref="FieldErrors"/>).</summary>
    public string? Check(string trimmed)
    {
        if (trimmed.Length == 0)
        {
            return FieldErrors.Required;
        }

        if (trimmed.Length < MinLength)
        {
            return FieldErrors.TooShort;
        }

        if (trimmed.Length > MaxLength)
        {
            return FieldErrors.TooLong;
        }

        return breached.Contains(trimmed) ? FieldErrors.Breached : null;
    }
}

/// <summary>API'nin alan hatası kodları; önyüz bunları Türkçe metne çevirir.</summary>
public static class FieldErrors
{
    public const string Required = "required";
    public const string TooLong = "too_long";
    public const string TooShort = "too_short";
    public const string InvalidFormat = "invalid_format";
    public const string Breached = "breached";
}
