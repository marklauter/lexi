using BenchmarkDotNet.Attributes;
using Superpower;
using Superpower.Parsers;
using Superpower.Tokenizers;
using System.Text.RegularExpressions;

namespace Lexi.Benchmarks;

/// <summary>
/// Tokenizes the SQL source of <see cref="SqlVocabularyBenchmarks"/> with Superpower's tokenizer and the same
/// vocabulary, for comparison. Trivia is a token here too, so the token count matches.
/// </summary>
[MemoryDiagnoser]
public class SuperpowerBenchmarks
{
    // Compiled, as Lexi compiles its regexes.
    private const RegexOptions Options = RegexOptions.Compiled;

    private Tokenizer<uint> tokenizer = null!;
    private string source = null!;

    [Params(0, 20, 60, 147)]
    public int KeywordCount { get; set; }

    [Params(SqlVocabularyBenchmarks.KeywordKind.Regex, SqlVocabularyBenchmarks.KeywordKind.Literal)]
    public SqlVocabularyBenchmarks.KeywordKind Kind { get; set; }

    // Superpower takes the first recognizer that matches, so order does the work of longest match: comments before
    // '-', delimited keywords before identifiers, longer operators first.
    [GlobalSetup]
    public void Setup()
    {
        var builder = new TokenizerBuilder<uint>()
            .Match(Span.WhiteSpace, SqlCorpus.Trivia)
            .Match(Span.Regex("--[^\n]*", Options), SqlCorpus.Trivia);
        for (var i = 0; i < KeywordCount; ++i)
        {
            var keyword = SqlCorpus.Keywords[i];
            builder = builder.Match(
                Kind == SqlVocabularyBenchmarks.KeywordKind.Regex ? Span.Regex(keyword, Options) : Span.EqualTo(keyword),
                SqlCorpus.FirstKeyword + (uint)i,
                requireDelimiters: true);
        }

        builder = builder
            .Match(Span.Regex("[A-Za-z_][A-Za-z0-9_]*", Options), SqlCorpus.Identifier, requireDelimiters: true)
            .Match(Span.Regex(@"\d+(\.\d+)?", Options), SqlCorpus.Number, requireDelimiters: true)
            .Match(Span.Regex("'([^']|'')*'", Options), SqlCorpus.String);
        foreach (var i in Enumerable.Range(0, SqlCorpus.Operators.Length).OrderByDescending(i => SqlCorpus.Operators[i].Length))
        {
            builder = builder.Match(Span.EqualTo(SqlCorpus.Operators[i]), SqlCorpus.FirstOperator + (uint)i);
        }

        tokenizer = builder.Build();
        source = SqlCorpus.Source(200);
    }

    /// <summary>Returns the token count, walking the list the way a Superpower parser consumes it.</summary>
    [Benchmark]
    public int Tokenize()
    {
        var count = 0;
        var result = tokenizer.Tokenize(source).ConsumeToken();
        while (result.HasValue)
        {
            ++count;
            result = result.Remainder.ConsumeToken();
        }

        return count;
    }
}
