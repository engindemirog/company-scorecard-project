using CompanyScorecard.Identity.Application;

namespace CompanyScorecard.Identity.Tests;

/// <summary>spec 0002, AC-3 (e-posta biçimi ve uzunluk), AC-5 (harf büyüklüğü), AC-16 (maske).</summary>
public sealed class EmailAddressTests : TurkishCulture
{
    [Theory]
    [InlineData("ayse@atlas.com.tr", true)]
    [InlineData("a@b.co", true)]
    [InlineData("ayse@atlas", false)]
    [InlineData("ayse.atlas.com", false)]
    [InlineData("ay se@atlas.com", false)]
    [InlineData("ayse@@atlas.com", false)]
    public void Format_And_Length_Boundaries(string email, bool valid)
    {
        Assert.Equal(valid, EmailAddress.IsValidFormat(email));
    }

    [Fact]
    public void Length_254_IsAccepted_255_IsRejected()
    {
        var at254 = new string('a', 254 - "@b.co".Length) + "@b.co";
        var at255 = "a" + at254;

        Assert.True(EmailAddress.IsValidFormat(at254));
        Assert.False(EmailAddress.IsValidFormat(at255));
    }

    [Fact]
    public void Normalize_IsCultureInvariant_UnderTurkishCulture()
    {
        // tr-TR'de "i".ToUpper() == "İ": kültüre bağlı normalizasyon aynı e-postayı iki hesaba böler.
        Assert.Equal(EmailAddress.Normalize("INFO@ATLAS.COM"), EmailAddress.Normalize("info@atlas.com"));
        Assert.Equal("INFO@ATLAS.COM", EmailAddress.Normalize("  info@atlas.com "));
        Assert.Equal(EmailAddress.ThrottleKey("Info@Atlas.com"), EmailAddress.ThrottleKey("info@atlas.com"));
    }

    [Theory]
    [InlineData("ayse.yilmaz@atlasmuhendislik.com.tr", "a***@atlasmuhendislik.com.tr")]
    [InlineData("Info@Atlas.COM", "I***@atlas.com")]
    [InlineData("biçimsiz", "***")]
    public void Mask_Format(string email, string expected)
    {
        Assert.Equal(expected, EmailAddress.Mask(email));
    }
}
