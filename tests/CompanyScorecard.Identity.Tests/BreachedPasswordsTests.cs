using CompanyScorecard.Identity.Application;

namespace CompanyScorecard.Identity.Tests;

/// <summary>spec 0002, AC-4.</summary>
public sealed class BreachedPasswordsTests : TurkishCulture
{
    private readonly PasswordPolicy policy = new(BreachedPasswords.LoadEmbedded());

    [Theory]
    [InlineData("password1234")]
    [InlineData("123456789012")]
    [InlineData("qwertyuiopasdfghjklzxcvbnm")]
    [InlineData("PASSWORD1234")]
    public void KnownBreachedPassword_IsRejected(string password)
    {
        Assert.Equal(FieldErrors.Breached, policy.Check(password));
    }

    [Fact]
    public void EmbeddedList_IsLoaded_WithoutLicenseLines()
    {
        var list = BreachedPasswords.LoadEmbedded();

        Assert.True(list.Count > 1000, $"liste beklenenden kısa: {list.Count}");
        Assert.False(list.Contains("#! Lisans:"));
    }
}
