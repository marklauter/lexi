using BenchmarkDotNet.Attributes;

namespace Lexi.Benchmarks;

/// <summary>
/// Lexes the same SQL source with a vocabulary that grows to SQLite's: its 147 keywords and 27 operators. A keyword
/// left out of the vocabulary lexes as an identifier of the same length, so every size yields the same token count.
/// </summary>
[MemoryDiagnoser]
public class SqlVocabularyBenchmarks
{
    public enum KeywordKind
    {
        Regex,
        Literal,
    }

    private Lexer lexer = null!;
    private string source = null!;

    [Params(0, 20, 60, 147)]
    public int KeywordCount { get; set; }

    [Params(KeywordKind.Regex, KeywordKind.Literal)]
    public KeywordKind Kind { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var builder = VocabularyBuilder.Create();
        for (var i = 0; i < KeywordCount; ++i)
        {
            _ = Kind == KeywordKind.Regex
                ? builder.Regex(SqlCorpus.Keywords[i], SqlCorpus.FirstKeyword + (uint)i)
                : builder.Literal(SqlCorpus.Keywords[i], SqlCorpus.FirstKeyword + (uint)i);
        }

        for (var i = 0; i < SqlCorpus.Operators.Length; ++i)
        {
            _ = builder.Literal(SqlCorpus.Operators[i], SqlCorpus.FirstOperator + (uint)i);
        }

        lexer = builder
            .Match(SqlCorpus.Values())
            .Regex(CommonPatterns.Whitespace(), SqlCorpus.Trivia)
            .Regex("--[^\n]*", SqlCorpus.Trivia)
            .Build();

        source = SqlCorpus.Source(200);
    }

    /// <summary>Returns the count of tokens other than whitespace and comments.</summary>
    [Benchmark]
    public int Lex()
    {
        var count = 0;
        var result = lexer.NextMatch(source);
        while (result.Symbol.IsMatch)
        {
            if (result.Symbol.TokenId != SqlCorpus.Trivia)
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
