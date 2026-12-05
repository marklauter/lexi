using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Lexi;

/// <summary>
/// A pattern used by the lexer to find tokens in the source.
/// </summary>
/// <remarks>
/// Use <see cref="VocabularyBuilder"/> to build the lexer's vocabulary.
/// </remarks>
[DebuggerDisplay("{tokenId}, {regex}")]
public sealed class Pattern
{
    /// <summary>
    /// Reserved token id marking the end of the source. Equal to <c>1U &lt;&lt; 31</c>.
    /// </summary>
    public const uint EndOfSource = 1U << 31;

    /// <summary>
    /// Reserved token id marking a lexer error where no pattern matched. Equal to <c>1U &lt;&lt; 30</c>.
    /// </summary>
    public const uint NoMatch = 1U << 30;

    /// <summary>
    /// Creates a <see cref="Pattern"/> from a regular expression.
    /// </summary>
    /// <param name="pattern">The regular expression.</param>
    /// <param name="tokenId">Less than <see cref="NoMatch"/>.</param>
    public static Pattern New(string pattern, uint tokenId) =>
        new(pattern, tokenId);

    /// <inheritdoc cref="New(string, uint)"/>
    /// <param name="pattern">The regular expression.</param>
    /// <param name="tokenId">Less than <see cref="NoMatch"/>.</param>
    /// <param name="regexOptions">Added to the default options.</param>
    /// <exception cref="ArgumentException"><paramref name="regexOptions"/> includes <see cref="RegexOptions.RightToLeft"/>.</exception>
    public static Pattern New(string pattern, uint tokenId, RegexOptions regexOptions) =>
        (regexOptions & RegexOptions.RightToLeft) != 0
            ? throw new ArgumentException(RightToLeftMessage, nameof(regexOptions))
            : new(pattern, tokenId, regexOptions);

    /// <inheritdoc cref="New(string, uint, RegexOptions)"/>
    /// <param name="pattern">The regular expression.</param>
    /// <param name="tokenId">Less than <see cref="NoMatch"/>.</param>
    /// <param name="regexOptions">Added to the default options.</param>
    /// <param name="matchTimeout">Per match attempt, or <see cref="Regex.InfiniteMatchTimeout"/>.</param>
    public static Pattern New(string pattern, uint tokenId, RegexOptions regexOptions, TimeSpan matchTimeout) =>
        (regexOptions & RegexOptions.RightToLeft) != 0
            ? throw new ArgumentException(RightToLeftMessage, nameof(regexOptions))
            : new(pattern, tokenId, regexOptions, matchTimeout);

    /// <summary>
    /// Creates a <see cref="Pattern"/> from a <see cref="Regex"/>.
    /// </summary>
    /// <param name="regex">The regex.</param>
    /// <param name="tokenId">Less than <see cref="NoMatch"/>.</param>
    /// <remarks>Anchor with <c>\G</c>; an unanchored regex rescans the source.</remarks>
    /// <exception cref="ArgumentException">The regex uses <see cref="RegexOptions.RightToLeft"/>.</exception>
    public static Pattern New(Regex regex, uint tokenId) =>
        regex is { RightToLeft: true }
            ? throw new ArgumentException(RightToLeftMessage, nameof(regex))
            : new(regex, tokenId);

    private const string RightToLeftMessage =
        "RightToLeft is not supported: the lexer matches forward from its current offset.";

    internal const RegexOptions DefaultRegexOptions =
        RegexOptions.ExplicitCapture |
        RegexOptions.Compiled |
        RegexOptions.Singleline;

    private readonly Regex regex;
    private readonly uint tokenId;

    private Pattern(Regex regex, uint tokenId)
    {
        this.regex = regex ?? throw new ArgumentNullException(nameof(regex));
        this.tokenId = tokenId >= NoMatch
            ? throw new ArgumentOutOfRangeException(nameof(tokenId), tokenId, $"Reserved token id conflict. Values from {NoMatch} up are reserved.")
            : tokenId;
    }

    private Pattern(string pattern, uint tokenId, RegexOptions regexOptions)
        : this(pattern, tokenId, regexOptions, Regex.InfiniteMatchTimeout)
    { }

    private Pattern(string pattern, uint tokenId, RegexOptions regexOptions, TimeSpan matchTimeout)
        : this(new Regex(@$"\G(?:{pattern ?? throw new ArgumentNullException(nameof(pattern))})", DefaultRegexOptions | regexOptions, matchTimeout), tokenId)
    { }

    private Pattern(string pattern, uint tokenId)
        : this(pattern, tokenId, DefaultRegexOptions)
    { }

    internal Symbol Match(
        ReadOnlySpan<char> source,
        int offset)
    {
        // A \G-anchored regex yields a match at offset or none. A caller-supplied Regex may lack \G and find a
        // match further on; only a match that starts at offset counts. EnumerateMatches yields ValueMatch
        // structs and allocates no Match object — unlike regex.Match(source, offset).
        foreach (var match in regex.EnumerateMatches(source, offset))
        {
            if (match.Index == offset)
            {
                return new(match.Index, match.Length, tokenId);
            }

            break;
        }

        return new(offset, 0, tokenId | Pattern.NoMatch);
    }
}
