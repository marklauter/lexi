using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace Lexi.Tests;

// Pins #73: a user-supplied Regex without \G must not match ahead of the current offset.
[ExcludeFromCodeCoverage]
public sealed class UnanchoredRegexTests
{
    private const uint Word = 1;
    private const uint Space = 2;
    private const uint Number = 3;

    [Fact]
    public void Match_UnanchoredRegex_DoesNotMatchAheadOfOffset()
    {
        var lexer = new Lexer([Pattern.New(new Regex("[a-z]+"), Word)], []);

        var match = lexer.NextMatch("123abc");

        Assert.False(match.Symbol.IsMatch);
        Assert.Equal(0, match.Symbol.Offset);
    }

    [Fact]
    public void Match_UnanchoredRegex_DoesNotBeatMatchAtOffset()
    {
        // The unanchored word regex finds "abc" (length 3) ahead of the number "1" (length 1) at offset 0.
        var lexer = new Lexer(
            [
                Pattern.New(@"\d+", Number),
                Pattern.New(new Regex("[a-z]+"), Word),
            ],
            []);

        var match = lexer.NextMatch("1abc");

        Assert.Equal(Number, match.Symbol.TokenId);
        Assert.Equal(0, match.Symbol.Offset);
        Assert.Equal(1, match.Source.Offset);
    }

    [Fact]
    public void Ignore_UnanchoredRegex_DoesNotSkipAheadOfOffset()
    {
        var lexer = VocabularyBuilder
            .Create()
            .Match("[a-z]+", Word)
            .Ignore(new Regex(" "), Space)
            .Build();

        var match = lexer.NextMatch("ab cd");

        Assert.Equal("ab", match.Source.ReadSymbol(in match.Symbol).ToString());
    }
}
