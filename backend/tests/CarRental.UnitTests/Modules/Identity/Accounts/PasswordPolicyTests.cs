using CarRental.Api.Modules.Identity.Accounts;
using CarRental.UnitTests.Modules.Identity.Auth;

using Microsoft.AspNetCore.Identity;

namespace CarRental.UnitTests.Modules.Identity.Accounts;

public class PasswordPolicyTests
{
    private static readonly PasswordOptions ApplicationPolicy = ApplicationIdentityOptions.Create().Value.Password;

    [Theory]
    [InlineData("Abcdef1!")]
    [InlineData("Correct-Horse-9")]
    [InlineData("Abcd 1ef")]
    [InlineData("Abcdef1é")]
    public void IsSatisfiedBy_ApplicationPolicy_AcceptsPasswordMeetingAllRules(string password)
    {
        Assert.True(PasswordPolicy.IsSatisfiedBy(password, ApplicationPolicy));
    }

    // Same cases as AuthorizationTests.PasswordPolicy_RejectsPasswordsBreakingARule, which Identity rejects.
    [Theory]
    [InlineData("Abcde1!")]
    [InlineData("abcdef1!")]
    [InlineData("ABCDEF1!")]
    [InlineData("Abcdefg!")]
    [InlineData("Abcdefg1")]
    [InlineData("")]
    public void IsSatisfiedBy_ApplicationPolicy_RejectsPasswordBreakingARule(string password)
    {
        Assert.False(PasswordPolicy.IsSatisfiedBy(password, ApplicationPolicy));
    }

    [Fact]
    public void IsSatisfiedBy_DisabledRule_IsNotChecked()
    {
        var options = new PasswordOptions
        {
            RequiredLength = 4,
            RequireUppercase = false,
            RequireLowercase = true,
            RequireDigit = false,
            RequireNonAlphanumeric = false,
        };

        Assert.True(PasswordPolicy.IsSatisfiedBy("abcd", options));
        Assert.False(PasswordPolicy.IsSatisfiedBy("ABCD", options));
        Assert.False(PasswordPolicy.IsSatisfiedBy("abc", options));
    }

    [Fact]
    public void IsSatisfiedBy_RequiredUniqueChars_CountsDistinctCharacters()
    {
        var options = new PasswordOptions
        {
            RequiredLength = 1,
            RequireUppercase = false,
            RequireLowercase = false,
            RequireDigit = false,
            RequireNonAlphanumeric = false,
            RequiredUniqueChars = 3,
        };

        Assert.True(PasswordPolicy.IsSatisfiedBy("aabbc", options));
        Assert.False(PasswordPolicy.IsSatisfiedBy("aabbaa", options));
    }

    [Fact]
    public void IsSatisfiedBy_NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => PasswordPolicy.IsSatisfiedBy(null!, ApplicationPolicy));
        Assert.Throws<ArgumentNullException>(() => PasswordPolicy.IsSatisfiedBy("Abcdef1!", null!));
    }
}
