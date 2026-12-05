using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace Lexi.Tests;

[ExcludeFromCodeCoverage]
public sealed class VocabularyBuilderTests
{
    private const uint Word = 1;
    private const uint Number = 2;
    private const uint Space = 3;

    [Fact]
    public void Create_NoArg_BuildsUsableLexer()
    {
        var lexer = VocabularyBuilder
            .Create()
            .Regex(@"[a-z]+", Word)
            .Build();

        var match = lexer.NextMatch("abc");

        Assert.Equal(Word, match.Symbol.TokenId);
        Assert.Equal("abc", match.Source.ReadSymbol(in match.Symbol));
    }

    [Fact]
    public void Match_RegexOverload_AddsMatchPattern()
    {
        var lexer = VocabularyBuilder
            .Create()
            .Regex(CommonPatterns.Identifier(), Word)
            .Build();

        Assert.Equal(Word, lexer.NextMatch("abc").Symbol.TokenId);
    }

    [Fact]
    public void Match_PatternArray_AddsAllPatterns()
    {
        Pattern[] patterns =
        [
            Pattern.New(@"[a-z]+", Word),
            Pattern.New(@"\d+", Number),
        ];

        var lexer = VocabularyBuilder
            .Create()
            .Match(patterns)
            .Build();

        Assert.Equal(Word, lexer.NextMatch("abc").Symbol.TokenId);
        Assert.Equal(Number, lexer.NextMatch("123").Symbol.TokenId);
    }

    [Fact]
    [Obsolete("Covers the obsolete overload that takes a token id.")]
    public void Ignore_StringOverloadWithTokenId_SkipsMatchedPrefix()
    {
        var lexer = VocabularyBuilder
            .Create()
            .Regex(@"[a-z]+", Word)
            .Ignore(@"\s+", Space)
            .Build();

        var match = lexer.NextMatch("   abc");

        Assert.Equal(Word, match.Symbol.TokenId);
        Assert.Equal("abc", match.Source.ReadSymbol(in match.Symbol));
    }

    [Fact]
    [Obsolete("Covers the obsolete overload that takes a token id.")]
    public void Ignore_RegexOverloadWithTokenId_SkipsMatchedPrefix()
    {
        var lexer = VocabularyBuilder
            .Create()
            .Regex(@"[a-z]+", Word)
            .Ignore(CommonPatterns.Whitespace(), Space)
            .Build();

        Assert.Equal(Word, lexer.NextMatch("  abc").Symbol.TokenId);
    }

    [Fact]
    public void Ignore_PatternArray_SkipsAllMatchedPrefixes()
    {
        Pattern[] ignore = [Pattern.New(@"\s+", Space)];

        var lexer = VocabularyBuilder
            .Create()
            .Regex(@"[a-z]+", Word)
            .Ignore(ignore)
            .Build();

        Assert.Equal(Word, lexer.NextMatch(" abc").Symbol.TokenId);
    }

    [Fact]
    public void Create_WithRegexOptions_AppliesToStringPatterns()
    {
        var lexer = VocabularyBuilder
            .Create(RegexOptions.IgnoreCase)
            .Regex(@"[a-z]+", Word)
            .Build();

        var match = lexer.NextMatch("ABC");

        Assert.Equal(Word, match.Symbol.TokenId);
        Assert.Equal("ABC", match.Source.ReadSymbol(in match.Symbol));
    }

    [Fact]
    public void Ignore_StringOverload_SkipsMatchedPrefix()
    {
        var lexer = VocabularyBuilder
            .Create()
            .Regex("[a-z]+", Word)
            .Ignore(" +")
            .Build();

        var match = lexer.NextMatch("   abc");

        Assert.Equal(Word, match.Symbol.TokenId);
        Assert.Equal(3, match.Symbol.Offset);
    }

    [Fact]
    public void Ignore_RegexOverload_SkipsMatchedPrefix()
    {
        var lexer = VocabularyBuilder
            .Create()
            .Regex("[a-z]+", Word)
            .Ignore(CommonPatterns.Whitespace())
            .Build();

        var match = lexer.NextMatch("  abc");

        Assert.Equal(Word, match.Symbol.TokenId);
        Assert.Equal(2, match.Symbol.Offset);
    }

