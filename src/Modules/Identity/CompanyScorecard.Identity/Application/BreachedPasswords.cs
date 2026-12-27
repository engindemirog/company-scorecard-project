using System.IO.Compression;

namespace CompanyScorecard.Identity.Application;

/// <summary>
/// Çevrimdışı sızdırılmış parola listesi (plan 0002, R-3): gömülü kaynak, dışarıya istek yok.
/// Karşılaştırma büyük/küçük harf duyarsızdır; "#!" ile başlayan satırlar kaynak ve lisans notudur.
/// </summary>
public sealed class BreachedPasswords
{
    private const string ResourceName = "CompanyScorecard.Identity.Resources.breached-passwords.txt.gz";

    private readonly HashSet<string> passwords;

    private BreachedPasswords(HashSet<string> passwords)
    {
        this.passwords = passwords;
    }

    public int Count => passwords.Count;

    public static BreachedPasswords LoadEmbedded()
    {
        using var stream = typeof(BreachedPasswords).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"embedded resource missing: {ResourceName}");
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (reader.ReadLine() is { } line)
        {
            if (line.Length > 0 && !line.StartsWith("#!", StringComparison.Ordinal))
            {
                set.Add(line);
            }
        }

        return new BreachedPasswords(set);
    }

    public bool Contains(string password) => passwords.Contains(password);
}
