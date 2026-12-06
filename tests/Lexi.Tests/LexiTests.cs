using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace Lexi.Tests;

[ExcludeFromCodeCoverage]
public sealed class LexiTests(Lexer lexer)
{
    private readonly Lexer lexer = lexer
        ?? throw new ArgumentNullException(nameof(lexer));

    [Theory]
    [InlineData("1", TestToken.IntegerLiteral)]
    [InlineData("-1", TestToken.IntegerLiteral)]
    [InlineData("10", TestToken.IntegerLiteral)]
    [InlineData("-10", TestToken.IntegerLiteral)]
    [InlineData("1.0", TestToken.FloatingPointLiteral)]
    [InlineData("0.1", TestToken.FloatingPointLiteral)]
    [InlineData("123.456", TestToken.FloatingPointLiteral)]
    [InlineData("-123.456", TestToken.FloatingPointLiteral)]
    [InlineData("+", TestToken.AdditionOperator)]
    [InlineData("-", TestToken.SubtractionOperator)]
    [InlineData("*", TestToken.MultiplicationOperator)]
    [InlineData("/", TestToken.DivisionOperator)]
    [InlineData("%", TestToken.ModulusOperator)]
    [InlineData("<", TestToken.GreaterThanOperator)]
    [InlineData("<=", TestToken.GreaterThanOrEqualOperator)]
    [InlineData("\"hello\"", TestToken.StringLiteral)]
    public void ReadsSymbol(string source, TestToken expectedId)
    {
        var result = lexer.NextToken(source, (uint)TestToken.WhiteSpace);
        Assert.Equal((uint)expectedId, result.Symbol.TokenId);
        Assert.Equal(source, result.Source.ReadSymbol(in result.Symbol));
    }

    [SuppressMessage("Performance", "CA1861:Avoid constant arrays as arguments", Justification = "unit test")]
    [SuppressMessage("Design", "CA1062:Validate arguments of public methods", Justification = "xUnit supplies both parameters from the [InlineData] above; null is unreachable, so a guard would be dead code. The method is only public because xUnit requires it.")]
    [Theory]
    [InlineData("1 -1 10 1.0 0.1 + -", new TestToken[] {
        TestToken.IntegerLiteral,
        TestToken.IntegerLiteral,
        TestToken.IntegerLiteral,
        TestToken.FloatingPointLiteral,
        TestToken.FloatingPointLiteral,
        TestToken.AdditionOperator,
        TestToken.SubtractionOperator })]
    public void ReadToEndOfSource(string source, TestToken[] expectedId)
    {
        var symbols = source.Split(' ');
        var nextSource = new Source(source);
        for (var i = 0; i < expectedId.Length; ++i)
        {
            var result = lexer.NextToken(nextSource, (uint)TestToken.WhiteSpace);
            Assert.Equal((uint)expectedId[i], result.Symbol.TokenId);
            var symbol = result.Symbol;
            Assert.Equal(symbols[i], result.Source.ReadSymbol(in symbol));
            nextSource = result.Source;
        }
    }

