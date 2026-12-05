using Lexi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Text.RegularExpressions;

namespace Math.Parsing;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddParser(this IServiceCollection services)
    {
        var builder = VocabularyBuilder
            .Create(RegexOptions.CultureInvariant)
            // Unsigned literals: CommonPatterns' numeric literals take a leading minus, which would lex "1-2" as
            // "1" and "-2". Here minus is always an operator, and the parser handles unary minus.
            .Regex(@"\d+", TokenIds.INTEGER_LITERAL)
            .Regex(@"\d+\.\d+", TokenIds.FLOATING_POINT_LITERAL)
            .Regex(@"\d+(?:\.\d+)?[eE][+\-]?\d+", TokenIds.SCIENTIFIC_NOTATION_LITERAL)
            .Literal("+", TokenIds.ADD)
            .Literal("-", TokenIds.SUBTRACT)
            .Literal("*", TokenIds.MULTIPLY)
            .Literal("/", TokenIds.DIVIDE)
            .Literal("%", TokenIds.MODULUS)
            .Literal("(", TokenIds.OPEN_PARENTHESIS)
            .Literal(")", TokenIds.CLOSE_PARENTHESIS)
            .Ignore(CommonPatterns.Whitespace())
            .Ignore(CommonPatterns.NewLine());

        services.TryAddSingleton(serviceProvider => builder.Build());
        services.TryAddTransient<Parser>();

        return services;
    }
}
