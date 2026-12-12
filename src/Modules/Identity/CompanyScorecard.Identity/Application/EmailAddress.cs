using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace CompanyScorecard.Identity.Application;

/// <summary>E-posta biçimi, normalizasyonu, log maskesi ve kısıtlama anahtarı (spec 0002, Gereksinim 4, 5, 13).</summary>
public static partial class EmailAddress
{
    public const int MaxLength = 254;

    /// <summary>Kırpılmış değer için: <c>ad@alanadi.uzanti</c>, boşluksuz, tek @.</summary>
    public static bool IsValidFormat(string trimmed) =>
        trimmed.Length <= MaxLength && Format().IsMatch(trimmed);

    /// <summary>Tekillik anahtarı. Kültürden bağımsız: tr-TR'de "i" → "İ" olmaz (docs/conventions.md, Known traps).</summary>
    public static string Normalize(string email) => email.Trim().ToUpperInvariant();

    /// <summary>Log maskesi: ilk harf, <c>***</c>, alan adı — <c>a***@alanadi.com</c>.</summary>
    public static string Mask(string email)
    {
        var trimmed = email.Trim();
        var at = trimmed.LastIndexOf('@');
        if (at <= 0)
        {
            return "***";
        }

        return string.Concat(trimmed.AsSpan(0, 1), "***", trimmed.AsSpan(at).ToString().ToLowerInvariant());
    }

    /// <summary>Kısıtlama sayacının anahtarı: normalize e-postanın SHA-256 özeti (e-posta saklanmaz; plan 0002, R-5).</summary>
    public static string ThrottleKey(string email) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Normalize(email)))).ToLower(CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.CultureInvariant)]
    private static partial Regex Format();
}
