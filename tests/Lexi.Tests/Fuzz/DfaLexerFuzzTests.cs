using CsCheck;
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace Lexi.Tests.Fuzz;

// Differential fuzzing for DfaLexer. The reference takes, per pattern, the longest prefix the whole pattern
// matches (a fully anchored .NET regex), so it checks the DFA's longest-match semantics within a pattern as well as
// across patterns; ties go to the lowest pattern index.
[Collection(typeof(NonParallelFuzz))]
[ExcludeFromCodeCoverage]
public sealed partial class DfaLexerFuzzTests
{
    private sealed record Entry(string Name, Pattern Pattern, Regex Whole);

    private const string Alphabet = "abcxyAB019 \n-=#?";

    private static readonly (string Pattern, RegexOptions Options)[] Strings =
    [
        ("a", RegexOptions.None), ("b", RegexOptions.None), ("ab", RegexOptions.None), ("ba", RegexOptions.None),
        ("a+", RegexOptions.None), ("b*", RegexOptions.None), ("b*a", RegexOptions.None), ("a|ab", RegexOptions.None),
        ("ab|a", RegexOptions.None), (@"\d+", RegexOptions.None), ("-", RegexOptions.None), ("==|=", RegexOptions.None),
        ("[ab]+", RegexOptions.None), (".", RegexOptions.None), ("a b", RegexOptions.None), (" +", RegexOptions.None),
        ("\n", RegexOptions.None), ("(a|b)*c", RegexOptions.None), ("a{2,3}", RegexOptions.None),
        ("(ab){2}", RegexOptions.None), ("[^a]", RegexOptions.None), ("a?b", RegexOptions.None), (@"\s+", RegexOptions.None),
        (@"\w+", RegexOptions.None), ("[a-c-[b]]+", RegexOptions.None), ("(?i:a)b", RegexOptions.None),
        ("x|xy|xyz", RegexOptions.None), ("ab", RegexOptions.IgnoreCase), ("[a-c]{2,}", RegexOptions.IgnoreCase),
        (@"\d*", RegexOptions.None),
    ];

    private static readonly Entry[] Pool = BuildPool();

    private static Entry[] BuildPool()
    {
        var pool = new List<Entry>();
        foreach (var (pattern, options) in Strings)
        {
            pool.Add(new(
                $"{pattern} {options}",
                Pattern.New(pattern, (uint)pool.Count, options),
                new Regex($@"\A(?:{pattern})\z", options | RegexOptions.Singleline | RegexOptions.CultureInvariant)));
        }

        pool.Add(new("literal ab", Pattern.Literal("ab", (uint)pool.Count), WholeAb()));
        pool.Add(new("literal AB ignore case", Pattern.Literal("AB", (uint)pool.Count, ignoreCase: true), WholeAbIgnoreCase()));
        return [.. pool];
    }

    private static readonly Gen<(Entry[] Match, string Input)> Case =
        from match in Gen.Shuffle(Pool, 1, 7)
        from input in Gen.String[Gen.Char[Alphabet], 0, 24]
        select (match, input);

    private static int LongestMatch(Regex whole, string input, int offset)
    {
        for (var length = input.Length - offset; length > 0; --length)
        {
            if (whole.IsMatch(input.AsSpan(offset, length)))
            {
                return length;
            }
        }

        return 0;
    }

    private static List<(int Offset, int Length, uint TokenId)> ReferenceLex(Entry[] match, string input)
    {
        var tokens = new List<(int, int, uint)>();
        var offset = 0;
        while (true)
        {
            if (offset >= input.Length)
            {
                tokens.Add((offset, 0, Pattern.EndOfSource));
                return tokens;
            }

            var bestLength = 0;
            var bestId = 0U;
            foreach (var entry in match)
            {
                var length = LongestMatch(entry.Whole, input, offset);
                if (length > bestLength)
                {
                    bestLength = length;
                    bestId = entry.Pattern.Token;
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

    private static List<(int Offset, int Length, uint TokenId)> Lex(DfaLexer lexer, string input)
    {
        var tokens = new List<(int, int, uint)>();
        var result = lexer.NextMatch(input);
        for (var step = 0; step <= input.Length + 1; ++step)
        {
            tokens.Add((result.Symbol.Offset, result.Symbol.Length, result.Symbol.TokenId));
            if (!result.Symbol.IsMatch)
            {
                Assert.Equal(result.Symbol.Offset, result.Source.Offset);
                return tokens;
            }

            result = lexer.NextMatch(result);
        }

        Assert.Fail($"lexer did not finish within {input.Length + 2} steps");
        return tokens;
    }

    [Fact]
    public void DfaLexer_MatchesLongestMatchReference() =>
        Case.Sample(
            c => Assert.Equal(ReferenceLex(c.Match, c.Input), Lex(new DfaLexer([.. c.Match.Select(e => e.Pattern)]), c.Input)),
            iter: 5_000,
            print: Describe);

    [Fact]
    public void DfaLexer_LexesWithoutAllocating() =>
        Case.Sample(
            c =>
            {
                var lexer = new DfaLexer([.. c.Match.Select(e => e.Pattern)]);
                var warmup = CountTokens(lexer, c.Input);

                // Building a DfaLexer allocates a large class map, which can start a background GC; a GC inside the
                // window moves the thread's allocation count without any allocation, so the window forbids one.
                Assert.True(GC.TryStartNoGCRegion(1 << 20));
                var before = GC.GetAllocatedBytesForCurrentThread();
                var count = CountTokens(lexer, c.Input);
                var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                GC.EndNoGCRegion();

                Assert.Equal(warmup, count);
                Assert.Equal(0, allocated);
            },
            iter: 2_000,
            threads: 1,
            print: Describe);

    // The first pass may allocate while the JIT compiles and tiers up the lex loop; the second must not.
    private static int CountTokens(DfaLexer lexer, string input)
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

    private static string Describe((Entry[] Match, string Input) c) =>
        $"match [{string.Join(", ", c.Match.Select(e => e.Name))}] input \"{c.Input.Replace("\n", "\\n", StringComparison.Ordinal)}\"";
    [GeneratedRegex(@"\Aab\z")]
    private static partial Regex WholeAb();

    [GeneratedRegex(@"\AAB\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WholeAbIgnoreCase();
}
