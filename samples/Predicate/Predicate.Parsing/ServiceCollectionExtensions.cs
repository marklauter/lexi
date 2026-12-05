using Lexi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Text.RegularExpressions;

namespace Predicate.Parsing;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddParser(this IServiceCollection services)
    {
        var builder = VocabularyBuilder
            .Create(RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)
            // Every keyword and operator word is registered before Identifier: it ties with the identifier pattern
            // on length, and the lexer breaks length ties by lowest pattern index, so the keyword must come first
            // to win. Without this, "and", "true", "null" and the rest lex as identifiers.
            .Literal("from", TokenIds.FROM)
            .Literal("where", TokenIds.WHERE)
            .Literal("skip", TokenIds.SKIP)
            .Literal("take", TokenIds.TAKE)
            .Literal("contains", TokenIds.CONTAINS)
            .Literal("startswith", TokenIds.STARTS_WITH)
            .Literal("sw", TokenIds.STARTS_WITH)
            .Literal("endswith", TokenIds.ENDS_WITH)
            .Literal("ew", TokenIds.ENDS_WITH)
            .Literal("and", TokenIds.LOGICAL_AND)
            .Literal("&&", TokenIds.LOGICAL_AND)
            .Literal("or", TokenIds.LOGICAL_OR)
            .Literal("||", TokenIds.LOGICAL_OR)
            .Literal("null", TokenIds.NULL_LITERAL)
            .Literal("true", TokenIds.TRUE)
            .Literal("false", TokenIds.FALSE)
            .Regex(CommonPatterns.Identifier(), TokenIds.IDENTIFIER)
            .Regex(CommonPatterns.IntegerLiteral(), TokenIds.INTEGER_LITERAL)
            .Regex(CommonPatterns.FloatingPointLiteral(), TokenIds.FLOATING_POINT_LITERAL)
            .Regex(CommonPatterns.ScientificNotationLiteral(), TokenIds.SCIENTIFIC_NOTATION_LITERAL)
            .Regex(CommonPatterns.QuotedStringLiteral(), TokenIds.STRING_LITERAL)
            .Regex(CommonPatterns.CharacterLiteral(), TokenIds.CHAR_LITERAL)
            .Literal("(", TokenIds.OPEN_PARENTHESIS)
            .Literal(")", TokenIds.CLOSE_PARENTHESIS)
            .Literal("=", TokenIds.EQUAL)
            .Literal("==", TokenIds.EQUAL)
            .Literal(">", TokenIds.GREATER_THAN)
            .Literal(">=", TokenIds.GREATER_THAN_OR_EQUAL)
            .Literal("<", TokenIds.LESS_THAN)
            .Literal("<=", TokenIds.LESS_THAN_OR_EQUAL)
            .Literal("!=", TokenIds.NOT_EQUAL)
            .Ignore(CommonPatterns.Whitespace())
            .Ignore(CommonPatterns.NewLine());

        services.TryAddSingleton(serviceProvider => builder.Build());
        services.TryAddTransient<Parser>();

        return services;
    }
}
