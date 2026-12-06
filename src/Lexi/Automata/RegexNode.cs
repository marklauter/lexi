namespace Lexi.Automata;

// The regular subset of regex syntax that compiles to an automaton.
internal abstract record RegexNode;

internal sealed record SetNode(CharSet Set) : RegexNode;

internal sealed record ConcatNode(RegexNode[] Items) : RegexNode;

internal sealed record AlternationNode(RegexNode[] Branches) : RegexNode;

// Max is Unbounded for *, + and {n,}.
internal sealed record RepeatNode(RegexNode Item, int Min, int Max) : RegexNode
{
    public const int Unbounded = -1;
}
