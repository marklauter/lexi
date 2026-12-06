namespace Lexi.Automata;

// A combined DFA for a pattern list: Thompson NFA per pattern under one start state, then subset construction.
// Characters map to equivalence classes, so the transition table has one column per class, not per character.
internal sealed class Dfa
{
    public const int DeadState = 0;
    public const int StartState = 1;

    // Subset construction can produce exponentially many states, as for [ab]*a[ab]{20}; past this, Build gives up.
    public const int MaxStates = 1 << 16;

    private Dfa(ushort[] classes, int classCount, int[] transitions, uint[] accepts)
    {
        Classes = classes;
        ClassCount = classCount;
        Transitions = transitions;
        Accepts = accepts;
    }

    // Character to class; class 0 holds the characters no pattern uses.
    public ushort[] Classes { get; }

    public int ClassCount { get; }

    // Row-major: Transitions[state * ClassCount + class].
    public int[] Transitions { get; }

    // Per state, the token id it accepts, or Pattern.NoMatch.
    public uint[] Accepts { get; }

    public static Dfa Build(IReadOnlyList<(RegexNode Syntax, uint TokenId)> patterns)
    {
        var nfa = new Nfa();
        foreach (var (syntax, tokenId) in patterns)
        {
            var start = nfa.AddState();
            nfa.AddEpsilon(Nfa.Start, start);
            nfa.Accept(nfa.Compile(syntax, start), tokenId);
        }

        var (classes, classCount, setClasses) = Partition(nfa.Sets);
        var (transitions, accepts) = Determinize(nfa, classCount, setClasses);
        return new(classes, classCount, transitions, accepts);
    }

    // Splits the code units into classes that every set either wholly contains or wholly excludes.
    private static (ushort[] Classes, int ClassCount, int[][] SetClasses) Partition(IReadOnlyList<CharSet> sets)
    {
        var bounds = new SortedSet<int> { 0, char.MaxValue + 1 };
        foreach (var set in sets)
        {
            for (var i = 0; i < set.RangeCount; ++i)
            {
                _ = bounds.Add(set.First(i));
                _ = bounds.Add(set.Last(i) + 1);
            }
        }

        var classes = new ushort[char.MaxValue + 1];
        var classIds = new Dictionary<string, int>(StringComparer.Ordinal) { [string.Empty] = 0 };
        var setClasses = new List<int>[sets.Count];
        for (var s = 0; s < sets.Count; ++s)
        {
            setClasses[s] = [];
        }

        var members = new List<int>();
        var points = bounds.ToArray();
        for (var p = 0; p < points.Length - 1; ++p)
        {
            members.Clear();
            for (var s = 0; s < sets.Count; ++s)
            {
                if (sets[s].Contains(points[p]))
                {
                    members.Add(s);
                }
            }

            var key = string.Join(',', members);
            if (!classIds.TryGetValue(key, out var classId))
            {
                classId = classIds.Count;
                classIds.Add(key, classId);
                foreach (var s in members)
                {
                    setClasses[s].Add(classId);
                }
            }

            Array.Fill(classes, (ushort)classId, points[p], points[p + 1] - points[p]);
        }

        return (classes, classIds.Count, [.. setClasses.Select(list => list.ToArray())]);
    }

    private static (int[] Transitions, uint[] Accepts) Determinize(Nfa nfa, int classCount, int[][] setClasses)
    {
        var ids = new Dictionary<string, int>(StringComparer.Ordinal);
        var states = new List<int[]>();
        var transitions = new List<int>();
        var accepts = new List<uint>();

        int Intern(int[] nfaStates)
        {
            var key = string.Join(',', nfaStates);
            if (!ids.TryGetValue(key, out var id))
            {
                id = states.Count < MaxStates
                    ? states.Count
                    : throw new NotSupportedException($"DfaLexer stops at {MaxStates} states; a pattern such as [ab]*a[ab]{{20}} needs exponentially many.");
                ids.Add(key, id);
                states.Add(nfaStates);
                transitions.AddRange(Enumerable.Repeat(DeadState, classCount));
                accepts.Add(nfa.AcceptOf(nfaStates));
            }

            return id;
        }

        _ = Intern([]);
        _ = Intern(nfa.Closure([Nfa.Start]));

        var buckets = new List<int>[classCount];
        var touched = new List<int>();
        for (var state = StartState; state < states.Count; ++state)
        {
            foreach (var nfaState in states[state])
            {
                var setId = nfa.SetOf(nfaState);
                if (setId < 0)
                {
                    continue;
                }

                foreach (var classId in setClasses[setId])
                {
                    if (buckets[classId] is not { } bucket)
                    {
                        bucket = [];
                        buckets[classId] = bucket;
                    }

                    if (bucket.Count == 0)
                    {
                        touched.Add(classId);
                    }

                    bucket.Add(nfa.TargetOf(nfaState));
                }
            }

            foreach (var classId in touched)
            {
                transitions[state * classCount + classId] = Intern(nfa.Closure(buckets[classId]));
                buckets[classId].Clear();
            }

            touched.Clear();
        }

        return ([.. transitions], [.. accepts]);
    }
}
