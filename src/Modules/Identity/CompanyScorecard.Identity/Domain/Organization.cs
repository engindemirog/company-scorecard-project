namespace CompanyScorecard.Identity.Domain;

/// <summary>Kiracı. Kendisi bir organizasyona ait değildir; organizasyona ait varlıkların çapasıdır.</summary>
public sealed class Organization
{
    public const int NameMaxLength = 100;
    public const string DefaultCurrency = "TRY";
    public const int DefaultFiscalYearStartMonth = 1;
    public const string DefaultTimeZone = "Europe/Istanbul";

    public Organization(Guid id, string name)
    {
        Id = id;
        Name = name;
        Currency = DefaultCurrency;
        FiscalYearStartMonth = DefaultFiscalYearStartMonth;
        TimeZone = DefaultTimeZone;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; }

    /// <summary>ISO 4217 kodu; v1'de her kurum Türk lirasıyla açılır (spec 0002, Gereksinim 2).</summary>
    public string Currency { get; private set; }

    /// <summary>Mali yılın başladığı ay (1 = Ocak).</summary>
    public int FiscalYearStartMonth { get; private set; }

    /// <summary>IANA saat dilimi.</summary>
    public string TimeZone { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Kayıtla açılan yeni kurum: varsayılan ayarlarla.</summary>
    public static Organization Register(Guid id, string name, DateTimeOffset createdAt) =>
        new(id, name) { CreatedAt = createdAt };
}
