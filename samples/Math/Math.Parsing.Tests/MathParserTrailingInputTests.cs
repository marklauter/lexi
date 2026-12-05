using Math.Parsing.Exceptions;
using Math.Parsing.Expressions;
using System.Diagnostics.CodeAnalysis;

namespace Math.Parsing.Tests;

// Pins #75: binary minus without spaces, and input left over after the top-level expression.
[ExcludeFromCodeCoverage]
public sealed class MathParserTrailingInputTests(Parser parser)
{
    private readonly Parser parser = parser ?? throw new ArgumentNullException(nameof(parser));

    [Fact]
    public void Parse_MinusWithoutSpaces_IsSubtraction()
    {
        var expression = parser.Parse("1-2");

        var operation = Assert.IsType<BinaryOperation>(expression);
        Assert.Equal(TokenIds.SUBTRACT, operation.OperatorId);
        Assert.Equal(-1, expression.Evaluate());
    }

    [Theory]
    [InlineData("1 2")]
    [InlineData("1 )")]
    [InlineData("1 + 2 3")]
    public void Parse_TrailingToken_ThrowsUnexpectedToken(string source) =>
        Assert.Throws<UnexpectedTokenException>(() => parser.Parse(source));

    [Theory]
    [InlineData("1 +")]
    [InlineData("1 *")]
    [InlineData("1 + 2 *")]
    public void Parse_DanglingOperator_ThrowsUnexpectedEndOfSource(string source) =>
        Assert.Throws<UnexpectedEndOfSourceException>(() => parser.Parse(source));

    [Theory]
    [InlineData("-2", -2)]
    [InlineData("--2", 2)]
    [InlineData("2--3", 5)]
    [InlineData("-2 * 3", -6)]
    [InlineData("-(1 + 2)", -3)]
    [InlineData("-1.5", -1.5)]
    public void Parse_UnaryMinus_Negates(string source, double expected) =>
        Assert.Equal(expected, parser.Parse(source).Evaluate());

    [Fact]
    public void Parse_TrailingWhitespaceAfterOperator_ThrowsUnexpectedEndOfSource() =>
        Assert.Throws<UnexpectedEndOfSourceException>(() => parser.Parse("1 + "));

    [Fact]
    public void Parse_IntegerOverflow_ThrowsParseException() =>
        Assert.ThrowsAny<ParseException>(() => parser.Parse("99999999999"));
}
