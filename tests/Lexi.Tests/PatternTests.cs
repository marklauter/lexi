using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace Lexi.Tests;

[ExcludeFromCodeCoverage]
public sealed class PatternTests
{
    [Fact]
    public void New_StringOverload_MatchesAtOffset()
    {
        var pattern = Pattern.New("abc", 7);

        var symbol = pattern.Match("xxabc", 2);

        Assert.True(symbol.IsMatch);
        Assert.Equal(2, symbol.Offset);
        Assert.Equal(3, symbol.Length);
        Assert.Equal(7u, symbol.TokenId);
    }

    [Fact]
    public void New_StringWithRegexOptions_HonoursOptions()
    {
        var pattern = Pattern.New("abc", 1, RegexOptions.IgnoreCase);

        var symbol = pattern.Match("ABC", 0);

        Assert.True(symbol.IsMatch);
        Assert.Equal(3, symbol.Length);
    }

    [Fact]
    public void New_RegexOverload_MatchesAtOffset()
    {
        var pattern = Pattern.New(CommonPatterns.Identifier(), 3);

        var symbol = pattern.Match("abc", 0);

        Assert.True(symbol.IsMatch);
        Assert.Equal(3u, symbol.TokenId);
    }

    [Fact]
    public void Match_WhenNoMatch_SetsNoMatchFlagAndZeroLengthAtOffset()
    {
        var pattern = Pattern.New("abc", 5);

        var symbol = pattern.Match("xyz", 1);

        Assert.False(symbol.IsMatch);
        Assert.Equal(1, symbol.Offset);
        Assert.Equal(0, symbol.Length);
        Assert.Equal(5u | Pattern.NoMatch, symbol.TokenId);
    }

    [Fact]
    public void New_NullRegex_Throws()
    {
        Regex? regex = null;

        _ = Assert.Throws<ArgumentNullException>(() => Pattern.New(regex!, 1));
    }

    [Fact]
    public void New_NullPatternString_Throws()
    {
        string? pattern = null;

        _ = Assert.Throws<ArgumentNullException>(() => Pattern.New(pattern!, 1));
    }

    [Theory]
    [InlineData(Pattern.NoMatch)]
    [InlineData(Pattern.EndOfSource)]
    [InlineData(Pattern.NoMatch + 1)]
    public void New_ReservedTokenId_Throws(uint reservedTokenId)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => Pattern.New("a", reservedTokenId));
        Assert.Equal("tokenId", exception.ParamName);
        Assert.Equal(reservedTokenId, exception.ActualValue);
    }

    [Fact]
    public void New_WithTimeout_RightToLeftOption_Throws() =>
        Assert.Throws<ArgumentException>(
            () => Pattern.New("a", 1, RegexOptions.RightToLeft, TimeSpan.FromSeconds(1)));

    [Fact]
    public void New_WithTimeout_CatastrophicPattern_ThrowsRegexMatchTimeout()
    {
        var lexer = new Lexer([Pattern.New("(a|aa)+c", 1, RegexOptions.None, TimeSpan.FromMilliseconds(10))], []);

        _ = Assert.Throws<RegexMatchTimeoutException>(() => lexer.NextMatch(new string('a', 40) + "!"));
    }

    [Fact]
    public void New_TokenIdJustBelowReserved_Succeeds()
    {
        var pattern = Pattern.New("a", Pattern.NoMatch - 1);

        var symbol = pattern.Match("a", 0);

        Assert.Equal(Pattern.NoMatch - 1, symbol.TokenId);
    }

    [Fact]
    public void Literal_MatchesAtOffset()
    {
        var symbol = Pattern.Literal("+=", 4).Match("a += 1", 2);

        Assert.True(symbol.IsMatch);
        Assert.Equal(2, symbol.Offset);
        Assert.Equal(2, symbol.Length);
        Assert.Equal(4u, symbol.TokenId);
    }

    [Theory]
    [InlineData("a +", 2)]
    [InlineData("a", 1)]
    [InlineData("+-", 0)]
    public void Literal_WhenNoMatch_SetsNoMatchFlagAndZeroLengthAtOffset(string source, int offset)
    {
        var symbol = Pattern.Literal("+=", 4).Match(source, offset);

        Assert.False(symbol.IsMatch);
        Assert.Equal(offset, symbol.Offset);
        Assert.Equal(0, symbol.Length);
        Assert.Equal(4u | Pattern.NoMatch, symbol.TokenId);
    }

    [Fact]
    public void Literal_IsNotARegex() =>
        Assert.False(Pattern.Literal(@"\d", 1).Match("5", 0).IsMatch);

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void Literal_IgnoreCase(bool ignoreCase, bool expected) =>
        Assert.Equal(expected, Pattern.Literal("select", 1, ignoreCase).Match("SELECT", 0).IsMatch);

    [Fact]
    public void Literal_NullText_Throws() =>
        Assert.Throws<ArgumentNullException>(() => Pattern.Literal(null!, 1));

    [Fact]
    public void Literal_EmptyText_Throws() =>
        Assert.Throws<ArgumentException>(() => Pattern.Literal(string.Empty, 1));

    [Fact]
    public void Literal_ReservedTokenId_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Pattern.Literal("a", Pattern.NoMatch));
}
