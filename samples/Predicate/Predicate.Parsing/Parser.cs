using Lexi;
using Predicate.Parsing.Exceptions;
using Predicate.Parsing.Expressions;
using System.Globalization;

namespace Predicate.Parsing;

// Grammar, ISO EBNF:
//
// (* Keywords are case-insensitive. Whitespace and line breaks are ignored. *)
// statement   = "from" , identifier , "where" , logical_or ,
//               [ "skip" , count ] , [ "take" , count ] ;
// logical_or  = logical_and , { ( "or" | "||" ) , logical_and } ;
// logical_and = comparison , { ( "and" | "&&" ) , comparison } ;
// comparison  = identifier , operator , literal
//             | "(" , logical_or , ")" ;
// operator    = "=" | "==" | "!=" | "<" | "<=" | ">" | ">="
//             | "startswith" | "sw" | "endswith" | "ew" | "contains" ;
// literal     = integer | float | scientific | string | char
//             | "true" | "false" | "null" ;
// count       = integer ;  (* non-negative *)
//
// identifier  = ? CommonPatterns.Identifier ? ;  (* except the keywords above, in any case *)
// integer     = ? CommonPatterns.IntegerLiteral ? ;
// float       = ? CommonPatterns.FloatingPointLiteral ? ;
// scientific  = ? CommonPatterns.ScientificNotationLiteral ? ;
// string      = ? CommonPatterns.QuotedStringLiteral ? ;
// char        = ? CommonPatterns.CharacterLiteral ? ;

public sealed class Parser(Lexer lexer)
{
    private readonly Lexer lexer = lexer
        ?? throw new ArgumentNullException(nameof(lexer));

    private readonly ref struct ParseResult(
        Expression expression,
        MatchResult matchResult)
    {
        public readonly Expression Expression = expression;
        public readonly MatchResult MatchResult = matchResult;
    }

    public Statement Parse(string source)
    {
        ArgumentNullException.ThrowIfNull(source);

        var matchResult = Next(new Source(source));
        Expect(in matchResult, TokenIds.FROM, "'from'");

        matchResult = Next(matchResult);
        var from = ParseIdentifier(in matchResult, "identifier");

        matchResult = Next(matchResult);
        Expect(in matchResult, TokenIds.WHERE, "'where'");

        var predicate = ParseLogicalOr(Next(matchResult));
        matchResult = Next(predicate.MatchResult);

        int? skip = null;
        if (matchResult.Symbol.TokenId == TokenIds.SKIP)
        {
            matchResult = Next(matchResult);
            skip = ParseCount(in matchResult);
            matchResult = Next(matchResult);
        }

        int? take = null;
        if (matchResult.Symbol.TokenId == TokenIds.TAKE)
        {
            matchResult = Next(matchResult);
            take = ParseCount(in matchResult);
            matchResult = Next(matchResult);
        }

        return matchResult.Symbol.IsEndOfSource
            ? new Statement(from, predicate.Expression, skip, take)
            : throw Unexpected(
                in matchResult,
                take is not null ? "end of source"
                : skip is not null ? "'take' or end of source"
                : "'and', 'or', 'skip', 'take' or end of source");
    }

    private ParseResult ParseLogicalOr(MatchResult matchResult)
    {
        var left = ParseLogicalAnd(matchResult);

        matchResult = Next(left.MatchResult);
        while (matchResult.Symbol.TokenId == TokenIds.LOGICAL_OR)
        {
            var right = ParseLogicalAnd(Next(matchResult));
            left = new(
                new LogicalExpression(left.Expression, LogicalOperators.Or, right.Expression),
                right.MatchResult);

            matchResult = Next(right.MatchResult);
        }

        return left;
    }

    private ParseResult ParseLogicalAnd(MatchResult matchResult)
    {
        var left = ParseComparison(matchResult);

        matchResult = Next(left.MatchResult);
        while (matchResult.Symbol.TokenId == TokenIds.LOGICAL_AND)
        {
            var right = ParseComparison(Next(matchResult));
            left = new(
                new LogicalExpression(left.Expression, LogicalOperators.And, right.Expression),
                right.MatchResult);

            matchResult = Next(right.MatchResult);
        }

        return left;
    }

    private ParseResult ParseComparison(MatchResult matchResult)
    {
        if (matchResult.Symbol.TokenId == TokenIds.OPEN_PARENTHESIS)
        {
            return ParseGroup(matchResult);
        }

        var left = ParseIdentifier(in matchResult, "identifier or '('");

        matchResult = Next(matchResult);
        var op = matchResult.Symbol.IsComparisonOperator()
            ? ComparisonOperator.FromUInt32(matchResult.Symbol.TokenId).Value
            : throw Unexpected(in matchResult, "comparison operator");

        matchResult = Next(matchResult);
        var right = ParseLiteral(in matchResult);

        return new(new ComparisonExpression(left, op, right), matchResult);
    }

