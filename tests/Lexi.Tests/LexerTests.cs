using System.Diagnostics.CodeAnalysis;

namespace Lexi.Tests;

[ExcludeFromCodeCoverage]
public sealed class LexerTests
{
    private const uint Word = 1;
    private const uint Number = 2;
    private const uint Space = 3;

    [Theory]
    [MemberData(nameof(LexerKinds.All), MemberType = typeof(LexerKinds))]
    public void Constructor_NullPatterns_Throws(LexerKind kind) =>
        Assert.Throws<ArgumentNullException>(() => kind.Create(null!));

    [Theory]
    [MemberData(nameof(LexerKinds.All), MemberType = typeof(LexerKinds))]
    public void NextMatch_StringOverload_MatchesFromOffsetZero(LexerKind kind)
    {
        var lexer = kind.Create([Pattern.New(@"[a-z]+", Word)]);

        var match = lexer.NextMatch("abc");

        Assert.Equal(Word, match.Symbol.TokenId);
        Assert.Equal(0, match.Symbol.Offset);
        Assert.Equal("abc", match.Source.ReadSymbol(in match.Symbol));
    }

    [Theory]
    [MemberData(nameof(LexerKinds.All), MemberType = typeof(LexerKinds))]
    public void NextMatch_StringOverload_NullSource_Throws(LexerKind kind)
    {
        var lexer = kind.Create([Pattern.New(@"[a-z]+", Word)]);

        _ = Assert.Throws<ArgumentNullException>(() => lexer.NextMatch(null!));
    }

    [Theory]
    [MemberData(nameof(LexerKinds.All), MemberType = typeof(LexerKinds))]
    public void NextMatch_AtEndOfSource_ReturnsEndOfSourceSymbol(LexerKind kind)
    {
        var lexer = kind.Create([Pattern.New(@"[a-z]+", Word)]);

        var match = lexer.NextMatch(new Source("abc", 3));

        Assert.True(match.Symbol.IsEndOfSource);
        Assert.Equal(Pattern.EndOfSource, match.Symbol.TokenId);
    }

    [Theory]
    [MemberData(nameof(LexerKinds.All), MemberType = typeof(LexerKinds))]
    public void NextMatch_LexingReachesEndOfSource(LexerKind kind)
    {
        var lexer = kind.Create([Pattern.New(@"[a-z]+", Word)]);

        var first = lexer.NextMatch("abc");
        var second = lexer.NextMatch(first);

        Assert.Equal(Word, first.Symbol.TokenId);
        Assert.True(second.Symbol.IsEndOfSource);
    }

    [Theory]
    [MemberData(nameof(LexerKinds.All), MemberType = typeof(LexerKinds))]
    public void NextMatch_NoPatternMatches_ReturnsNoMatchAndDoesNotAdvance(LexerKind kind)
    {
        var lexer = kind.Create([Pattern.New(@"[a-z]+", Word)]);

        var match = lexer.NextMatch("123");

        Assert.False(match.Symbol.IsMatch);
        Assert.False(match.Symbol.IsEndOfSource);
        Assert.Equal(0, match.Source.Offset);
    }

    [Theory]
    [MemberData(nameof(LexerKinds.All), MemberType = typeof(LexerKinds))]
    public void NextMatch_LongerMatchWins_RegardlessOfPatternOrder(LexerKind kind)
    {
        var shortFirst = kind.Create([Pattern.New(@"a", Word), Pattern.New(@"ab", Number)]);
        var longFirst = kind.Create([Pattern.New(@"ab", Number), Pattern.New(@"a", Word)]);

        Assert.Equal(Number, shortFirst.NextMatch("ab").Symbol.TokenId);
        Assert.Equal(Number, longFirst.NextMatch("ab").Symbol.TokenId);
    }

    [Theory]
    [MemberData(nameof(LexerKinds.All), MemberType = typeof(LexerKinds))]
    public void NextMatch_EqualLengthTie_LowestIndexWins(LexerKind kind)
    {
        var lexer = kind.Create([Pattern.New(@"ab", Word), Pattern.New(@"a.", Number)]);

        Assert.Equal(Word, lexer.NextMatch("ab").Symbol.TokenId);
    }

