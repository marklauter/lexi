using System.Diagnostics.CodeAnalysis;

namespace Lexi.Tests;

// The parser's job in the tests: step over whitespace tokens.
[ExcludeFromCodeCoverage]
internal static class LexerExtensions
{
    public static MatchResult NextToken(this ILexer lexer, Source source, uint trivia)
    {
        var match = lexer.NextMatch(source);
        while (match.Symbol.TokenId == trivia)
        {
            match = lexer.NextMatch(match);
        }

        return match;
    }

    public static MatchResult NextToken(this ILexer lexer, MatchResult matchResult, uint trivia) =>
        lexer.NextToken(matchResult.Source, trivia);

    public static MatchResult NextToken(this ILexer lexer, string source, uint trivia) =>
        lexer.NextToken(new Source(source), trivia);
}
