namespace Lexi.Automata;

// A combined DFA for a pattern list: Thompson NFA per pattern under one start state, subset construction, then
// minimization.
// Characters map to equivalence classes, so the transition table has one column per class, not per character.
internal sealed class Dfa
{
    public const int DeadState = 0;

    // Subset construction can produce exponentially many states, as for [ab]*a[ab]{20}; past this, Build gives up,
    // before minimization.
    public const int MaxStates = 1 << 16;

    // Subset construction interns the empty set first and the start closure second.
    private const int SubsetStart = 1;

    private Dfa(ushort[] classes, int classCount, int[] transitions, uint[] accepts, int start)
    {
        Start = start;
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

    // The start state; the dead state when no pattern matches anything.
    public int Start { get; }

    public static Dfa Build(IReadOnlyList<(RegexNode Syntax, uint TokenId)> patterns)
    {
        var nfa = new Nfa();
        foreach (var (syntax, tokenId) in patterns)
        {
            var patternStart = nfa.AddState();
            nfa.AddEpsilon(Nfa.Start, patternStart);
            nfa.Accept(nfa.Compile(syntax, patternStart), tokenId);
        }

        var (classes, classCount, setClasses) = Partition(nfa.Sets);
        var (transitions, accepts) = Determinize(nfa, classCount, setClasses);
        var (minimalTransitions, minimalAccepts, start) = Minimize(transitions, accepts, classCount);
        return new(classes, classCount, minimalTransitions, minimalAccepts, start);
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
                    : throw new NotSupportedException($"DfaLexer stops subset construction at {MaxStates} states; a pattern such as [ab]*a[ab]{{20}} needs exponentially many.");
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
        for (var state = SubsetStart; state < states.Count; ++state)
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

    // Hopcroft's algorithm: blocks start grouped by the token their states accept, and a splitter block splits every
    // block whose states disagree on whether a class leads into the splitter. After a split only the smaller half
    // needs to split others, which bounds the work at O(n k log n). The dead state's block is renumbered to 0.
    private static (int[] Transitions, uint[] Accepts, int Start) Minimize(int[] transitions, uint[] accepts, int classCount)
    {
        var stateCount = accepts.Length;
        var partition = new BlockPartition(accepts);
        var predecessors = Predecessors(transitions, stateCount, classCount, out var offsets);

        var worklist = new Stack<int>(Enumerable.Range(0, partition.BlockCount));
        var queued = new List<bool>(Enumerable.Repeat(true, partition.BlockCount));
        while (worklist.TryPop(out var splitter))
        {
            queued[splitter] = false;
            var members = partition.Members(splitter).ToArray();
            for (var c = 0; c < classCount; ++c)
            {
                foreach (var target in members)
                {
                    var key = target * classCount + c;
                    for (var i = offsets[key]; i < offsets[key + 1]; ++i)
                    {
                        partition.Mark(predecessors[i]);
                    }
                }

                foreach (var (block, split) in partition.SplitMarked())
                {
                    // A queued block's halves both stay queued; otherwise the smaller half suffices.
                    queued.Add(false);
                    var add = queued[block] || partition.Size(split) <= partition.Size(block) ? split : block;
                    queued[add] = true;
                    worklist.Push(add);
                }
            }
        }

        // Dead first, then blocks in order of their first state.
        var order = new int[partition.BlockCount];
        Array.Fill(order, -1);
        order[partition.BlockOf(DeadState)] = DeadState;
        var next = 1;
        for (var state = 0; state < stateCount; ++state)
        {
            if (order[partition.BlockOf(state)] < 0)
            {
                order[partition.BlockOf(state)] = next++;
            }
        }

        var minimalTransitions = new int[partition.BlockCount * classCount];
        var minimalAccepts = new uint[partition.BlockCount];
        for (var state = 0; state < stateCount; ++state)
        {
            var id = order[partition.BlockOf(state)];
            minimalAccepts[id] = accepts[state];
            for (var c = 0; c < classCount; ++c)
            {
                minimalTransitions[id * classCount + c] = order[partition.BlockOf(transitions[state * classCount + c])];
            }
        }

        return (minimalTransitions, minimalAccepts, order[partition.BlockOf(SubsetStart)]);
    }

    // Inverse transitions: the states that move to target on class c are
    // predecessors[offsets[target * classCount + c] .. offsets[target * classCount + c + 1]].
    private static int[] Predecessors(int[] transitions, int stateCount, int classCount, out int[] offsets)
    {
        offsets = new int[transitions.Length + 1];
        for (var state = 0; state < stateCount; ++state)
        {
            for (var c = 0; c < classCount; ++c)
            {
                ++offsets[transitions[state * classCount + c] * classCount + c + 1];
            }
        }

        for (var key = 0; key < transitions.Length; ++key)
        {
            offsets[key + 1] += offsets[key];
        }

        var fill = offsets.ToArray();
        var predecessors = new int[transitions.Length];
        for (var state = 0; state < stateCount; ++state)
        {
            for (var c = 0; c < classCount; ++c)
            {
                predecessors[fill[transitions[state * classCount + c] * classCount + c]++] = state;
            }
        }

        return predecessors;
    }

    // A refinable partition of states: each block's states are contiguous in an array, so marking moves a state to the
    // front of its block and a split cuts the block at the marked count.
    private sealed class BlockPartition
    {
        private readonly int[] elements;
        private readonly int[] location;
        private readonly int[] blockOf;
        private readonly List<int> first = [];
        private readonly List<int> end = [];
        private readonly List<int> marked = [];
        private readonly List<int> touched = [];

        public BlockPartition(uint[] accepts)
        {
            var stateCount = accepts.Length;
            elements = new int[stateCount];
            location = new int[stateCount];
            blockOf = new int[stateCount];

            var byToken = new Dictionary<uint, List<int>>();
            for (var state = 0; state < stateCount; ++state)
            {
                if (!byToken.TryGetValue(accepts[state], out var block))
                {
                    block = [];
                    byToken.Add(accepts[state], block);
                }

                block.Add(state);
            }

            var position = 0;
            foreach (var block in byToken.Values)
            {
                first.Add(position);
                foreach (var state in block)
                {
                    elements[position] = state;
                    location[state] = position++;
                    blockOf[state] = first.Count - 1;
                }

                end.Add(position);
                marked.Add(0);
            }
        }

        public int BlockCount => first.Count;

        public int BlockOf(int state) => blockOf[state];

        public int Size(int block) => end[block] - first[block];

        public ReadOnlySpan<int> Members(int block) => elements.AsSpan(first[block], Size(block));

        // A state has one transition per class, so it is marked at most once between splits.
        public void Mark(int state)
        {
            var block = blockOf[state];
            var target = first[block] + marked[block];
            if (marked[block] == 0)
            {
                touched.Add(block);
            }

            var other = elements[target];
            elements[target] = state;
            elements[location[state]] = other;
            location[other] = location[state];
            location[state] = target;
            ++marked[block];
        }

        // Splits each touched block whose states are only partly marked: the marked states become a new block.
        // Returns the (old block, new block) pairs and clears the marks.
        public List<(int Block, int Split)> SplitMarked()
        {
            var splits = new List<(int, int)>();
            foreach (var block in touched)
            {
                var count = marked[block];
                marked[block] = 0;
                if (count == Size(block))
                {
                    continue;
                }

                var split = first.Count;
                first.Add(first[block]);
                end.Add(first[block] + count);
                marked.Add(0);
                first[block] += count;
                for (var i = first[split]; i < end[split]; ++i)
                {
                    blockOf[elements[i]] = split;
                }

                splits.Add((block, split));
            }

            touched.Clear();
            return splits;
        }
    }
}
