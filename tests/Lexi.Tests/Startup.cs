using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace Lexi.Tests;

[ExcludeFromCodeCoverage]
public sealed class Startup
{
    [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "xunit requires instance method")]
    public void ConfigureServices(IServiceCollection services) => services
        .TryAddTransient(serviceProvider =>
            VocabularyBuilder
                .Create(RegexOptions.CultureInvariant)
                .Regex(@"\G\-?\d+\.\d+", (uint)TestToken.FloatingPointLiteral)
                .Regex(@"\G\-?\d+", (uint)TestToken.IntegerLiteral)
                .Regex(@"\G\+", (uint)TestToken.AdditionOperator)
                .Regex(@"\G\-", (uint)TestToken.SubtractionOperator)
                .Regex(@"\G\*", (uint)TestToken.MultiplicationOperator)
                .Regex(@"\G/", (uint)TestToken.DivisionOperator)
                .Regex(@"\G%", (uint)TestToken.ModulusOperator)
                .Regex(@"\G<", (uint)TestToken.GreaterThanOperator)
                .Regex(@"\G<=", (uint)TestToken.GreaterThanOrEqualOperator)
                .Regex(CommonPatterns.QuotedStringLiteral(), (uint)TestToken.StringLiteral)
                .Ignore(CommonPatterns.Whitespace())
                .Ignore(CommonPatterns.NewLine())
                .Build());
}
