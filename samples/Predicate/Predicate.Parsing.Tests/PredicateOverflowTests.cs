using Predicate.Parsing.Exceptions;
using System.Diagnostics.CodeAnalysis;

namespace Predicate.Parsing.Tests;

// Found while pinning #75: int.Parse overflow escaped as OverflowException instead of a ParseException.
[ExcludeFromCodeCoverage]
public sealed class PredicateOverflowTests(Parser parser)
{
    private readonly Parser parser = parser ?? throw new ArgumentNullException(nameof(parser));

    [Theory]
    [InlineData("from a where b = 99999999999")]
    [InlineData("from a where b = 1 take 99999999999")]
    [InlineData("from a where b = 1e999")]
    [InlineData("from a where b = 1.5E999")]
    public void Parse_IntegerOverflow_ThrowsParseException(string source) =>
        Assert.Throws<ParseException>(() => parser.Parse(source));
}
