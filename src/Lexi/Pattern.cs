using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Lexi;

/// <summary>A regex or literal and the token id it produces. Build a vocabulary with <see cref="VocabularyBuilder"/>.</summary>
public abstract class Pattern
{
    /// <summary>Reserved token id for end of source.</summary>
    public const uint EndOfSource = 1U << 31;

    /// <summary>Reserved token id for a lexer error.</summary>
    public const uint NoMatch = 1U << 30;

    /// <summary>
    /// Creates a <see cref="Pattern"/> from a regular expression.
    /// </summary>
    /// <param name="pattern">The regular expression.</param>
    /// <param name="tokenId">Less than <see cref="NoMatch"/>.</param>
    public static Pattern New(string pattern, uint tokenId) =>
        New(pattern, tokenId, RegexOptions.None);

    /// <inheritdoc cref="New(string, uint)"/>
    /// <param name="pattern">The regular expression.</param>
    /// <param name="tokenId">Less than <see cref="NoMatch"/>.</param>
    /// <param name="regexOptions">Added to the default options.</param>
    /// <exception cref="ArgumentException"><paramref name="regexOptions"/> includes <see cref="RegexOptions.RightToLeft"/>.</exception>
    public static Pattern New(string pattern, uint tokenId, RegexOptions regexOptions) =>
        (regexOptions & RegexOptions.RightToLeft) != 0
            ? throw new ArgumentException(RightToLeftMessage, nameof(regexOptions))
            : new RegexPattern(Anchor(pattern, regexOptions, Regex.InfiniteMatchTimeout), tokenId);

    /// <inheritdoc cref="New(string, uint, RegexOptions)"/>
    /// <param name="pattern">The regular expression.</param>
    /// <param name="tokenId">Less than <see cref="NoMatch"/>.</param>
    /// <param name="regexOptions">Added to the default options.</param>
    /// <param name="matchTimeout">Per match attempt, or <see cref="Regex.InfiniteMatchTimeout"/>.</param>
    public static Pattern New(string pattern, uint tokenId, RegexOptions regexOptions, TimeSpan matchTimeout) =>
        (regexOptions & RegexOptions.RightToLeft) != 0
            ? throw new ArgumentException(RightToLeftMessage, nameof(regexOptions))
            : new RegexPattern(Anchor(pattern, regexOptions, matchTimeout), tokenId);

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
            : new RegexPattern(regex, tokenId);

    /// <summary>
    /// Creates a <see cref="Pattern"/> that matches <paramref name="text"/> exactly, without a regex.
    /// </summary>
    /// <param name="text">The text to match; not empty.</param>
    /// <param name="tokenId">Less than <see cref="NoMatch"/>.</param>
    public static Pattern Literal(string text, uint tokenId) =>
        new LiteralPattern(text, tokenId, ignoreCase: false);

    /// <inheritdoc cref="Literal(string, uint)"/>
    /// <param name="text">The text to match; not empty.</param>
    /// <param name="tokenId">Less than <see cref="NoMatch"/>.</param>
    /// <param name="ignoreCase">Compare with <see cref="StringComparison.OrdinalIgnoreCase"/>.</param>
    public static Pattern Literal(string text, uint tokenId, bool ignoreCase) =>
        new LiteralPattern(text, tokenId, ignoreCase);

    private const string RightToLeftMessage =
        "RightToLeft is not supported: the lexer matches forward from its current offset.";

    internal const RegexOptions DefaultRegexOptions =
        RegexOptions.ExplicitCapture |
        RegexOptions.Compiled |
        RegexOptions.Singleline;

    private protected readonly uint tokenId;

    private protected Pattern(uint tokenId) =>
        this.tokenId = tokenId >= NoMatch
            ? throw new ArgumentOutOfRangeException(nameof(tokenId), tokenId, $"Reserved token id conflict. Values from {NoMatch} up are reserved.")
            : tokenId;

    private static Regex Anchor(string pattern, RegexOptions regexOptions, TimeSpan matchTimeout) =>
        new(@$"\G(?:{pattern ?? throw new ArgumentNullException(nameof(pattern))})", DefaultRegexOptions | regexOptions, matchTimeout);

    internal abstract Symbol Match(
        ReadOnlySpan<char> source,
        int offset);

    [DebuggerDisplay("{tokenId}, {regex}")]
    private sealed class RegexPattern(Regex regex, uint tokenId) : Pattern(tokenId)
    {
        private readonly Regex regex = regex ?? throw new ArgumentNullException(nameof(regex));

        internal override Symbol Match(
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

            return new(offset, 0, tokenId | NoMatch);
        }
    }

    [DebuggerDisplay("{tokenId}, {text}")]
    private sealed class LiteralPattern : Pattern
    {
        private readonly string text;
        private readonly StringComparison comparison;

        public LiteralPattern(string text, uint tokenId, bool ignoreCase)
            : base(tokenId)
        {
            ArgumentException.ThrowIfNullOrEmpty(text);
            this.text = text;
            comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        }

        // Ordinal comparisons compare UTF-16 units one to one, so a match is text.Length long.
        internal override Symbol Match(
            ReadOnlySpan<char> source,
            int offset) =>
            source[offset..].StartsWith(text, comparison)
                ? new(offset, text.Length, tokenId)
                : new(offset, 0, tokenId | NoMatch);
    }
}
