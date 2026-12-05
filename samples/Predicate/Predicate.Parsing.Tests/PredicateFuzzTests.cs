using CsCheck;
using Predicate.Parsing.Exceptions;
using System.Diagnostics.CodeAnalysis;

namespace Predicate.Parsing.Tests;

// Property-based fuzzing of the Predicate parser. Run longer with the CsCheck_Time env var (seconds per property).
[ExcludeFromCodeCoverage]
public sealed class PredicateFuzzTests(Parser parser)
{
    private readonly Parser parser = parser ?? throw new ArgumentNullException(nameof(parser));

    private static readonly Gen<string> Statement =
        Gen.Select(
            Gen.OneOf<string>("from", "from x", "from x where", ""),
            Gen.OneOf<string>(
                    "from", "where", "skip", "take", "and", "or", "&&", "||", "contains", "sw", "ew", "(", ")",
                    "=", "==", "!=", "<", "<=", ">", ">=", "x", "City", "1", "-1", "1.5", "1e3", "99999999999",
                    "\"s\"", "\"", "'c'", "'", "true", "false", "null", "$")
                .Array[0, 10],
            (head, tail) => string.Join(' ', tail.Prepend(head)));

    [Fact]
    public void Parse_AnyInput_ReturnsOrThrowsParseException() =>
        Statement.Sample(
            source =>
            {
                var exception = Record.Exception(() => parser.Parse(source));
                Assert.True(exception is null or ParseException, $"'{source}' threw {exception}");
            },
            iter: 5_000,
            print: source => $"'{source}'");
}
