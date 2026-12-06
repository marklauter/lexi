using System.Globalization;
using System.Text.RegularExpressions;

namespace Lexi.Automata;

// Parses the regular subset of .NET regex syntax. The pattern has already compiled as a .NET Regex, so syntax
// errors cannot reach here; the parser rejects only what an automaton cannot express.
internal static class RegexParser
{
    private const RegexOptions SupportedOptions =
        RegexOptions.IgnoreCase
        | RegexOptions.Multiline
        | RegexOptions.ExplicitCapture
        | RegexOptions.Compiled
        | RegexOptions.Singleline
        | RegexOptions.CultureInvariant
        | RegexOptions.NonBacktracking;

    private static readonly Dictionary<string, UnicodeCategory[]> CategoryNames = BuildCategoryNames();

    public static RegexNode Parse(string pattern, RegexOptions options)
    {
        var unsupported = options & ~SupportedOptions;
        if (unsupported != 0)
        {
            throw new NotSupportedException($"DfaLexer does not support RegexOptions.{unsupported}.");
        }

        // Recursive descent over local functions: the cursor and the inline options are locals they share.
        var position = 0;
        var ignoreCase = (options & RegexOptions.IgnoreCase) != 0;
        var singleline = (options & RegexOptions.Singleline) != 0;
        return ParseAlternation();

        bool AtEnd() => position >= pattern.Length;

        RegexNode ParseAlternation()
        {
            var branches = new List<RegexNode> { ParseConcat() };
            while (!AtEnd() && pattern[position] == '|')
            {
                ++position;
                branches.Add(ParseConcat());
            }

            return branches.Count == 1 ? branches[0] : new AlternationNode([.. branches]);
        }

        RegexNode ParseConcat()
        {
            var items = new List<RegexNode>();
            while (!AtEnd() && pattern[position] is not '|' and not ')')
            {
                var item = ParseAtom();
                while (TryParseQuantifier(out var min, out var max))
                {
                    item = new RepeatNode(item, min, max);
                }

                items.Add(item);
            }

            return items.Count == 1 ? items[0] : new ConcatNode([.. items]);
        }

        bool TryParseQuantifier(out int min, out int max)
        {
            min = 0;
            max = RepeatNode.Unbounded;
            if (AtEnd())
            {
                return false;
            }

            switch (pattern[position])
            {
                case '*':
                    ++position;
                    break;
                case '+':
                    ++position;
                    min = 1;
                    break;
                case '?':
                    ++position;
                    max = 1;
                    break;
                case '{' when TryParseBraces(out min, out max):
                    break;
                default:
                    return false;
            }

            return !AtEnd() && pattern[position] == '?'
                ? throw Unsupported("lazy quantifiers")
                : true;
        }

        // {n}, {n,} or {n,m}; anything else is a literal brace and is left for ParseAtom.
        bool TryParseBraces(out int min, out int max)
        {
            var start = position;
            ++position;
            min = ReadNumber();
            max = min;
            if (min >= 0 && !AtEnd() && pattern[position] == ',')
            {
                ++position;
                max = ReadNumber();
                max = max < 0 ? RepeatNode.Unbounded : max;
            }

            if (min >= 0 && !AtEnd() && pattern[position] == '}')
            {
                ++position;
                return true;
            }

            position = start;
            return false;
        }

        int ReadNumber()
        {
            var start = position;
            while (!AtEnd() && char.IsAsciiDigit(pattern[position]))
            {
                ++position;
            }

            return position == start ? -1 : int.Parse(pattern.AsSpan(start, position - start), CultureInfo.InvariantCulture);
        }

        RegexNode ParseAtom()
        {
            var c = pattern[position++];
            return c switch
            {
                '(' => ParseGroup(),
                '[' => new SetNode(ParseClass()),
                '.' => new SetNode(singleline ? CharSet.All : CharSet.Of('\n').Complement()),
                '^' or '$' => throw Unsupported("anchors"),
                '\\' => ParseEscape(),
                _ => new SetNode(Cased(CharSet.Of(c))),
            };
        }

        RegexNode ParseGroup()
        {
            var savedIgnoreCase = ignoreCase;
            var savedSingleline = singleline;
            if (pattern[position] == '?')
            {
                ++position;
                switch (pattern[position])
                {
                    case ':':
                        ++position;
                        break;
                    case '<' when pattern[position + 1] is not '=' and not '!':
                        SkipGroupName('>');
                        break;
                    case '\'':
                        SkipGroupName('\'');
                        break;
                    case '#':
                        position = pattern.IndexOf(')', position) + 1;
                        return new ConcatNode([]);
                    case '=' or '!' or '<':
                        throw Unsupported("lookaround");
                    case '>':
                        throw Unsupported("atomic groups");
                    case '(':
                        throw Unsupported("conditionals");
                    default:
                        if (ParseInlineOptions())
                        {
                            // (?flags) applies to the rest of the enclosing group, so the saved flags are not restored.
                            return new ConcatNode([]);
                        }

                        break;
                }
            }

            var body = ParseAlternation();
            ++position; // ')'
            ignoreCase = savedIgnoreCase;
            singleline = savedSingleline;
            return body;
        }

        void SkipGroupName(char close)
        {
            ++position;
            var end = pattern.IndexOf(close, position);
            if (pattern.AsSpan(position, end - position).Contains('-'))
            {
                throw Unsupported("balancing groups");
            }

            position = end + 1;
        }

        // Returns true for (?flags), which ends the group; false for (?flags:, whose body follows.
        bool ParseInlineOptions()
        {
            var enable = true;
            while (pattern[position] is not ':' and not ')')
            {
                switch (pattern[position++])
                {
                    case '-':
                        enable = false;
                        break;
                    case 'i':
                        ignoreCase = enable;
                        break;
                    case 's':
                        singleline = enable;
                        break;
                    case 'x' when enable:
                        throw Unsupported("IgnorePatternWhitespace");
                    default:
                        break; // m and n do not change what an anchor-free pattern matches.
                }
            }

            return pattern[position++] == ')';
        }

        SetNode ParseEscape()
        {
            var c = pattern[position++];
            return c switch
            {
                'b' or 'B' or 'A' or 'z' or 'Z' or 'G' => throw Unsupported("anchors"),
                'k' or >= '1' and <= '9' => throw Unsupported("backreferences"),
                'd' or 'D' or 'w' or 'W' or 's' or 'S' or 'p' or 'P' => new SetNode(ParseEscapedSet(c)),
                _ => new SetNode(Cased(CharSet.Of(ParseEscapedChar(c)))),
            };
        }

        // A shorthand or category escape, after the backslash. Case folding does not apply to these.
        CharSet ParseEscapedSet(char c) => c switch
        {
            'd' => CharSet.Digit,
            'D' => CharSet.Digit.Complement(),
            'w' => CharSet.Word,
            'W' => CharSet.Word.Complement(),
            's' => CharSet.Space,
            'S' => CharSet.Space.Complement(),
            'p' => ParseCategory(),
            _ => ParseCategory().Complement(),
        };

        char ParseEscapedChar(char c) => c switch
        {
            't' => '\t',
            'n' => '\n',
            'r' => '\r',
            'f' => '\f',
            'v' => '\v',
            'a' => '\a',
            'e' => '\u001B',
            '0' => (char)ReadDigits(8, 2),
            'x' => (char)ReadDigits(16, 2),
            'u' => (char)ReadDigits(16, 4),
            'c' => (char)(char.ToUpperInvariant(pattern[position++]) - '@'),
            _ => c,
        };

        int ReadDigits(int radix, int maxCount)
        {
            var value = 0;
            for (var count = 0; count < maxCount && !AtEnd(); ++count)
            {
                var digit = HexValue(pattern[position]);
                if (digit < 0 || digit >= radix)
                {
                    break;
                }

                value = value * radix + digit;
                ++position;
            }

            return value;
        }

        CharSet ParseCategory()
        {
            var end = pattern.IndexOf('}', position);
            var name = pattern[(position + 1)..end];
            position = end + 1;
            return CategoryNames.TryGetValue(name, out var categories)
                ? CharSet.Where(c => Array.IndexOf(categories, char.GetUnicodeCategory(c)) >= 0)
                : throw Unsupported($"the Unicode block \\p{{{name}}}");
        }

        // After the opening bracket. Case folding applies to the class's characters and ranges, before negation and
        // subtraction; shorthand and category escapes are not folded.
        CharSet ParseClass()
        {
            var negate = pattern[position] == '^';
            if (negate)
            {
                ++position;
            }

            var chars = CharSet.Empty;
            var sets = CharSet.Empty;
            var subtract = CharSet.Empty;
            var first = true;
            while (pattern[position] != ']' || first)
            {
                first = false;
                if (pattern[position] == '-' && pattern[position + 1] == '[')
                {
                    position += 2;
                    subtract = ParseClass();
                    break;
                }

                var low = ParseClassAtom();
                if (low.IsChar && pattern[position] == '-' && pattern[position + 1] is not ']' and not '[')
                {
                    ++position;
                    low = (CharSet.Range(low.Char, ParseClassAtom().Char), true, default);
                }

                if (low.IsChar)
                {
                    chars = chars.Union(low.Set);
                }
                else
                {
                    sets = sets.Union(low.Set);
                }
            }

            ++position; // ']'
            var set = Cased(chars).Union(sets);
            return (negate ? set.Complement() : set).Subtract(subtract);
        }

        // A class member: a set escape such as \d, or a single character. In a class, \1 to \7 start an octal escape.
        (CharSet Set, bool IsChar, char Char) ParseClassAtom()
        {
            var c = pattern[position++];
            if (c != '\\')
            {
                return (CharSet.Of(c), true, c);
            }

            c = pattern[position++];
            if (c is 'd' or 'D' or 'w' or 'W' or 's' or 'S' or 'p' or 'P')
            {
                return (ParseEscapedSet(c), false, default);
            }

            if (c is >= '1' and <= '7')
            {
                --position;
                c = (char)ReadDigits(8, 3);
            }
            else
            {
                c = c == 'b' ? '\b' : ParseEscapedChar(c);
            }

            return (CharSet.Of(c), true, c);
        }

        CharSet Cased(CharSet set) => ignoreCase ? set.IgnoreCase() : set;

        NotSupportedException Unsupported(string feature) =>
            new($"DfaLexer does not support {feature}: '{pattern}' at offset {position}.");
    }

