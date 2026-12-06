namespace Lexi;

/// <summary>
/// Lexes source into symbols. Each <see cref="NextMatch(Source)"/> returns a <see cref="MatchResult"/>; pass it back for the next.
/// </summary>
/// <param name="patterns">Patterns that produce tokens.</param>
/// <remarks>Every match surfaces as a symbol, whitespace and comments included; the caller decides which to skip.</remarks>
public sealed class Lexer(Pattern[] patterns) : ILexer
{
    private readonly Pattern[] patterns = patterns
        ?? throw new ArgumentNullException(nameof(patterns));

    /// <summary>Returns the first match in <paramref name="source"/>.</summary>
    /// <param name="source">The source text.</param>
    public MatchResult NextMatch(string source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return NextMatch(new Source(source));
    }

    /// <summary>Returns the match after <paramref name="matchResult"/>.</summary>
    /// <param name="matchResult">The previous result.</param>
    public MatchResult NextMatch(MatchResult matchResult) => NextMatch(matchResult.Source);

    /// <summary>Returns the match at the source offset.</summary>
    /// <param name="source">The source.</param>
    /// <remarks>
    /// The longest match wins; ties go to the first registered pattern. With no match, the symbol is
    /// <see cref="Pattern.NoMatch"/> over the offending character, and the returned source stays on it. At the end,
    /// the symbol is <see cref="Pattern.EndOfSource"/>.
    /// </remarks>
    public MatchResult NextMatch(Source source)
    {
        if (source.IsEndOfSource)
        {
            return new(source, new Symbol(source.Offset, 0, Pattern.EndOfSource));
        }

        var span = source.Span;
        var offset = source.Offset;

        // Dragon book: perform all match tests, take the best (longest; ties to lowest pattern index).
        var best = new Symbol(offset, 0, Pattern.NoMatch);
        var bestIndex = int.MaxValue;
        var patterns = this.patterns;
        for (var i = 0; i < patterns.Length; ++i)
        {
            var candidate = patterns[i].Match(span, offset);
            if (!candidate.IsMatch)
            {
                continue;
            }

            if (!best.IsMatch
                || candidate.Length > best.Length
                || candidate.Length == best.Length && i < bestIndex)
            {
                best = candidate;
                bestIndex = i;
            }
        }

        // On failure, span the single offending character (offset < span.Length is guaranteed by the
        // end-of-source check above) so the caller can read the character that broke the lex. The offset
        // itself does not advance; recovery is the caller's choice.
        return best.IsMatch
            ? new(new Source(span, offset + best.Length), best)
            : new(new Source(span, offset), new Symbol(offset, 1, Pattern.NoMatch));
    }
}
