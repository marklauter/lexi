namespace Lexi.Automata;

// Thompson NFA. Each state has epsilon edges and at most one character-set edge.
internal sealed class Nfa
{
    public const int Start = 0;

    private const int None = -1;

    private readonly List<List<int>> epsilons = [];
    private readonly List<int> setOf = [];
    private readonly List<int> targetOf = [];

    // Per state, the index of the pattern it accepts (lower wins a tie), or None.
    private readonly List<int> acceptRank = [];
    private readonly List<uint> tokenIds = [];

    private readonly List<CharSet> sets = [];
    private readonly Dictionary<string, int> setIds = new(StringComparer.Ordinal);

    public Nfa() => _ = AddState();

    public IReadOnlyList<CharSet> Sets => sets;

    public int AddState()
    {
        epsilons.Add([]);
        setOf.Add(None);
        targetOf.Add(None);
        acceptRank.Add(None);
        return setOf.Count - 1;
    }

    public void AddEpsilon(int from, int to) => epsilons[from].Add(to);

    public void Accept(int state, uint tokenId)
    {
        acceptRank[state] = tokenIds.Count;
        tokenIds.Add(tokenId);
    }

    public int SetOf(int state) => setOf[state];

    public int TargetOf(int state) => targetOf[state];

    // The token of the lowest-ranked accepting state among nfaStates, or Pattern.NoMatch.
    public uint AcceptOf(int[] nfaStates)
    {
        var best = int.MaxValue;
        foreach (var state in nfaStates)
        {
            var rank = acceptRank[state];
            if (rank != None && rank < best)
            {
                best = rank;
            }
        }

        return best == int.MaxValue ? Pattern.NoMatch : tokenIds[best];
    }

    // Sorted epsilon closure.
    public int[] Closure(IEnumerable<int> states)
    {
        var seen = new HashSet<int>();
        var stack = new Stack<int>();
        foreach (var state in states)
        {
            if (seen.Add(state))
            {
                stack.Push(state);
            }
        }

        while (stack.TryPop(out var state))
        {
            foreach (var next in epsilons[state])
            {
                if (seen.Add(next))
                {
                    stack.Push(next);
                }
            }
        }

        var result = seen.ToArray();
        Array.Sort(result);
        return result;
    }

    // Adds node's fragment starting at from; returns its end state, which has no character edge yet.
    public int Compile(RegexNode node, int from)
    {
        switch (node)
        {
            case SetNode set:
                var to = AddState();
                setOf[from] = SetId(set.Set);
                targetOf[from] = to;
                return to;

            case ConcatNode concat:
                foreach (var item in concat.Items)
                {
                    from = Compile(item, from);
                }

                return from;

            case AlternationNode alternation:
                var end = AddState();
                foreach (var branch in alternation.Branches)
                {
                    var start = AddState();
                    AddEpsilon(from, start);
                    AddEpsilon(Compile(branch, start), end);
                }

                return end;

            default:
                var repeat = (RepeatNode)node;
                for (var i = 0; i < repeat.Min; ++i)
                {
                    from = Compile(repeat.Item, from);
                }

                if (repeat.Max == RepeatNode.Unbounded)
                {
                    var loop = AddState();
                    AddEpsilon(from, loop);
                    AddEpsilon(Compile(repeat.Item, loop), loop);
                    from = loop;
                }

                var exit = AddState();
                AddEpsilon(from, exit);
                for (var i = repeat.Min; i < repeat.Max; ++i)
                {
                    from = Compile(repeat.Item, from);
                    AddEpsilon(from, exit);
                }

                return exit;
        }
    }

    private int SetId(CharSet set)
    {
        var key = set.Key();
        if (!setIds.TryGetValue(key, out var id))
        {
            id = sets.Count;
            sets.Add(set);
            setIds.Add(key, id);
        }

        return id;
    }
}
