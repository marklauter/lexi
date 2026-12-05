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
            .Regex(nameof(TokenIds.FROM), TokenIds.FROM)
            .Regex(nameof(TokenIds.WHERE), TokenIds.WHERE)
            .Regex(nameof(TokenIds.SKIP), TokenIds.SKIP)
            .Regex(nameof(TokenIds.TAKE), TokenIds.TAKE)
            .Regex(nameof(TokenIds.CONTAINS), TokenIds.CONTAINS)
            .Regex("startswith|sw", TokenIds.STARTS_WITH)
            .Regex("endswith|ew", TokenIds.ENDS_WITH)
            .Regex(@"and|&&", TokenIds.LOGICAL_AND)
            .Regex(@"or|\|\|", TokenIds.LOGICAL_OR)
            // Keyword literals are registered before Identifier: they tie with the identifier pattern on length,
            // and the lexer breaks length ties by lowest pattern index, so a keyword literal must come first to
            // win. Without this, "true"/"false"/"null" lex as identifiers and never reach their literal arms.
            .Regex("null|NULL", TokenIds.NULL_LITERAL)
            .Regex(nameof(TokenIds.TRUE), TokenIds.TRUE)
            .Regex(nameof(TokenIds.FALSE), TokenIds.FALSE)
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
            .Ignore(CommonPatterns.Whitespace())
            .Ignore(CommonPatterns.NewLine());

        services.TryAddSingleton(serviceProvider => builder.Build());
        services.TryAddTransient<Parser>();

        return services;
    }
}
