using System.Text.RegularExpressions;

namespace Lexi;

/// <summary>
/// Common <see cref="Regex"/> patterns.
/// </summary>
public static partial class CommonPatterns
{
    private const RegexOptions PatternOptions =
        RegexOptions.ExplicitCapture |
        RegexOptions.Compiled |
        RegexOptions.Singleline |
        RegexOptions.CultureInvariant;

    /// <summary>Matches one line break: CR-LF, CR, or LF.</summary>
    [GeneratedRegex(@"\G(\r\n|[\r\n])", PatternOptions)]
    public static partial Regex NewLine();

    /// <summary>Matches one or more whitespace characters.</summary>
    [GeneratedRegex(@"\G\s+", PatternOptions)]
    public static partial Regex Whitespace();

    /// <summary>Matches an integer with an optional leading minus.</summary>
    /// <remarks>The minus binds to the number, so <c>1-2</c> lexes as two numbers; where minus is an operator, match unsigned numbers.</remarks>
    [GeneratedRegex(@"\G\-?\d+", PatternOptions)]
    public static partial Regex IntegerLiteral();

    /// <summary>Matches a decimal number with an optional leading minus, such as <c>-1.5</c>.</summary>
    /// <inheritdoc cref="IntegerLiteral" path="/remarks"/>
    [GeneratedRegex(@"\G\-?\d+\.\d+", PatternOptions)]
    public static partial Regex FloatingPointLiteral();

    /// <summary>Matches scientific notation with an optional leading minus, such as <c>-1.5e-3</c>.</summary>
    /// <inheritdoc cref="IntegerLiteral" path="/remarks"/>
    [GeneratedRegex(@"\G\-?\d+(?:\.\d+)?[eE][+\-]?\d+", PatternOptions)]
    public static partial Regex ScientificNotationLiteral();

    /// <summary>Matches a double-quoted string with backslash escapes; a line break must be escaped.</summary>
    [GeneratedRegex(@"\G""(?:[^""\\\n\r]|\\.)*""", PatternOptions)]
    public static partial Regex QuotedStringLiteral();

    /// <summary>Matches a single-quoted character: one UTF-16 code unit, an escape such as <c>\n</c>, or <c>\uXXXX</c>.</summary>
    [GeneratedRegex(@"\G'(?:[^'\\]|\\[btnrf'""\\]|\\u[0-9A-Fa-f]{4})'", PatternOptions)]
    public static partial Regex CharacterLiteral();

    /// <summary>Matches an ASCII letter or underscore followed by zero or more word characters.</summary>
    [GeneratedRegex(@"\G[a-zA-Z_]\w*", PatternOptions)]
    public static partial Regex Identifier();
}
