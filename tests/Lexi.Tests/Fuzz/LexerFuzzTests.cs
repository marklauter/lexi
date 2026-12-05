using CsCheck;
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace Lexi.Tests.Fuzz;

// Differential fuzzing: the lexer must produce the same token stream as a naive reference lexer built from the
// documented rules (skip ignorables to a fixed point; longest match wins; ties go to the lowest pattern index;
// a match counts only if it starts at the current offset). Vocabularies and inputs are both random, drawn from
// small alphabets so that patterns collide often. Run longer with the CsCheck_Time env var (seconds per property).
// A Regex caches one runner; another test class using the same CommonPatterns singleton on another thread makes
// EnumerateMatches allocate a fresh runner, so the zero-allocation property must not run in parallel with others.
[CollectionDefinition(DisableParallelization = true)]
[ExcludeFromCodeCoverage]
public sealed class NonParallelFuzz;

[Collection(typeof(NonParallelFuzz))]
[ExcludeFromCodeCoverage]
public sealed partial class LexerFuzzTests
{
    private const RegexOptions ReferenceOptions = RegexOptions.ExplicitCapture | RegexOptions.Singleline;

    private sealed record Entry(string Name, Pattern Pattern, Regex Reference, uint TokenId);

    [GeneratedRegex("a+")]
    private static partial Regex UnanchoredAs();

    [GeneratedRegex(@"\d")]
    private static partial Regex UnanchoredDigit();

    [GeneratedRegex(" ")]
    private static partial Regex UnanchoredSpace();

    private static readonly Entry[] MatchPool = BuildMatchPool();

    private static readonly Entry[] IgnorePool = BuildIgnorePool();

    private static Entry FromString(string pattern, uint tokenId) =>
        new(pattern, Pattern.New(pattern, tokenId), new Regex(pattern, ReferenceOptions), tokenId);

    private static Entry FromRegex(string name, Regex regex, uint tokenId) =>
        new(name, Pattern.New(regex, tokenId), regex, tokenId);

    private static Entry[] BuildMatchPool()
    {
        string[] strings = ["a", "b", "ab", "ba", "a+", "b*", "b*a", "a|ab", "ab|a", @"\d+", "-", "=", "==|=", "=|==", "[ab]+", ".", "a b"];
        var pool = new List<Entry>();
        foreach (var pattern in strings)
        {
            pool.Add(FromString(pattern, (uint)pool.Count));
        }

        pool.Add(FromRegex("CommonPatterns.IntegerLiteral", CommonPatterns.IntegerLiteral(), (uint)pool.Count));
        pool.Add(FromRegex("CommonPatterns.Identifier", CommonPatterns.Identifier(), (uint)pool.Count));
        pool.Add(FromRegex("unanchored a+", UnanchoredAs(), (uint)pool.Count));
        pool.Add(FromRegex(@"unanchored \d", UnanchoredDigit(), (uint)pool.Count));
        return [.. pool];
    }

    private static Entry[] BuildIgnorePool()
    {
        var pool = new List<Entry>
        {
            FromString(" +", 0),
            FromString("\n", 1),
            FromString("-", 2),
        };
        pool.Add(FromRegex("CommonPatterns.Whitespace", CommonPatterns.Whitespace(), (uint)pool.Count));
        pool.Add(FromRegex("CommonPatterns.NewLine", CommonPatterns.NewLine(), (uint)pool.Count));
        pool.Add(FromRegex("unanchored space", UnanchoredSpace(), (uint)pool.Count));
        return [.. pool];
    }

    private static readonly Gen<(Entry[] Match, Entry[] Ignore, string Input)> Case =
        Gen.Select(
            Gen.Shuffle(MatchPool, 1, 6),
            Gen.Shuffle(IgnorePool, 0, 2),
            Gen.String[Gen.Char["ab1- =\n"], 0, 24]);

    private static int ReferenceMatch(Regex regex, string input, int offset)
    {
        var match = regex.Match(input, offset);
        return match.Success && match.Index == offset ? match.Length : 0;
    }

    private static List<(int Offset, int Length, uint TokenId)> ReferenceLex(Entry[] match, Entry[] ignore, string input)
    {
        var tokens = new List<(int, int, uint)>();
        var offset = 0;
        while (true)
        {
            bool advanced;
            do
            {
                advanced = false;
                foreach (var entry in ignore)
                {
                    var length = ReferenceMatch(entry.Reference, input, offset);
                    offset += length;
                    advanced |= length > 0;
                }
            }
            while (advanced);

            if (offset >= input.Length)
            {
                tokens.Add((offset, 0, Pattern.EndOfSource));
                return tokens;
            }

            var bestLength = 0;
            var bestId = 0U;
            foreach (var entry in match)
            {
                var length = ReferenceMatch(entry.Reference, input, offset);
                if (length > bestLength)
                {
                    bestLength = length;
                    bestId = entry.TokenId;
                }
            }

            if (bestLength == 0)
            {
                tokens.Add((offset, 1, Pattern.NoMatch));
                return tokens;
            }

            tokens.Add((offset, bestLength, bestId));
            offset += bestLength;
        }
    }

    private static List<(int Offset, int Length, uint TokenId)> Lex(Lexer lexer, string input)
    {
        var tokens = new List<(int, int, uint)>();
        var result = lexer.NextMatch(input);
        for (var step = 0; step <= input.Length + 1; ++step)
        {
            tokens.Add((result.Symbol.Offset, result.Symbol.Length, result.Symbol.TokenId));
            if (!result.Symbol.IsMatch)
            {
                return tokens;
            }

            result = lexer.NextMatch(result);
        }

        Assert.Fail($"lexer did not finish within {input.Length + 2} steps");
        return tokens;
    }

    [Fact]
    public void Lexer_MatchesReferenceLexer() =>
        Case.Sample(
            c =>
            {
                var lexer = new Lexer([.. c.Match.Select(e => e.Pattern)], [.. c.Ignore.Select(e => e.Pattern)]);
                Assert.Equal(ReferenceLex(c.Match, c.Ignore, c.Input), Lex(lexer, c.Input));
            },
            iter: 5_000,
            print: Describe);

    private static string Describe((Entry[] Match, Entry[] Ignore, string Input) c) =>
        $"match [{string.Join(", ", c.Match.Select(e => e.Name))}] ignore [{string.Join(", ", c.Ignore.Select(e => e.Name))}] input \"{c.Input.Replace("\n", "\\n", StringComparison.Ordinal)}\"";

    private static int CountTokens(Lexer lexer, string input)
    {
        var count = 0;
        var result = lexer.NextMatch(input);
        while (result.Symbol.IsMatch)
        {
            ++count;
            result = lexer.NextMatch(result);
        }

        return count;
    }

    // Lexi's lex path is zero-allocation. The first pass warms up the regex runners; the second must not allocate.
    [Fact]
    public void Lexer_LexesWithoutAllocating() =>
        Case.Sample(
            c =>
            {
                var lexer = new Lexer([.. c.Match.Select(e => e.Pattern)], [.. c.Ignore.Select(e => e.Pattern)]);
                var warmup = CountTokens(lexer, c.Input);

                var before = GC.GetAllocatedBytesForCurrentThread();
                var count = CountTokens(lexer, c.Input);
                var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

                Assert.Equal(warmup, count);
                Assert.Equal(0, allocated);
            },
            iter: 2_000,
            threads: 1,
            print: Describe);
}
