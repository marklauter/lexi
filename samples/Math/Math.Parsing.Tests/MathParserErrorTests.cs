using Math.Parsing.Exceptions;
using System.Diagnostics.CodeAnalysis;

namespace Math.Parsing.Tests;

[ExcludeFromCodeCoverage]
public sealed class MathParserErrorTests(Parser parser)
{
    private readonly Parser parser = parser ?? throw new ArgumentNullException(nameof(parser));

    [Fact]
    public void Constructor_NullLexer_Throws() =>
        Assert.Throws<ArgumentNullException>(() => new Parser(null!));

    [Fact]
    public void Parse_NullSource_Throws() =>
        Assert.Throws<ArgumentNullException>(() => parser.Parse(null!));

    [Theory]
    [InlineData("+")]
    [InlineData("*")]
    [InlineData("/")]
    [InlineData("%")]
    public void Parse_OperatorAtValuePosition_ThrowsUnexpectedToken(string source) =>
        Assert.Throws<UnexpectedTokenException>(() => parser.Parse(source));

    [Theory]
    [InlineData("(1")]
    [InlineData("(1 + 2")]
    public void Parse_UnclosedParenthesis_ThrowsUnexpectedEndOfSource(string source) =>
        Assert.Throws<UnexpectedEndOfSourceException>(() => parser.Parse(source));

    [Theory]
    [InlineData("(1 2)")]
    [InlineData("(1 + 2 3)")]
    public void Parse_UnexpectedTokenWhereCloseParenExpected_ThrowsUnexpectedToken(string source) =>
        Assert.Throws<UnexpectedTokenException>(() => parser.Parse(source));

    [Theory]
    [InlineData("1 + @", 4)]
    [InlineData("1 +", 3)]
    [InlineData("(1", 2)]
    [InlineData("1 2", 2)]
    [InlineData("99999999999", 0)]
    [InlineData("1e999", 0)]
    public void Parse_Error_CarriesTheOffset(string source, int offset) =>
        Assert.Equal(offset, Assert.ThrowsAny<ParseException>(() => parser.Parse(source)).Offset);

    [Fact]
    public void ParseException_WithoutOffset_ReportsMinusOne() =>
        Assert.Equal(-1, new ParseException("message").Offset);

    [Fact]
    public void Parse_UnmatchedSurrogatePair_ReportsTheWholeCharacter() =>
        Assert.StartsWith("unexpected token '😀' at 4.", Assert.Throws<UnexpectedTokenException>(() => parser.Parse("1 + 😀")).Message, StringComparison.Ordinal);
}
