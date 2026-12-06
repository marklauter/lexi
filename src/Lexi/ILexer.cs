namespace Lexi;

/// <summary>Lexes source into symbols, one <see cref="MatchResult"/> at a time.</summary>
public interface ILexer
{
    /// <summary>Returns the first match in <paramref name="source"/>.</summary>
    /// <param name="source">The source text.</param>
    MatchResult NextMatch(string source);

    /// <summary>Returns the match after <paramref name="matchResult"/>.</summary>
    /// <param name="matchResult">The previous result.</param>
    MatchResult NextMatch(MatchResult matchResult);

    /// <summary>Returns the match at the source offset.</summary>
    /// <param name="source">The source.</param>
    /// <remarks>
    /// The longest match wins; ties go to the first registered pattern. With no match, the symbol is
    /// <see cref="Pattern.NoMatch"/> over the offending character, and the returned source stays on it. At the end,
    /// the symbol is <see cref="Pattern.EndOfSource"/>.
    /// </remarks>
    MatchResult NextMatch(Source source);
}
