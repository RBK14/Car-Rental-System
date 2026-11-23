using CarRental.Api.Modules.Fleet.Domain;

namespace CarRental.UnitTests.Modules.Fleet.Domain;

public class RegistrationNumberTests
{
    [Theory]
    [InlineData("WA 101AA", "WA 101AA")]
    [InlineData("wa 101aa", "WA 101AA")]
    [InlineData("  WA 101AA  ", "WA 101AA")]
    [InlineData("WA    101AA", "WA 101AA")]
    [InlineData("WA\t101AA", "WA 101AA")]
    [InlineData("WA101AA", "WA101AA")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    public void Normalize_ReturnsUpperCaseWithSingleSpaces(string registrationNumber, string expected)
    {
        Assert.Equal(expected, RegistrationNumber.Normalize(registrationNumber));
    }
}
