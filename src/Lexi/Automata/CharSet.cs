using System.Globalization;

namespace Lexi.Automata;

// An immutable set of UTF-16 code units, held as sorted, disjoint, non-adjacent inclusive ranges.
internal sealed class CharSet
{
    private const int MaxChar = char.MaxValue;

    // Pairs: [first0, last0, first1, last1, ...].
    private readonly int[] ranges;

    private CharSet(int[] ranges) => this.ranges = ranges;

    public static CharSet Empty { get; } = new([]);

    public static CharSet All { get; } = new([0, MaxChar]);

    public static CharSet Digit => Categories.Digit;

    public static CharSet Word => Categories.Word;

    public static CharSet Space => Categories.Space;

    public int RangeCount => ranges.Length / 2;

    public static CharSet Of(char c) => new([c, c]);

    public static CharSet Range(char first, char last) => new([first, last]);

    public static CharSet Where(Func<char, bool> predicate)
    {
        var result = new List<int>();
        var start = -1;
        for (var c = 0; c <= MaxChar; ++c)
        {
            if (predicate((char)c))
            {
                if (start < 0)
                {
                    start = c;
                }
            }
            else if (start >= 0)
            {
                result.Add(start);
                result.Add(c - 1);
                start = -1;
            }
        }

        if (start >= 0)
        {
            result.Add(start);
            result.Add(MaxChar);
        }

        return new([.. result]);
    }

    public int First(int range) => ranges[range * 2];

    public int Last(int range) => ranges[range * 2 + 1];

    public bool Contains(int c)
    {
        var low = 0;
        var high = RangeCount - 1;
        while (low <= high)
        {
            var middle = (low + high) >>> 1;
            if (c < First(middle))
            {
                high = middle - 1;
            }
            else if (c > Last(middle))
            {
                low = middle + 1;
            }
            else
            {
                return true;
            }
        }

        return false;
    }

    public CharSet Union(CharSet other)
    {
        var pairs = new List<(int First, int Last)>(RangeCount + other.RangeCount);
        for (var i = 0; i < RangeCount; ++i)
        {
            pairs.Add((First(i), Last(i)));
        }

        for (var i = 0; i < other.RangeCount; ++i)
        {
            pairs.Add((other.First(i), other.Last(i)));
        }

        pairs.Sort();
        var result = new List<int>(pairs.Count * 2);
        foreach (var (first, last) in pairs)
        {
            if (result.Count > 0 && first <= result[^1] + 1)
            {
                result[^1] = Math.Max(result[^1], last);
            }
            else
            {
                result.Add(first);
                result.Add(last);
            }
        }

        return new([.. result]);
    }

    public CharSet Complement()
    {
        var result = new List<int>(ranges.Length + 2);
        var next = 0;
        for (var i = 0; i < RangeCount; ++i)
        {
            if (First(i) > next)
            {
                result.Add(next);
                result.Add(First(i) - 1);
            }

            next = Last(i) + 1;
        }

        if (next <= MaxChar)
        {
            result.Add(next);
            result.Add(MaxChar);
        }

        return new([.. result]);
    }

    public CharSet Subtract(CharSet other) => Complement().Union(other).Complement();

    // Adds every character that equals a member under ordinal ignore-case comparison, which compares
    // invariant upper case.
    public CharSet IgnoreCase()
    {
        var result = new List<int>();
        for (var i = 0; i < RangeCount; ++i)
        {
            for (var c = First(i); c <= Last(i); ++c)
            {
                foreach (var equivalent in Categories.CaseEquivalents((char)c))
                {
                    result.Add(equivalent);
                    result.Add(equivalent);
                }
            }
        }

        return Union(new([.. result])).Normalize();
    }

    public string Key() => string.Join(',', ranges);

    private CharSet Normalize() => Union(Empty);

    // Built on first use: each scans all 65,536 code units.
    private static class Categories
    {
        public static readonly CharSet Digit = Where(c => char.GetUnicodeCategory(c) == UnicodeCategory.DecimalDigitNumber);

        public static readonly CharSet Word = Where(IsWordChar);

        public static readonly CharSet Space = Where(char.IsWhiteSpace);

        private static readonly Dictionary<char, char[]> Equivalents = BuildEquivalents();

        public static char[] CaseEquivalents(char c) => Equivalents.TryGetValue(char.ToUpperInvariant(c), out var group) ? group : [c];

        private static bool IsWordChar(char c) => char.GetUnicodeCategory(c)
            is UnicodeCategory.UppercaseLetter
            or UnicodeCategory.LowercaseLetter
            or UnicodeCategory.TitlecaseLetter
            or UnicodeCategory.ModifierLetter
            or UnicodeCategory.OtherLetter
            or UnicodeCategory.NonSpacingMark
            or UnicodeCategory.DecimalDigitNumber
            or UnicodeCategory.ConnectorPunctuation;

        // Groups of two or more characters that share an invariant upper case.
        private static Dictionary<char, char[]> BuildEquivalents()
        {
            var groups = new Dictionary<char, List<char>>();
            for (var c = 0; c <= MaxChar; ++c)
            {
                var upper = char.ToUpperInvariant((char)c);
                if (!groups.TryGetValue(upper, out var group))
                {
                    group = [];
                    groups.Add(upper, group);
                }

                group.Add((char)c);
            }

            return groups
                .Where(pair => pair.Value.Count > 1)
                .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
        }
    }
}
