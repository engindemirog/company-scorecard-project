using CompanyScorecard.Identity.Application;

namespace CompanyScorecard.Identity.Tests;

/// <summary>spec 0002, AC-9: girişten sonra yalnız uygulamanın kendi sayfasına dönülür (açık yönlendirme yok).</summary>
public sealed class ReturnUrlTests
{
    [Theory]
    [InlineData("/", "/")]
    [InlineData("/karne?ceyrek=4", "/karne?ceyrek=4")]
    [InlineData("/hedefler#q4", "/hedefler#q4")]
    public void InternalReturnUrl_IsKept(string returnUrl, string expected)
    {
        Assert.Equal(expected, LoginService.SafeReturnUrl(returnUrl));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("https://kotu.example/giris")]
    [InlineData("//kotu.example")]
    [InlineData("/\\kotu.example")]
    [InlineData("\\\\kotu.example")]
    [InlineData("javascript:alert(1)")]
    [InlineData("/karne\r\nSet-Cookie: x=1")]
    [InlineData("karne")]
    [InlineData("/giris")]
    [InlineData("/kayit?returnUrl=/")]
    public void ExternalReturnUrl_FallsBackToKarne(string? returnUrl)
    {
        Assert.Equal("/", LoginService.SafeReturnUrl(returnUrl));
    }
}