    private ParseResult ParseGroup(MatchResult matchResult)
    {
        var inner = ParseLogicalOr(Next(matchResult));

        matchResult = Next(inner.MatchResult);
        return matchResult.Symbol.TokenId == TokenIds.CLOSE_PARENTHESIS
            ? new(new ParentheticalExpression(inner.Expression), matchResult)
            : throw Unexpected(in matchResult, "')'");
    }

    private static Identifier ParseIdentifier(ref readonly MatchResult matchResult, string expected) =>
        matchResult.Symbol.IsIdentifier()
            ? Identifier.FromString(Read(in matchResult))
            : throw Unexpected(in matchResult, expected);

    private static Expression ParseLiteral(ref readonly MatchResult matchResult) => matchResult.Symbol.TokenId switch
    {
        TokenIds.INTEGER_LITERAL => NumericLiteral.FromInt32(ParseInt32(in matchResult)),
        TokenIds.FLOATING_POINT_LITERAL => new NumericLiteral(NumericTypes.FloatingPoint, ParseDouble(in matchResult)),
        TokenIds.SCIENTIFIC_NOTATION_LITERAL => new NumericLiteral(NumericTypes.ScientificNotation, ParseDouble(in matchResult)),
        TokenIds.STRING_LITERAL => StringLiteral.FromString(Read(in matchResult)),
        TokenIds.CHAR_LITERAL => CharacterLiteral.FromString(Read(in matchResult)),
        TokenIds.TRUE => BooleanLiteral.FromBoolean(true),
        TokenIds.FALSE => BooleanLiteral.FromBoolean(false),
        TokenIds.NULL_LITERAL => new NullLiteral(),
        _ => throw Unexpected(in matchResult, "literal"),
    };

    private static int ParseCount(ref readonly MatchResult matchResult)
    {
        if (matchResult.Symbol.TokenId != TokenIds.INTEGER_LITERAL)
        {
            throw Unexpected(in matchResult, "integer");
        }

        var count = ParseInt32(in matchResult);
        return count >= 0
            ? count
            : throw new ParseException($"count '{count}' at {matchResult.Symbol.Offset} is negative.", matchResult.Symbol.Offset);
    }

    private static int ParseInt32(ref readonly MatchResult matchResult)
    {
        var value = matchResult.Source.ReadSymbol(in matchResult.Symbol);
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer)
            ? integer
            : throw new ParseException($"integer literal '{value}' at {matchResult.Symbol.Offset} is out of range.", matchResult.Symbol.Offset);
    }

    private static double ParseDouble(ref readonly MatchResult matchResult)
    {
        var value = matchResult.Source.ReadSymbol(in matchResult.Symbol);
        var number = double.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);
        return double.IsFinite(number)
            ? number
            : throw new ParseException($"numeric literal '{value}' at {matchResult.Symbol.Offset} is out of range.", matchResult.Symbol.Offset);
    }

    private static void Expect(ref readonly MatchResult matchResult, uint tokenId, string expected)
    {
        if (matchResult.Symbol.TokenId != tokenId)
        {
            throw Unexpected(in matchResult, expected);
        }
    }

    // Whitespace is trivia: the lexer returns it, the parser steps over it.
    private MatchResult Next(Source source)
    {
        var matchResult = lexer.NextMatch(source);
        while (matchResult.Symbol.TokenId == TokenIds.WHITE_SPACE)
        {
            matchResult = lexer.NextMatch(matchResult);
        }

        return matchResult;
    }

    private MatchResult Next(MatchResult matchResult) => Next(matchResult.Source);

    private static ParseException Unexpected(ref readonly MatchResult matchResult, string expected) =>
        matchResult.Symbol.IsEndOfSource
            ? new UnexpectedEndOfSourceException($"unexpected end of source at {matchResult.Symbol.Offset}. expected {expected}.", matchResult.Symbol.Offset)
            : new UnexpectedTokenException($"unexpected token '{Read(in matchResult)}' at {matchResult.Symbol.Offset}. expected {expected}.", matchResult.Symbol.Offset);

    private static string Read(ref readonly MatchResult matchResult)
    {
        // A NoMatch symbol covers one UTF-16 unit; widen it to a whole surrogate pair.
        var span = matchResult.Source.Span;
        var offset = matchResult.Symbol.Offset;
        var length = !matchResult.Symbol.IsMatch && offset + 1 < span.Length && char.IsSurrogatePair(span[offset], span[offset + 1])
            ? 2
            : matchResult.Symbol.Length;
        return span.Slice(offset, length).ToString();
    }
}
