using System.Runtime.CompilerServices;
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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private VocabularyBuilder(RegexOptions regexOptions, TimeSpan matchTimeout)
    {
        this.regexOptions = regexOptions;
        this.matchTimeout = matchTimeout;
    }

    /// <summary>
    /// Creates a <see cref="VocabularyBuilder"/> with the default options.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VocabularyBuilder Create() => new(RegexOptions.None, Regex.InfiniteMatchTimeout);

    /// <summary>
    /// Creates a <see cref="VocabularyBuilder"/> whose string patterns add <paramref name="regexOptions"/> to the default options.
    /// </summary>
    /// <param name="regexOptions">Added to the default options.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VocabularyBuilder Create(RegexOptions regexOptions) => new(regexOptions, Regex.InfiniteMatchTimeout);

    /// <inheritdoc cref="Create(RegexOptions)"/>
    /// <param name="regexOptions">Added to the default options.</param>
    /// <param name="matchTimeout">Per match attempt, or <see cref="Regex.InfiniteMatchTimeout"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="matchTimeout"/> is not a valid <see cref="Regex"/> timeout.</exception>
    public static VocabularyBuilder Create(RegexOptions regexOptions, TimeSpan matchTimeout) =>
        matchTimeout == Regex.InfiniteMatchTimeout || matchTimeout > TimeSpan.Zero && matchTimeout <= MaxMatchTimeout
            ? new(regexOptions, matchTimeout)
            : throw new ArgumentOutOfRangeException(nameof(matchTimeout), matchTimeout, "The match timeout must be positive and at most about 24 days, or Regex.InfiniteMatchTimeout.");

    // Regex's own upper bound for a match timeout.
    private static readonly TimeSpan MaxMatchTimeout = TimeSpan.FromMilliseconds(int.MaxValue - 1);

    /// <summary>
    /// Creates a <see cref="Lexer"/> from the patterns added so far.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Lexer Build() => new([.. matchPatterns], [.. ignorePatterns]);

    /// <summary>
    /// Adds a regular expression to the match list.
    /// </summary>
    /// <param name="pattern">The regular expression.</param>
    /// <param name="tokenId">Less than <see cref="Pattern.NoMatch"/>.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public VocabularyBuilder Match(
        string pattern,
        uint tokenId)
    {
        matchPatterns.Add(Pattern.New(pattern, tokenId, regexOptions, matchTimeout));
        return this;
    }

    /// <summary>
    /// Adds a <see cref="Regex"/> to the match list.
    /// </summary>
    /// <param name="regex">The regex.</param>
    /// <param name="tokenId">Less than <see cref="Pattern.NoMatch"/>.</param>
    /// <inheritdoc cref="Pattern.New(Regex, uint)" path="/remarks"/>
    /// <inheritdoc cref="Pattern.New(Regex, uint)" path="/exception"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public VocabularyBuilder Match(
        Regex regex,
        uint tokenId)
    {
        matchPatterns.Add(Pattern.New(regex, tokenId));
        return this;
    }

    /// <summary>
    /// Adds a set of patterns to the match list.
    /// </summary>
    /// <param name="patterns">The patterns.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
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
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public VocabularyBuilder Ignore(
        string pattern,
        uint tokenId)
    {
        ignorePatterns.Add(Pattern.New(pattern, tokenId, regexOptions, matchTimeout));
        return this;
    }

    /// <summary>
    /// Adds a <see cref="Regex"/> to the ignore list.
    /// </summary>
    /// <param name="regex">The regex.</param>
    /// <param name="tokenId">Unused.</param>
    /// <inheritdoc cref="Pattern.New(Regex, uint)" path="/remarks"/>
    /// <inheritdoc cref="Pattern.New(Regex, uint)" path="/exception"/>
    [Obsolete("Ignored patterns never surface a token, so the token id is unused. Call Ignore without it.")]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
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
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public VocabularyBuilder Ignore(string pattern)
    {
        ignorePatterns.Add(Pattern.New(pattern, IgnoredTokenId, regexOptions, matchTimeout));
        return this;
    }

    /// <summary>
    /// Adds a <see cref="Regex"/> to the ignore list.
    /// </summary>
    /// <param name="regex">The regex.</param>
    /// <inheritdoc cref="Pattern.New(Regex, uint)" path="/remarks"/>
    /// <inheritdoc cref="Pattern.New(Regex, uint)" path="/exception"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public VocabularyBuilder Ignore(Regex regex)
    {
        ignorePatterns.Add(Pattern.New(regex, IgnoredTokenId));
        return this;
    }

    /// <summary>
    /// Adds a set of patterns to the ignore list.
    /// </summary>
    /// <param name="patterns">The patterns.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public VocabularyBuilder Ignore(Pattern[] patterns)
    {
        ignorePatterns.AddRange(patterns);
        return this;
    }
}