    [Theory]
    [MemberData(nameof(LexerKinds.All), MemberType = typeof(LexerKinds))]
    public void NextMatch_WhitespaceIsAToken(LexerKind kind)
    {
        var lexer = kind.Create([Pattern.New(@"[a-z]+", Word), Pattern.New(@" +", Space)]);

        var space = lexer.NextMatch("   abc");
        var word = lexer.NextMatch(space);

        Assert.Equal(Space, space.Symbol.TokenId);
        Assert.Equal(3, space.Symbol.Length);
        Assert.Equal(Word, word.Symbol.TokenId);
        Assert.Equal(3, word.Symbol.Offset);
        Assert.Equal("abc", word.Source.ReadSymbol(in word.Symbol));
    }

    [Theory]
    [MemberData(nameof(LexerKinds.All), MemberType = typeof(LexerKinds))]
    public void NextMatch_EmptySource_ReturnsEndOfSource(LexerKind kind)
    {
        var lexer = kind.Create([Pattern.New(@"[a-z]+", Word)]);

        var match = lexer.NextMatch("");

        Assert.True(match.Symbol.IsEndOfSource);
    }

    [Theory]
    [MemberData(nameof(LexerKinds.All), MemberType = typeof(LexerKinds))]
    public void NextMatch_MidStreamUnrecognizedInput_ReturnsNoMatchAtThatOffset(LexerKind kind)
    {
        var lexer = kind.Create([Pattern.New(@"[a-z]+", Word), Pattern.New(@"\s+", Space)]);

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

    [Theory]
    [MemberData(nameof(LexerKinds.All), MemberType = typeof(LexerKinds))]
    public void NextMatch_ZeroWidthCapablePattern_ProducesNoTokenAndDoesNotAdvance(LexerKind kind)
    {
        // \d* matches the empty string at a non-digit position. A zero-length match is not a token,
        // so the lexer must report NoMatch and hold the offset — never emit a zero-width symbol.
        var lexer = kind.Create([Pattern.New(@"\d*", Number)]);

        var match = lexer.NextMatch("abc");

        Assert.False(match.Symbol.IsMatch);
        Assert.Equal(0, match.Source.Offset);
    }

    [Theory]
    [MemberData(nameof(LexerKinds.All), MemberType = typeof(LexerKinds))]
    public void NextMatch_ZeroWidthCapablePattern_DoesNotShadowALongerRealMatch(LexerKind kind)
    {
        var lexer = kind.Create([Pattern.New(@"\d*", Number), Pattern.New(@"[a-z]+", Word)]);

        Assert.Equal(Word, lexer.NextMatch("abc").Symbol.TokenId);
    }

    [Theory]
    [MemberData(nameof(LexerKinds.All), MemberType = typeof(LexerKinds))]
    public void NextMatch_TrailingWhitespace_IsATokenBeforeEndOfSource(LexerKind kind)
    {
        var lexer = kind.Create([Pattern.New(@"[a-z]+", Word), Pattern.New(@" +", Space)]);

        var first = lexer.NextMatch("abc ");
        var space = lexer.NextMatch(first);
        var end = lexer.NextMatch(space);

        Assert.Equal(Word, first.Symbol.TokenId);
        Assert.Equal(Space, space.Symbol.TokenId);
        Assert.True(end.Symbol.IsEndOfSource);
    }

    [Theory]
    [MemberData(nameof(LexerKinds.All), MemberType = typeof(LexerKinds))]
    public void NextMatch_MatchResultOverload_ContinuesFromPreviousSource(LexerKind kind)
    {
        var lexer = kind.Create([Pattern.New(@"[a-z]+", Word), Pattern.New(@"\d+", Number)]);

        var first = lexer.NextMatch("abc123");
        var second = lexer.NextMatch(first);

        Assert.Equal(Word, first.Symbol.TokenId);
        Assert.Equal(Number, second.Symbol.TokenId);
        Assert.Equal("123", second.Source.ReadSymbol(in second.Symbol));
    }
}
