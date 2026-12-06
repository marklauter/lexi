using System.Diagnostics.CodeAnalysis;

namespace Lexi.Tests;

[ExcludeFromCodeCoverage]
public sealed class LexerTests
{
    private const uint Word = 1;
    private const uint Number = 2;
    private const uint Space = 3;

    [Fact]
    public void Constructor_NullPatterns_Throws() =>
        Assert.Throws<ArgumentNullException>(() => new Lexer(null!));

    [Fact]
    public void NextMatch_StringOverload_MatchesFromOffsetZero()
    {
        var lexer = new Lexer([Pattern.New(@"[a-z]+", Word)]);

        var match = lexer.NextMatch("abc");

        Assert.Equal(Word, match.Symbol.TokenId);
        Assert.Equal(0, match.Symbol.Offset);
        Assert.Equal("abc", match.Source.ReadSymbol(in match.Symbol));
    }

    [Fact]
    public void NextMatch_StringOverload_NullSource_Throws()
    {
        var lexer = new Lexer([Pattern.New(@"[a-z]+", Word)]);

        _ = Assert.Throws<ArgumentNullException>(() => lexer.NextMatch(null!));
    }

    [Fact]
    public void NextMatch_AtEndOfSource_ReturnsEndOfSourceSymbol()
    {
        var lexer = new Lexer([Pattern.New(@"[a-z]+", Word)]);

        var match = lexer.NextMatch(new Source("abc", 3));

        Assert.True(match.Symbol.IsEndOfSource);
        Assert.Equal(Pattern.EndOfSource, match.Symbol.TokenId);
    }

    [Fact]
    public void NextMatch_LexingReachesEndOfSource()
    {
        var lexer = new Lexer([Pattern.New(@"[a-z]+", Word)]);

        var first = lexer.NextMatch("abc");
        var second = lexer.NextMatch(first);

        Assert.Equal(Word, first.Symbol.TokenId);
        Assert.True(second.Symbol.IsEndOfSource);
    }

    [Fact]
    public void NextMatch_NoPatternMatches_ReturnsNoMatchAndDoesNotAdvance()
    {
        var lexer = new Lexer([Pattern.New(@"[a-z]+", Word)]);

        var match = lexer.NextMatch("123");

        Assert.False(match.Symbol.IsMatch);
        Assert.False(match.Symbol.IsEndOfSource);
        Assert.Equal(0, match.Source.Offset);
    }

    [Fact]
    public void NextMatch_LongerMatchWins_RegardlessOfPatternOrder()
    {
        var shortFirst = new Lexer([Pattern.New(@"a", Word), Pattern.New(@"ab", Number)]);
        var longFirst = new Lexer([Pattern.New(@"ab", Number), Pattern.New(@"a", Word)]);

        Assert.Equal(Number, shortFirst.NextMatch("ab").Symbol.TokenId);
        Assert.Equal(Number, longFirst.NextMatch("ab").Symbol.TokenId);
    }

    [Fact]
    public void NextMatch_EqualLengthTie_LowestIndexWins()
    {
        var lexer = new Lexer([Pattern.New(@"ab", Word), Pattern.New(@"a.", Number)]);

        Assert.Equal(Word, lexer.NextMatch("ab").Symbol.TokenId);
    }

    [Fact]
    public void NextMatch_WhitespaceIsAToken()
    {
        var lexer = new Lexer([Pattern.New(@"[a-z]+", Word), Pattern.New(@" +", Space)]);

        var space = lexer.NextMatch("   abc");
        var word = lexer.NextMatch(space);

        Assert.Equal(Space, space.Symbol.TokenId);
        Assert.Equal(3, space.Symbol.Length);
        Assert.Equal(Word, word.Symbol.TokenId);
        Assert.Equal(3, word.Symbol.Offset);
        Assert.Equal("abc", word.Source.ReadSymbol(in word.Symbol));
    }

    [Fact]
    public void NextMatch_EmptySource_ReturnsEndOfSource()
    {
        var lexer = new Lexer([Pattern.New(@"[a-z]+", Word)]);

        var match = lexer.NextMatch("");

        Assert.True(match.Symbol.IsEndOfSource);
    }

    [Fact]
    public void NextMatch_MidStreamUnrecognizedInput_ReturnsNoMatchAtThatOffset()
    {
        var lexer = new Lexer([Pattern.New(@"[a-z]+", Word), Pattern.New(@"\s+", Space)]);

        var first = lexer.NextMatch("abc @@@");
        var space = lexer.NextMatch(first);
        var second = lexer.NextMatch(space);

        Assert.Equal(Word, first.Symbol.TokenId);
        Assert.Equal(Space, space.Symbol.TokenId);
        Assert.False(second.Symbol.IsMatch);
        Assert.False(second.Symbol.IsEndOfSource);
        Assert.Equal(4, second.Source.Offset); // positioned on '@', after the space
        Assert.Equal(1, second.Symbol.Length); // spans the single offending character
        Assert.Equal("@", second.Source.Span.Slice(second.Symbol.Offset, second.Symbol.Length).ToString());
    }

    [Fact]
    public void NextMatch_ZeroWidthCapablePattern_ProducesNoTokenAndDoesNotAdvance()
    {
        // \d* matches the empty string at a non-digit position. A zero-length match is not a token,
        // so the lexer must report NoMatch and hold the offset — never emit a zero-width symbol.
        var lexer = new Lexer([Pattern.New(@"\d*", Number)]);

        var match = lexer.NextMatch("abc");

        Assert.False(match.Symbol.IsMatch);
        Assert.Equal(0, match.Source.Offset);
    }

    [Fact]
    public void NextMatch_ZeroWidthCapablePattern_DoesNotShadowALongerRealMatch()
    {
        var lexer = new Lexer([Pattern.New(@"\d*", Number), Pattern.New(@"[a-z]+", Word)]);

        Assert.Equal(Word, lexer.NextMatch("abc").Symbol.TokenId);
    }

    [Fact]
    public void NextMatch_TrailingWhitespace_IsATokenBeforeEndOfSource()
    {
        var lexer = new Lexer([Pattern.New(@"[a-z]+", Word), Pattern.New(@" +", Space)]);

        var first = lexer.NextMatch("abc ");
        var space = lexer.NextMatch(first);
        var end = lexer.NextMatch(space);

        Assert.Equal(Word, first.Symbol.TokenId);
        Assert.Equal(Space, space.Symbol.TokenId);
        Assert.True(end.Symbol.IsEndOfSource);
    }

    [Fact]
    public void NextMatch_MatchResultOverload_ContinuesFromPreviousSource()
    {
        var lexer = new Lexer([Pattern.New(@"[a-z]+", Word), Pattern.New(@"\d+", Number)]);

        var first = lexer.NextMatch("abc123");
        var second = lexer.NextMatch(first);

        Assert.Equal(Word, first.Symbol.TokenId);
        Assert.Equal(Number, second.Symbol.TokenId);
        Assert.Equal("123", second.Source.ReadSymbol(in second.Symbol));
    }
}
