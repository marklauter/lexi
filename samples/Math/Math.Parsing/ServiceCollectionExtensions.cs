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
            .Match("false", TokenIds.FALSE)
            .Match("true", TokenIds.TRUE)
            // Unsigned literals: CommonPatterns' numeric literals take a leading minus, which would lex "1-2" as
            // "1" and "-2". Here minus is always an operator, and the parser handles unary minus.
            .Match(@"\d+", TokenIds.INTEGER_LITERAL)
            .Match(@"\d+\.\d+", TokenIds.FLOATING_POINT_LITERAL)
            .Match(@"\d+(?:\.\d+)?[eE][+\-]?\d+", TokenIds.SCIENTIFIC_NOTATION_LITERAL)
            .Match(@"\+", TokenIds.ADD)
            .Match("-", TokenIds.SUBTRACT)
            .Match(@"\*", TokenIds.MULTIPLY)
            .Match("/", TokenIds.DIVIDE)
            .Match("%", TokenIds.MODULUS)
            .Match(@"\(", TokenIds.OPEN_PARENTHESIS)
            .Match(@"\)", TokenIds.CLOSE_PARENTHESIS)
            .Ignore(CommonPatterns.Whitespace(), TokenIds.WHITE_SPACE)
            .Ignore(CommonPatterns.NewLine(), TokenIds.WHITE_SPACE);

        services.TryAddSingleton(serviceProvider => builder.Build());
        services.TryAddTransient<Parser>();

        return services;
    }
}