    [Fact]
    public void LexOrder()
    {
        var source = "from Address where Street startswith \"Cypress\" and (City = \"Tampa\" or City = \"Miami\")";
        var lexer = VocabularyBuilder
            .Create(RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)
            .Regex($"{nameof(TokenIds.FROM)}", TokenIds.FROM)
            .Regex($"{nameof(TokenIds.WHERE)}", TokenIds.WHERE)
            .Regex($"{nameof(TokenIds.SKIP)}", TokenIds.SKIP)
            .Regex($"{nameof(TokenIds.TAKE)}", TokenIds.TAKE)
            .Regex("contains|c", TokenIds.CONTAINS)
            .Regex("startswith|sw", TokenIds.STARTS_WITH)
            .Regex("endswith|ew", TokenIds.ENDS_WITH)
            .Regex(@"and|&&", TokenIds.LOGICAL_AND)
            .Regex(@"or|\|\|", TokenIds.LOGICAL_OR)
            .Regex("true", TokenIds.TRUE)
            .Regex("false", TokenIds.FALSE)
            .Regex(CommonPatterns.Identifier(), TokenIds.IDENTIFIER)
            .Regex(CommonPatterns.IntegerLiteral(), TokenIds.INTEGER_LITERAL)
            .Regex(CommonPatterns.FloatingPointLiteral(), TokenIds.FLOATING_POINT_LITERAL)
            .Regex(CommonPatterns.ScientificNotationLiteral(), TokenIds.SCIENTIFIC_NOTATION_LITERAL)
            .Regex(CommonPatterns.QuotedStringLiteral(), TokenIds.STRING_LITERAL)
            .Regex(CommonPatterns.CharacterLiteral(), TokenIds.CHAR_LITERAL)
            .Regex(@"\(", TokenIds.OPEN_PARENTHESIS)
            .Regex(@"\)", TokenIds.CLOSE_PARENTHESIS)
            .Regex("==|=", TokenIds.EQUAL)
            .Regex(">", TokenIds.GREATER_THAN)
            .Regex(">=", TokenIds.GREATER_THAN_OR_EQUAL)
            .Regex("<", TokenIds.LESS_THAN)
            .Regex("<=", TokenIds.LESS_THAN_OR_EQUAL)
            .Regex("!=", TokenIds.NOT_EQUAL)
            .Regex(CommonPatterns.Whitespace(), TokenIds.WHITE_SPACE)
            .Build();

        var match = lexer.NextToken(source, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.FROM, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.IDENTIFIER, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.WHERE, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.IDENTIFIER, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.STARTS_WITH, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.STRING_LITERAL, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.LOGICAL_AND, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.OPEN_PARENTHESIS, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.IDENTIFIER, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.EQUAL, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.STRING_LITERAL, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.LOGICAL_OR, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.IDENTIFIER, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.EQUAL, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.STRING_LITERAL, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.CLOSE_PARENTHESIS, match.Symbol.TokenId);
    }

    [Fact]
    public void LexOrder2()
    {
        var source = "(City = \"Tampa\" or City = \"Miami\")";

        var lexer = VocabularyBuilder
            .Create(RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)
            .Regex("(?:contains|c)", TokenIds.CONTAINS)
            .Regex("and|&&", TokenIds.LOGICAL_AND)
            .Regex(@"or|\|\|", TokenIds.LOGICAL_OR)
            .Regex(CommonPatterns.Identifier(), TokenIds.IDENTIFIER)
            .Regex(CommonPatterns.QuotedStringLiteral(), TokenIds.STRING_LITERAL)
            .Regex(CommonPatterns.CharacterLiteral(), TokenIds.CHAR_LITERAL)
            .Regex(@"\(", TokenIds.OPEN_PARENTHESIS)
            .Regex(@"\)", TokenIds.CLOSE_PARENTHESIS)
            .Regex("==|=", TokenIds.EQUAL)
            .Regex(CommonPatterns.Whitespace(), TokenIds.WHITE_SPACE)
            .Build();

        var match = lexer.NextToken(source, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.OPEN_PARENTHESIS, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.IDENTIFIER, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.EQUAL, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.STRING_LITERAL, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.LOGICAL_OR, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.IDENTIFIER, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.EQUAL, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.STRING_LITERAL, match.Symbol.TokenId);

        match = lexer.NextToken(match, TokenIds.WHITE_SPACE);
        Assert.Equal(TokenIds.CLOSE_PARENTHESIS, match.Symbol.TokenId);
    }

    internal static class TokenIds
    {
        public const uint WHITE_SPACE = 0;

        // literals
        public const uint FALSE = 1;
        public const uint TRUE = 2;
        public const uint FLOATING_POINT_LITERAL = 3;
        public const uint INTEGER_LITERAL = 4;
        public const uint SCIENTIFIC_NOTATION_LITERAL = 5;
        public const uint STRING_LITERAL = 6;
        public const uint CHAR_LITERAL = 7;

        // delimiters
        public const uint OPEN_PARENTHESIS = '('; // 40
        public const uint CLOSE_PARENTHESIS = ')'; // 41

        // comparison operators
        public const uint EQUAL = '='; // 61
        public const uint GREATER_THAN = '>'; // 62
        public const uint LESS_THAN = '<'; // 60
        public const uint NOT_EQUAL = 400;
        public const uint LESS_THAN_OR_EQUAL = 401;
        public const uint GREATER_THAN_OR_EQUAL = 402;
        public const uint STARTS_WITH = 405;
        public const uint ENDS_WITH = 406;
        public const uint CONTAINS = 407;

        // logical operators
        public const uint LOGICAL_AND = 403;
        public const uint LOGICAL_OR = 404;

        // names
        public const uint IDENTIFIER = 500;

        // keywords
        public const uint FROM = 300;
        public const uint WHERE = 301;
        public const uint SKIP = 302;
        public const uint TAKE = 303;
    }
}
