using System.Diagnostics.CodeAnalysis;

namespace Lexi.Tests;

// Runs a test against each ILexer implementation.
public enum LexerKind
{
    Lexer,
    Dfa,
}

[ExcludeFromCodeCoverage]
internal static class LexerKinds
{
    public static TheoryData<LexerKind> All => [LexerKind.Lexer, LexerKind.Dfa];

    public static ILexer Create(this LexerKind kind, Pattern[] patterns) =>
        kind == LexerKind.Lexer ? new Lexer(patterns) : new DfaLexer(patterns);
}
