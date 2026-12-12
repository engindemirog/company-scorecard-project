using CompanyScorecard.Identity.Application;

namespace CompanyScorecard.Identity.Tests;

/// <summary>spec 0002, AC-3 (parola sınırları).</summary>
public sealed class PasswordPolicyTests : TurkishCulture
{
    private readonly PasswordPolicy policy = new(BreachedPasswords.LoadEmbedded());

    [Theory]
    [InlineData(0, FieldErrors.Required)]
    [InlineData(11, FieldErrors.TooShort)]
    [InlineData(12, null)]
    [InlineData(128, null)]
    [InlineData(129, FieldErrors.TooLong)]
    public void Length_Boundaries(int length, string? expected)
    {
        var password = new string('ğ', length / 2) + new string('z', length - (length / 2));

        Assert.Equal(expected, policy.Check(password));
    }

    [Fact]
    public void CharacterClasses_AreNotRequired()
    {
        Assert.Null(policy.Check("yalnizkucukharfler"));
    }
}
