using Predicate.Parsing.Exceptions;
using System.Diagnostics.CodeAnalysis;

namespace Predicate.Parsing.Tests;

[ExcludeFromCodeCoverage]
public sealed class PredicateParserErrorTests(Parser parser)
{
    private readonly Parser parser = parser ?? throw new ArgumentNullException(nameof(parser));

    [Fact]
    public void Constructor_NullLexer_Throws() =>
        Assert.Throws<ArgumentNullException>(() => new Parser(null!));

    [Fact]
    public void Parse_NullSource_Throws() =>
        Assert.Throws<ArgumentNullException>(() => parser.Parse(null!));

    [Theory]
    [InlineData("")]
    [InlineData("from")]
    [InlineData("from T")]
    [InlineData("from T where")]
    [InlineData("from T where x")]
    [InlineData("from T where x =")]
    [InlineData("from T where (x = 1")]
    [InlineData("from T where x = 1 skip")]
    [InlineData("from T where x = 1 skip 5 take")]
    public void Parse_TruncatedSource_ThrowsUnexpectedEndOfSource(string source) =>
        Assert.Throws<UnexpectedEndOfSourceException>(() => parser.Parse(source));

    [Theory]
    [InlineData("nope")]                     // missing 'from'
    [InlineData("from 1")]                   // 'from' not followed by identifier
    [InlineData("from T nope")]              // missing 'where'
    [InlineData("from T where 1 = 1")]       // comparison must start with identifier or '('
    [InlineData("from T where x y")]         // missing comparison operator
    [InlineData("from T where x = )")]       // value position is not a literal
    [InlineData("from T where x = and")]     // logical operator at value position
    [InlineData("from T where (x = 1 y")]    // parenthetical not closed by ')'
    [InlineData("from T where x = 1 nope")]  // trailing token is neither skip nor take
    [InlineData("from T where x = 1 where")]  // trailing keyword is neither skip nor take
    [InlineData("from T where x = 1 skip 5 nope")]        // trailing token after skip
    [InlineData("from T where x = 1 skip 5 take 9 nope")] // trailing token after take
    [InlineData("from T where x = 1 skip x")] // skip value is not numeric
    [InlineData("from T where x = 1 take x")] // take value is not numeric
    public void Parse_UnexpectedToken_ThrowsUnexpectedToken(string source) =>
        Assert.Throws<UnexpectedTokenException>(() => parser.Parse(source));

    [Fact]
    public void Parse_UnmatchedCharacter_ReportsTheCharacter()
    {
        var exception = Assert.Throws<UnexpectedTokenException>(() => parser.Parse("from T where x = 1 @"));

        Assert.StartsWith("unexpected token '@' at 19.", exception.Message, StringComparison.Ordinal);
        Assert.Equal(19, exception.Offset);
    }

    [Theory]
    [InlineData("from T where", 12)]
    [InlineData("from T where x = 1 skip -1", 24)]
    [InlineData("from T where x = 99999999999", 17)]
    [InlineData("from T where x = 1e999", 17)]
    public void Parse_Error_CarriesTheOffset(string source, int offset) =>
        Assert.Equal(offset, Assert.ThrowsAny<ParseException>(() => parser.Parse(source)).Offset);

    [Fact]
    public void ParseException_WithoutOffset_ReportsMinusOne() =>
        Assert.Equal(-1, new ParseException("message").Offset);

    [Fact]
    public void Parse_UnmatchedSurrogatePair_ReportsTheWholeCharacter() =>
        Assert.StartsWith("unexpected token '😀' at 19.", Assert.Throws<UnexpectedTokenException>(() => parser.Parse("from T where x = 1 😀")).Message, StringComparison.Ordinal);
}