    private static int HexValue(char c) => c switch
    {
        >= '0' and <= '9' => c - '0',
        >= 'a' and <= 'f' => c - 'a' + 10,
        >= 'A' and <= 'F' => c - 'A' + 10,
        _ => -1,
    };

    private static Dictionary<string, UnicodeCategory[]> BuildCategoryNames()
    {
        var names = new Dictionary<string, UnicodeCategory[]>(StringComparer.Ordinal)
        {
            ["Lu"] = [UnicodeCategory.UppercaseLetter],
            ["Ll"] = [UnicodeCategory.LowercaseLetter],
            ["Lt"] = [UnicodeCategory.TitlecaseLetter],
            ["Lm"] = [UnicodeCategory.ModifierLetter],
            ["Lo"] = [UnicodeCategory.OtherLetter],
            ["Mn"] = [UnicodeCategory.NonSpacingMark],
            ["Mc"] = [UnicodeCategory.SpacingCombiningMark],
            ["Me"] = [UnicodeCategory.EnclosingMark],
            ["Nd"] = [UnicodeCategory.DecimalDigitNumber],
            ["Nl"] = [UnicodeCategory.LetterNumber],
            ["No"] = [UnicodeCategory.OtherNumber],
            ["Zs"] = [UnicodeCategory.SpaceSeparator],
            ["Zl"] = [UnicodeCategory.LineSeparator],
            ["Zp"] = [UnicodeCategory.ParagraphSeparator],
            ["Cc"] = [UnicodeCategory.Control],
            ["Cf"] = [UnicodeCategory.Format],
            ["Cs"] = [UnicodeCategory.Surrogate],
            ["Co"] = [UnicodeCategory.PrivateUse],
            ["Cn"] = [UnicodeCategory.OtherNotAssigned],
            ["Pc"] = [UnicodeCategory.ConnectorPunctuation],
            ["Pd"] = [UnicodeCategory.DashPunctuation],
            ["Ps"] = [UnicodeCategory.OpenPunctuation],
            ["Pe"] = [UnicodeCategory.ClosePunctuation],
            ["Pi"] = [UnicodeCategory.InitialQuotePunctuation],
            ["Pf"] = [UnicodeCategory.FinalQuotePunctuation],
            ["Po"] = [UnicodeCategory.OtherPunctuation],
            ["Sm"] = [UnicodeCategory.MathSymbol],
            ["Sc"] = [UnicodeCategory.CurrencySymbol],
            ["Sk"] = [UnicodeCategory.ModifierSymbol],
            ["So"] = [UnicodeCategory.OtherSymbol],
        };

        // A one-letter name covers every category whose two-letter name starts with it.
        foreach (var group in names.GroupBy(pair => pair.Key[..1], StringComparer.Ordinal).ToList())
        {
            names[group.Key] = [.. group.SelectMany(pair => pair.Value)];
        }

        return names;
    }
}
