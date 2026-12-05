using System.Runtime.CompilerServices;

namespace Lexi;

/// <summary>
/// Lexes source into symbols. Each <see cref="NextMatch(Source)"/> returns a <see cref="MatchResult"/>; pass it back for the next.
/// </summary>
/// <param name="matchPatterns">Patterns that produce tokens.</param>
/// <param name="ignorePatterns">Patterns skipped between tokens.</param>
public sealed class Lexer(
    Pattern[] matchPatterns,
    Pattern[] ignorePatterns)
{
    private readonly Pattern[] matchPatterns = matchPatterns
        ?? throw new ArgumentNullException(nameof(matchPatterns));

    private readonly Pattern[] ignorePatterns = ignorePatterns
        ?? throw new ArgumentNullException(nameof(ignorePatterns));

    /// <summary>Returns the first match in <paramref name="source"/>.</summary>
    /// <param name="source">The source text.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public MatchResult NextMatch(string source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return NextMatch(new Source(source));
    }

    /// <summary>Returns the match after <paramref name="matchResult"/>.</summary>
    /// <param name="matchResult">The previous result.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public MatchResult NextMatch(MatchResult matchResult) => NextMatch(matchResult.Source);

    /// <summary>Returns the match at the source offset, after skipping ignored text.</summary>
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
        var offset = NextOffset(span, source.Offset);

        // Skipping ignore patterns can consume the rest of the source (trailing whitespace, comments).
        // Report that as end-of-source, not a NoMatch — otherwise a streaming consumer sees a phantom error token.
        if (offset >= span.Length)
        {
            return new(new Source(span, offset), new Symbol(offset, 0, Pattern.EndOfSource));
        }

        // Dragon book: perform all match tests, take the best (longest; ties to lowest pattern index).
        var best = new Symbol(offset, 0, Pattern.NoMatch);
        var bestIndex = int.MaxValue;
        var patterns = matchPatterns;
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

    private int NextOffset(ReadOnlySpan<char> span, int offset)
    {
        // Loop until a full pass advances nothing: a single pass can't skip interleaved runs of
        // different ignorables (e.g. whitespace then a comment then whitespace). Each match advances
        // by at least one char (Symbol.IsMatch requires Length > 0), so this always terminates.
        var patterns = ignorePatterns;
        bool advanced;
        do
        {
            advanced = false;
            foreach (var pattern in patterns)
            {
                var match = pattern.Match(span, offset);
                if (match.IsMatch)
                {
                    offset += match.Length;
                    advanced = true;
                }
            }
        }
        while (advanced);

        return offset;
    }
}
