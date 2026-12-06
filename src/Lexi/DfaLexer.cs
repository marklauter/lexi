using Lexi.Automata;

namespace Lexi;

/// <summary>
/// Lexes source with one state machine compiled from every pattern, so the cost of a token follows its length, not
/// the number of patterns.
/// </summary>
/// <remarks>
/// Patterns must be literals or regex strings in the regular subset: characters, escapes, classes, <c>.</c>,
/// <c>|</c>, groups and greedy quantifiers. Anchors, lookaround, backreferences, lazy quantifiers and
/// <see cref="System.Text.RegularExpressions.Regex"/> objects throw <see cref="NotSupportedException"/>. Within one
/// pattern the longest match wins, where a backtracking regex takes the first alternative that matches. Ignoring
/// case follows invariant ordinal rules, not the current culture. A vocabulary that needs more than 65,536 states
/// throws <see cref="NotSupportedException"/>.
/// </remarks>
public sealed class DfaLexer : ILexer
{
    private readonly ushort[] classes;
    private readonly int classCount;
    private readonly int[] transitions;
    private readonly uint[] accepts;
    private readonly int start;

    /// <summary>Compiles <paramref name="patterns"/> into a state machine.</summary>
    /// <param name="patterns">Patterns that produce tokens.</param>
    /// <exception cref="NotSupportedException">A pattern is outside the regular subset.</exception>
    public DfaLexer(Pattern[] patterns)
    {
        ArgumentNullException.ThrowIfNull(patterns);

        var dfa = Dfa.Build([.. patterns.Select(pattern => (pattern.Syntax(), pattern.Token))]);
        classes = dfa.Classes;
        classCount = dfa.ClassCount;
        transitions = dfa.Transitions;
        accepts = dfa.Accepts;
        start = dfa.Start;
    }

    /// <inheritdoc/>
    public MatchResult NextMatch(string source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return NextMatch(new Source(source));
    }

    /// <inheritdoc/>
    public MatchResult NextMatch(MatchResult matchResult) => NextMatch(matchResult.Source);

    /// <inheritdoc/>
    public MatchResult NextMatch(Source source)
    {
        if (source.IsEndOfSource)
        {
            return new(source, new Symbol(source.Offset, 0, Pattern.EndOfSource));
        }

        var span = source.Span;
        var offset = source.Offset;
        var classes = this.classes;
        var classCount = this.classCount;
        var transitions = this.transitions;
        var accepts = this.accepts;

        // Run until the machine dies, remembering the last accepting position.
        var state = start;
        var tokenId = Pattern.NoMatch;
        var end = offset;
        for (var i = offset; i < span.Length; ++i)
        {
            state = transitions[state * classCount + classes[span[i]]];
            if (state == Dfa.DeadState)
            {
                break;
            }

            if (accepts[state] != Pattern.NoMatch)
            {
                tokenId = accepts[state];
                end = i + 1;
            }
        }

        return end > offset
            ? new(new Source(span, end), new Symbol(offset, end - offset, tokenId))
            : new(new Source(span, offset), new Symbol(offset, 1, Pattern.NoMatch));
    }
}