    [Fact]
    public void Create_WithTimeout_CatastrophicPattern_ThrowsRegexMatchTimeout()
    {
        var lexer = VocabularyBuilder
            .Create(RegexOptions.None, TimeSpan.FromMilliseconds(10))
            .Regex("(a|aa)+c", Word)
            .Build();

        _ = Assert.Throws<RegexMatchTimeoutException>(() => lexer.NextMatch(new string('a', 40) + "!"));
    }

    [Fact]
    public void Create_WithTimeout_AppliesToIgnorePatterns()
    {
        var lexer = VocabularyBuilder
            .Create(RegexOptions.None, TimeSpan.FromMilliseconds(10))
            .Regex("!", Word)
            .Ignore("(a|aa)+c")
            .Build();

        _ = Assert.Throws<RegexMatchTimeoutException>(() => lexer.NextMatch(new string('a', 40) + "!"));
    }

    [Theory]
    [InlineData(-5.0)]
    [InlineData(0.0)]
    [InlineData(int.MaxValue + 1.0)]
    public void Create_WithInvalidTimeout_Throws(double milliseconds)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => VocabularyBuilder.Create(RegexOptions.None, TimeSpan.FromMilliseconds(milliseconds)));
        Assert.Equal("matchTimeout", exception.ParamName);
    }

    [Fact]
    public void Create_WithInfiniteTimeout_Succeeds() =>
        Assert.NotNull(VocabularyBuilder.Create(RegexOptions.None, Regex.InfiniteMatchTimeout).Regex("a", Word).Build());

    [Fact]
    public void Create_WithLongestAllowedTimeout_Succeeds() =>
        Assert.NotNull(VocabularyBuilder.Create(RegexOptions.None, TimeSpan.FromMilliseconds(int.MaxValue - 1)).Regex("a", Word).Build());

    [Fact]
    public void Literal_LongestMatchWinsOverRegex()
    {
        var lexer = VocabularyBuilder.Create()
            .Regex("=", Word)
            .Literal("==", Number)
            .Build();

        var match = lexer.NextMatch("==");

        Assert.Equal(Number, match.Symbol.TokenId);
        Assert.Equal(2, match.Symbol.Length);
    }

    [Fact]
    public void Literal_TieGoesToFirstRegistered()
    {
        var lexer = VocabularyBuilder.Create()
            .Literal("if", Word)
            .Regex("[a-z]+", Number)
            .Build();

        Assert.Equal(Word, lexer.NextMatch("if").Symbol.TokenId);
    }

    [Fact]
    public void Literal_FollowsTheBuildersIgnoreCase()
    {
        var lexer = VocabularyBuilder.Create(RegexOptions.IgnoreCase)
            .Literal("select", Word)
            .Build();

        Assert.Equal(Word, lexer.NextMatch("SELECT").Symbol.TokenId);
    }

#pragma warning disable CS0618 // the obsolete Match overloads forward to Regex
    [Fact]
    public void Match_String_ForwardsToRegex() =>
        Assert.Equal(Word, VocabularyBuilder.Create().Match("[a-z]+", Word).Build().NextMatch("abc").Symbol.TokenId);

    [Fact]
    public void Match_Regex_ForwardsToRegex() =>
        Assert.Equal(Word, VocabularyBuilder.Create().Match(CommonPatterns.Identifier(), Word).Build().NextMatch("abc").Symbol.TokenId);
#pragma warning restore CS0618

    [Fact]
    public void IgnoreLiteral_SkipsTheText()
    {
        var lexer = VocabularyBuilder.Create()
            .Regex("[a-z]+", Word)
            .IgnoreLiteral(";")
            .IgnoreLiteral(" ")
            .Build();

        var match = lexer.NextMatch("; ;abc");

        Assert.Equal(Word, match.Symbol.TokenId);
        Assert.Equal(3, match.Symbol.Offset);
    }

    [Fact]
    public void IgnoreLiteral_FollowsTheBuildersIgnoreCase()
    {
        var lexer = VocabularyBuilder.Create(RegexOptions.IgnoreCase)
            .Regex("[0-9]+", Number)
            .IgnoreLiteral("rem")
            .Build();

        var match = lexer.NextMatch("REM42");

        Assert.Equal(Number, match.Symbol.TokenId);
        Assert.Equal(3, match.Symbol.Offset);
    }

    [Fact]
    public void IgnoreLiteral_EmptyText_Throws() =>
        Assert.Throws<ArgumentException>(() => VocabularyBuilder.Create().IgnoreLiteral(string.Empty));
}
