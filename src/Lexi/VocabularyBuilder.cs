using System.Text.RegularExpressions;

namespace Lexi;

/// <summary>
/// Builds the match and ignore pattern sets for a <see cref="Lexer"/>.
/// </summary>
public sealed class VocabularyBuilder
{
    private readonly List<Pattern> matchPatterns = [];
    private readonly List<Pattern> ignorePatterns = [];

    // Ignored patterns never surface a symbol, so their token id is never read.
    private const uint IgnoredTokenId = 0;

    private readonly RegexOptions regexOptions;
    private readonly TimeSpan matchTimeout;

    private VocabularyBuilder(RegexOptions regexOptions, TimeSpan matchTimeout)
    {
        this.regexOptions = regexOptions;
        this.matchTimeout = matchTimeout;
    }

    /// <summary>
    /// Creates a <see cref="VocabularyBuilder"/> with the default options.
    /// </summary>
    public static VocabularyBuilder Create() => new(RegexOptions.None, System.Text.RegularExpressions.Regex.InfiniteMatchTimeout);

    /// <summary>
    /// Creates a <see cref="VocabularyBuilder"/> whose string patterns add <paramref name="regexOptions"/> to the default options.
    /// </summary>
    /// <param name="regexOptions">Added to the default options.</param>
    public static VocabularyBuilder Create(RegexOptions regexOptions) => new(regexOptions, System.Text.RegularExpressions.Regex.InfiniteMatchTimeout);

    /// <inheritdoc cref="Create(RegexOptions)"/>
    /// <param name="regexOptions">Added to the default options.</param>
    /// <param name="matchTimeout">Per match attempt, or <see cref="System.Text.RegularExpressions.Regex.InfiniteMatchTimeout"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="matchTimeout"/> is not a valid <see cref="System.Text.RegularExpressions.Regex"/> timeout.</exception>
    public static VocabularyBuilder Create(RegexOptions regexOptions, TimeSpan matchTimeout) =>
        matchTimeout == System.Text.RegularExpressions.Regex.InfiniteMatchTimeout || matchTimeout > TimeSpan.Zero && matchTimeout <= MaxMatchTimeout
            ? new(regexOptions, matchTimeout)
            : throw new ArgumentOutOfRangeException(nameof(matchTimeout), matchTimeout, "The match timeout must be positive and at most about 24 days, or Regex.InfiniteMatchTimeout.");

    // Regex's own upper bound for a match timeout.
    private static readonly TimeSpan MaxMatchTimeout = TimeSpan.FromMilliseconds(int.MaxValue - 1);

    /// <summary>
    /// Creates a <see cref="Lexer"/> from the patterns added so far.
    /// </summary>
    public Lexer Build() => new([.. matchPatterns], [.. ignorePatterns]);

    /// <summary>
    /// Adds a regular expression to the match list.
    /// </summary>
    /// <param name="pattern">The regular expression.</param>
    /// <param name="tokenId">Less than <see cref="Pattern.NoMatch"/>.</param>
    public VocabularyBuilder Regex(
        string pattern,
        uint tokenId)
    {
        matchPatterns.Add(Pattern.New(pattern, tokenId, regexOptions, matchTimeout));
        return this;
    }

    /// <summary>
    /// Adds a <see cref="System.Text.RegularExpressions.Regex"/> to the match list.
    /// </summary>
    /// <param name="regex">The regex.</param>
    /// <param name="tokenId">Less than <see cref="Pattern.NoMatch"/>.</param>
    /// <inheritdoc cref="Pattern.New(System.Text.RegularExpressions.Regex, uint)" path="/remarks"/>
    /// <inheritdoc cref="Pattern.New(System.Text.RegularExpressions.Regex, uint)" path="/exception"/>
    public VocabularyBuilder Regex(
        Regex regex,
        uint tokenId)
    {
        matchPatterns.Add(Pattern.New(regex, tokenId));
        return this;
    }

    /// <summary>
    /// Adds text to the match list, matched exactly without a regex.
    /// </summary>
    /// <param name="text">The text to match; not empty.</param>
    /// <param name="tokenId">Less than <see cref="Pattern.NoMatch"/>.</param>
    /// <remarks>Compares ordinally, ignoring case (<see cref="StringComparison.OrdinalIgnoreCase"/>) when the builder's options include <see cref="RegexOptions.IgnoreCase"/>. Other options do not apply.</remarks>
    public VocabularyBuilder Literal(
        string text,
        uint tokenId)
    {
        matchPatterns.Add(Pattern.Literal(text, tokenId, (regexOptions & RegexOptions.IgnoreCase) != 0));
        return this;
    }

