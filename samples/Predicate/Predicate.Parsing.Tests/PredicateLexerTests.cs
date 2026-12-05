using Lexi;
using System.Diagnostics.CodeAnalysis;

namespace Predicate.Parsing.Tests;

// Pins #74: the sample vocabulary must lex "==" as one EQUAL token.
[ExcludeFromCodeCoverage]
public sealed class PredicateLexerTests(Lexer lexer)
{
    private readonly Lexer lexer = lexer ?? throw new ArgumentNullException(nameof(lexer));

    [Theory]
    [InlineData("=", 1)]
    [InlineData("==", 2)]
    public void Equal_LexesAsOneToken(string source, int expectedLength)
    {
        var match = lexer.NextMatch(source);

        Assert.Equal(TokenIds.EQUAL, match.Symbol.TokenId);
        Assert.Equal(expectedLength, match.Symbol.Length);
    }

    [Theory]
    [InlineData("true", TokenIds.TRUE)]
    [InlineData("false", TokenIds.FALSE)]
    public void BooleanKeyword_LexesAsLiteral(string source, uint expected) =>
        Assert.Equal(expected, lexer.NextMatch(source).Symbol.TokenId);
}

