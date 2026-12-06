using BenchmarkDotNet.Attributes;

namespace Lexi.Benchmarks;

/// <summary>
/// Lexes the SQL source with SQLite's full vocabulary and a growing ignore set. Whitespace and line comments occur in
/// the source; the other ignore patterns never match it. <see cref="SkipMode.Token"/> registers the same patterns as
/// match patterns and drops their tokens in the loop, for comparison with the ignore pass.
/// </summary>
[MemoryDiagnoser]
public class IgnoreBenchmarks
{
    public enum SkipMode
    {
        Ignore,
        Token,
    }

    private const uint Skip = 99;

    private static readonly string[] IgnorePatterns =
    [
        @"\s+",
        "--[^\n]*",
        @"/\*([^*]|\*+[^*/])*\*+/",
        "#[^\n]*",
        "//[^\n]*",
        @"\{[^}]*\}",
        @"REM\b[^\n]*",
        ";;[^\n]*",
    ];

    private Lexer lexer = null!;
    private string source = null!;

    [Params(2, 4, 8)]
    public int IgnoreCount { get; set; }

    [Params(SkipMode.Ignore, SkipMode.Token)]
    public SkipMode Mode { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var builder = SqlCorpus.Vocabulary();
        for (var i = 0; i < IgnoreCount; ++i)
        {
            _ = Mode == SkipMode.Ignore
                ? builder.Ignore(IgnorePatterns[i])
                : builder.Regex(IgnorePatterns[i], Skip);
        }

        lexer = builder.Build();
        source = SqlCorpus.Source(200);
    }

    /// <summary>Returns the count of tokens not skipped.</summary>
    [Benchmark]
    public int Lex()
    {
        var count = 0;
        var result = lexer.NextMatch(source);
        while (result.Symbol.IsMatch)
        {
            if (result.Symbol.TokenId != Skip)
            {
                ++count;
            }

            result = lexer.NextMatch(result);
        }

        return result.Symbol.TokenId == Pattern.EndOfSource
            ? count
            : throw new InvalidOperationException($"Lex failed at {result.Symbol.Offset}.");
    }
}