    /// <inheritdoc cref="Regex(string, uint)"/>
    [Obsolete("Renamed to Regex.")]
    public VocabularyBuilder Match(
        string pattern,
        uint tokenId) =>
        Regex(pattern, tokenId);

    /// <inheritdoc cref="Regex(System.Text.RegularExpressions.Regex, uint)"/>
    [Obsolete("Renamed to Regex.")]
    public VocabularyBuilder Match(
        Regex regex,
        uint tokenId) =>
        Regex(regex, tokenId);

    /// <summary>
    /// Adds a set of patterns to the match list.
    /// </summary>
    /// <param name="patterns">The patterns.</param>
    public VocabularyBuilder Match(Pattern[] patterns)
    {
        matchPatterns.AddRange(patterns);
        return this;
    }

    /// <summary>
    /// Adds a regular expression to the ignore list.
    /// </summary>
    /// <param name="pattern">The regular expression.</param>
    /// <param name="tokenId">Unused.</param>
    [Obsolete("Ignored patterns never surface a token, so the token id is unused. Call Ignore without it.")]
    public VocabularyBuilder Ignore(
        string pattern,
        uint tokenId)
    {
        ignorePatterns.Add(Pattern.New(pattern, tokenId, regexOptions, matchTimeout));
        return this;
    }

    /// <summary>
    /// Adds a <see cref="System.Text.RegularExpressions.Regex"/> to the ignore list.
    /// </summary>
    /// <param name="regex">The regex.</param>
    /// <param name="tokenId">Unused.</param>
    /// <inheritdoc cref="Pattern.New(System.Text.RegularExpressions.Regex, uint)" path="/remarks"/>
    /// <inheritdoc cref="Pattern.New(System.Text.RegularExpressions.Regex, uint)" path="/exception"/>
    [Obsolete("Ignored patterns never surface a token, so the token id is unused. Call Ignore without it.")]
    public VocabularyBuilder Ignore(
        Regex regex,
        uint tokenId)
    {
        ignorePatterns.Add(Pattern.New(regex, tokenId));
        return this;
    }

    /// <summary>
    /// Adds a regular expression to the ignore list.
    /// </summary>
    /// <param name="pattern">The regular expression.</param>
    public VocabularyBuilder Ignore(string pattern)
    {
        ignorePatterns.Add(Pattern.New(pattern, IgnoredTokenId, regexOptions, matchTimeout));
        return this;
    }

    /// <summary>
    /// Adds a <see cref="System.Text.RegularExpressions.Regex"/> to the ignore list.
    /// </summary>
    /// <param name="regex">The regex.</param>
    /// <inheritdoc cref="Pattern.New(System.Text.RegularExpressions.Regex, uint)" path="/remarks"/>
    /// <inheritdoc cref="Pattern.New(System.Text.RegularExpressions.Regex, uint)" path="/exception"/>
    public VocabularyBuilder Ignore(Regex regex)
    {
        ignorePatterns.Add(Pattern.New(regex, IgnoredTokenId));
        return this;
    }

    /// <summary>
    /// Adds text to the ignore list, matched exactly without a regex.
    /// </summary>
    /// <param name="text">The text to skip; not empty.</param>
    /// <remarks>
    /// Compares as <see cref="Literal(string, uint)"/> does. Ignore patterns run before match patterns, so the text is
    /// skipped even at the start of a longer token; use a regex such as <c>Ignore(@"rem\b")</c> for a word.
    /// </remarks>
    public VocabularyBuilder IgnoreLiteral(string text)
    {
        ignorePatterns.Add(Pattern.Literal(text, IgnoredTokenId, (regexOptions & RegexOptions.IgnoreCase) != 0));
        return this;
    }

    /// <summary>
    /// Adds a set of patterns to the ignore list.
    /// </summary>
    /// <param name="patterns">The patterns.</param>
    public VocabularyBuilder Ignore(Pattern[] patterns)
    {
        ignorePatterns.AddRange(patterns);
        return this;
    }
}
