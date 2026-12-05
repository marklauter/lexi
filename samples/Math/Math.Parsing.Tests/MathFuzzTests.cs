using CsCheck;
using Math.Parsing.Exceptions;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Math.Parsing.Tests;

// Property-based fuzzing of the Math parser. Run longer with the CsCheck_Time env var (seconds per property).
[ExcludeFromCodeCoverage]
public sealed class MathFuzzTests(Parser parser)
{
    private readonly Parser parser = parser ?? throw new ArgumentNullException(nameof(parser));

    private static readonly Gen<string> Space = Gen.OneOf<string>(string.Empty, " ", "  ");

    private static readonly Gen<(string Text, double Value)> Literal = Gen.OneOf(
        Gen.Int[0, 100_000].Select(i => (i.ToString(CultureInfo.InvariantCulture), (double)i)),
        Gen.Select(Gen.Int[0, 999], Gen.Int[0, 99], (whole, fraction) =>
        {
            var text = $"{whole}.{fraction:00}";
            return (text, double.Parse(text, CultureInfo.InvariantCulture));
        }));

    private static readonly char[] Operators = ['+', '-', '*', '/', '%'];

    private static double Apply(char op, double left, double right) => op switch
    {
        '+' => left + right,
        '-' => left - right,
        '*' => left * right,
        '/' => left / right,
        _ => left % right,
    };

    // Fully parenthesized trees: the expected value follows from the tree alone, whatever the precedence rules.
    private static Gen<(string Text, double Value)> Tree(int depth) => depth == 0
        ? Literal
        : Gen.OneOf(
            Literal,
            Gen.Select(Tree(depth - 1), Gen.OneOf(Operators), Tree(depth - 1), Space, Space, (left, op, right, s1, s2) =>
                ($"({s1}{left.Text}{s2}{op}{s1}{right.Text}{s2})", Apply(op, left.Value, right.Value))),
            Gen.Select(Tree(depth - 1), Space, (operand, s) => ($"-{s}{operand.Text}", -operand.Value)));

    // Flat chains: the expected value applies * / % before + -, each left to right.
    private static readonly Gen<(string Text, double Value)> Chain =
        Gen.Select(Literal, Gen.Select(Gen.OneOf(Operators), Literal, Space).Array[0, 8], (first, rest) =>
        {
            var text = first.Text + string.Concat(rest.Select(r => $"{r.Item3}{r.Item1}{r.Item3}{r.Item2.Text}"));
            var terms = new List<double> { first.Value };
            var signs = new List<char> { '+' };
            foreach (var (op, operand, _) in rest)
            {
                if (op is '+' or '-')
                {
                    terms.Add(operand.Value);
                    signs.Add(op);
                }
                else
                {
                    terms[^1] = Apply(op, terms[^1], operand.Value);
                }
            }

            var value = terms[0];
            for (var i = 1; i < terms.Count; ++i)
            {
                value = Apply(signs[i], value, terms[i]);
            }

            return (text, value);
        });

    private static readonly Gen<string> TokenSoup =
        Gen.OneOf<string>("1", "23", "2147483648", "-", "1.5", "2e3", "+", "*", "/", "%", "(", ")", " ", "x", "e", ".")
            .Array[0, 12]
            .Select(string.Concat);

    [Fact]
    public void Parse_ParenthesizedTree_EvaluatesLikeTheTree() =>
        Tree(4).Sample(c => Assert.Equal(c.Value, parser.Parse(c.Text).Evaluate()), iter: 2_000, print: c => c.Text);

    [Fact]
    public void Parse_FlatChain_HonorsPrecedenceAndLeftAssociativity() =>
        Chain.Sample(c => Assert.Equal(c.Value, parser.Parse(c.Text).Evaluate()), iter: 2_000, print: c => c.Text);

    [Fact]
    public void Parse_AnyInput_ReturnsOrThrowsParseException() =>
        TokenSoup.Sample(
            source =>
            {
                var exception = Record.Exception(() => parser.Parse(source));
                Assert.True(exception is null or ParseException, $"'{source}' threw {exception}");
            },
            iter: 5_000,
            print: source => $"'{source}'");
}
