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
    /// Creates a new <see cref="VocabularyBuilder"/> with <see cref="RegexOptions.None"/>.
    /// </summary>
    /// <returns>A new <see cref="VocabularyBuilder"/>.</returns>
    /// <seealso cref="RegexOptions"/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VocabularyBuilder Create() => new(RegexOptions.None, Regex.InfiniteMatchTimeout);

    /// <summary>
    /// Creates a new <see cref="VocabularyBuilder"/> with the specified <see cref="RegexOptions"/>.
    /// </summary>
    /// <param name="regexOptions">The default <see cref="RegexOptions"/> the builder uses to create <see cref="Regex"/> patterns from strings.</param>
    /// <returns>A new <see cref="VocabularyBuilder"/>.</returns>
    /// <remarks>
    /// RegexOptions may be overridden in calls to Match and Ignore.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static VocabularyBuilder Create(RegexOptions regexOptions) => new(regexOptions, Regex.InfiniteMatchTimeout);

    /// <summary>
    /// Creates a new <see cref="VocabularyBuilder"/> with the specified <see cref="RegexOptions"/> and match timeout.
    /// </summary>
    /// <param name="regexOptions">The default <see cref="RegexOptions"/> the builder uses to create <see cref="Regex"/> patterns from strings.</param>
    /// <param name="matchTimeout">How long one match attempt of a pattern built from a string may run, or <see cref="Regex.InfiniteMatchTimeout"/>.</param>
    /// <returns>A new <see cref="VocabularyBuilder"/>.</returns>
    /// <remarks>
    /// The timeout bounds a string pattern that backtracks catastrophically; when an attempt runs over it, the lexer's
    /// <c>NextMatch</c> throws <see cref="RegexMatchTimeoutException"/>. A <see cref="Regex"/> passed to Match or
    /// Ignore keeps its own timeout.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="matchTimeout"/> is zero, negative, or longer than <see cref="Regex"/> allows, and not <see cref="Regex.InfiniteMatchTimeout"/>.</exception>
    public static VocabularyBuilder Create(RegexOptions regexOptions, TimeSpan matchTimeout) =>
        matchTimeout == Regex.InfiniteMatchTimeout || matchTimeout > TimeSpan.Zero && matchTimeout <= MaxMatchTimeout
            ? new(regexOptions, matchTimeout)
            : throw new ArgumentOutOfRangeException(nameof(matchTimeout), matchTimeout, "The match timeout must be positive and at most about 24 days, or Regex.InfiniteMatchTimeout.");

    // Regex's own upper bound for a match timeout.
    private static readonly TimeSpan MaxMatchTimeout = TimeSpan.FromMilliseconds(int.MaxValue - 1);

    /// <summary>
    /// Creates a new <see cref="Lexer"/> from the match and ignore patterns collected by the builder.
    /// </summary>
    /// <returns>A new <see cref="Lexer"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Lexer Build() => new([.. matchPatterns], [.. ignorePatterns]);

    /// <summary>
    /// Adds a pattern to the match list.
    /// </summary>
    /// <param name="pattern">The regular expression string from which to build a <see cref="Regex"/> to add to the match list.</param>
    /// <param name="tokenId">The token identifier for the pattern. Must be less than <see cref="Pattern.NoMatch"/>.</param>
    /// <returns>The same <see cref="VocabularyBuilder"/> instance for chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public VocabularyBuilder Match(
        string pattern,
        uint tokenId)
    {
        matchPatterns.Add(Pattern.New(pattern, tokenId, regexOptions, matchTimeout));
        return this;
    }

    /// <summary>
    /// Adds a pattern to the match list.
    /// </summary>
    /// <param name="regex">The <see cref="Regex"/> to add to the match list.</param>
    /// <param name="tokenId">The token identifier for the pattern. Must be less than <see cref="Pattern.NoMatch"/>.</param>
    /// <returns>The same <see cref="VocabularyBuilder"/> instance for chaining.</returns>
    /// <remarks>
    /// Only a match that starts at the lexer's current offset counts. A regex that begins with <c>\G</c> stops
    /// looking at that offset; one without it is still correct, but every failed match scans the rest of the
    /// source. <see cref="RegexOptions.NonBacktracking"/> does not support <c>\G</c>.
    /// </remarks>
    /// <exception cref="ArgumentException">The regex uses <see cref="RegexOptions.RightToLeft"/>.</exception>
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
    /// <param name="patterns">A prebuilt <see cref="Pattern"/> set to append to the match list.</param>
    /// <returns>The same <see cref="VocabularyBuilder"/> instance for chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public VocabularyBuilder Match(Pattern[] patterns)
    {
        matchPatterns.AddRange(patterns);
        return this;
    }

    /// <summary>
    /// Adds a pattern to the ignore list.
    /// </summary>
    /// <param name="pattern">The regular expression string from which to build a <see cref="Regex"/> to add to the ignore list.</param>
    /// <param name="tokenId">The token identifier for the pattern. Must be less than <see cref="Pattern.NoMatch"/>.</param>
    /// <returns>The same <see cref="VocabularyBuilder"/> instance for chaining.</returns>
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
    /// Adds a pattern to the ignore list.
    /// </summary>
    /// <param name="regex">The <see cref="Regex"/> to add to the ignore list.</param>
    /// <param name="tokenId">The token identifier for the pattern. Must be less than <see cref="Pattern.NoMatch"/>.</param>
    /// <returns>The same <see cref="VocabularyBuilder"/> instance for chaining.</returns>
    /// <remarks>
    /// Only a match that starts at the lexer's current offset counts. A regex that begins with <c>\G</c> stops
    /// looking at that offset; one without it is still correct, but every failed match scans the rest of the
    /// source. <see cref="RegexOptions.NonBacktracking"/> does not support <c>\G</c>.
    /// </remarks>
    /// <exception cref="ArgumentException">The regex uses <see cref="RegexOptions.RightToLeft"/>.</exception>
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
    /// Adds a pattern to the ignore list.
    /// </summary>
    /// <param name="pattern">The regular expression string from which to build a <see cref="Regex"/> to add to the ignore list.</param>
    /// <returns>The same <see cref="VocabularyBuilder"/> instance for chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public VocabularyBuilder Ignore(string pattern)
    {
        ignorePatterns.Add(Pattern.New(pattern, IgnoredTokenId, regexOptions, matchTimeout));
        return this;
    }

    /// <summary>
    /// Adds a pattern to the ignore list.
    /// </summary>
    /// <param name="regex">The <see cref="Regex"/> to add to the ignore list.</param>
    /// <returns>The same <see cref="VocabularyBuilder"/> instance for chaining.</returns>
    /// <remarks>
    /// Only a match that starts at the lexer's current offset counts. A regex that begins with <c>\G</c> stops
    /// looking at that offset; one without it is still correct, but every failed match scans the rest of the
    /// source. <see cref="RegexOptions.NonBacktracking"/> does not support <c>\G</c>.
    /// </remarks>
    /// <exception cref="ArgumentException">The regex uses <see cref="RegexOptions.RightToLeft"/>.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public VocabularyBuilder Ignore(Regex regex)
    {
        ignorePatterns.Add(Pattern.New(regex, IgnoredTokenId));
        return this;
    }

    /// <summary>
    /// Adds a set of patterns to the ignore list.
    /// </summary>
    /// <param name="patterns">A prebuilt <see cref="Pattern"/> set to append to the ignore list.</param>
    /// <returns>The same <see cref="VocabularyBuilder"/> instance for chaining.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public VocabularyBuilder Ignore(Pattern[] patterns)
    {
        ignorePatterns.AddRange(patterns);
        return this;
    }
}
