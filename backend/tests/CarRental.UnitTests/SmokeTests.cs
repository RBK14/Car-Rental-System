namespace CarRental.UnitTests;

public class SmokeTests
{
    [Fact]
    public void ApiAssembly_IsLoadable()
    {
        var assembly = typeof(Program).Assembly;

        Assert.Equal("CarRental.Api", assembly.GetName().Name);
    }
}
