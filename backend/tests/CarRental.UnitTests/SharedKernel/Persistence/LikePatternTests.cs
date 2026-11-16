using CarRental.Api.SharedKernel.Persistence;

namespace CarRental.UnitTests.SharedKernel.Persistence;

public class LikePatternTests
{
    [Theory]
    [InlineData("jan", "%jan%")]
    [InlineData("Kowalski Jan", "%Kowalski Jan%")]
    [InlineData("", "%%")]
    public void Contains_WrapsTermInPercentSigns(string term, string expected)
    {
        Assert.Equal(expected, LikePattern.Contains(term));
    }

    [Theory]
    [InlineData("  jan  ", "%jan%")]
    [InlineData("\tjan\n", "%jan%")]
    [InlineData("   ", "%%")]
    public void Contains_TrimsWhitespace(string term, string expected)
    {
        Assert.Equal(expected, LikePattern.Contains(term));
    }

    [Theory]
    [InlineData("50%", """%50\%%""")]
    [InlineData("a_b", """%a\_b%""")]
    [InlineData(@"a\b", """%a\\b%""")]
    [InlineData(@"\%_", """%\\\%\_%""")]
    public void Contains_EscapesLikeWildcardsAndBackslash(string term, string expected)
    {
        Assert.Equal(expected, LikePattern.Contains(term));
    }

    [Fact]
    public void Contains_EscapesAfterTrimming_TrailingBackslashIsLiteral()
    {
        Assert.Equal("""%a\\%""", LikePattern.Contains("  a\\  "));
    }

    [Fact]
    public void Contains_NullTerm_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => LikePattern.Contains(null!));
    }
}
