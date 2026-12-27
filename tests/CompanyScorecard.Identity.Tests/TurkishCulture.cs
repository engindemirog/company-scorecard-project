using System.Globalization;

namespace CompanyScorecard.Identity.Tests;

/// <summary>Testleri tr-TR kültüründe çalıştırır: Türkçe "i/İ" tuzağı burada yakalanır (B-9).</summary>
public abstract class TurkishCulture : IDisposable
{
    private readonly CultureInfo culture = CultureInfo.CurrentCulture;
    private readonly CultureInfo uiCulture = CultureInfo.CurrentUICulture;

    protected TurkishCulture()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("tr-TR");
    }

    public void Dispose()
    {
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = uiCulture;
        GC.SuppressFinalize(this);
    }
}
