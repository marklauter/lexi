using Lexi.Automata;
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace Lexi.Tests;

[ExcludeFromCodeCoverage]
public sealed partial class DfaLexerTests
{
    private const uint Token = 1;

    [GeneratedRegex("a")]
    private static partial Regex RegexA();

    // The length of the single token DfaLexer reads from input.
    private static int TokenLength(string pattern, string input, RegexOptions options = RegexOptions.None)
    {
        var match = new DfaLexer([Pattern.New(pattern, Token, options)]).NextMatch(input);
        return match.Symbol.IsMatch ? match.Symbol.Length : 0;
    }

    [Theory]
    [InlineData(@"\t\n\r\f\v\a\e", "\t\n\r\f\v\a\u001B")]
    [InlineData(@"\x41\x42\cC", "AB\u0003")]
    [InlineData(@"\u0045", "E")]
    [InlineData(@"\040", " ")]
    [InlineData(@"\.\*\\", @".*\")]
    [InlineData(@"\d\D\w\W\s\S", "1a_- x")]
    [InlineData(@"\p{Lu}\P{L}\p{N}", "A1٣")]
    [InlineData(@"\x4a\x4A\0q\018", "JJ\u0000q\u00018")]
    [InlineData(@"\p{Cn}", "\uFFFF")]
    [InlineData("[a-]+", "a-")]
    [InlineData(@"[\1][\12]", "\u0001\n")]
    [InlineData("[ab-[b]]+", "aa")]
    [InlineData(@"[\D][\W][\S][\p{L}][\P{L}]", "a-xb1")]
    [InlineData("[^a]", "b")]
    [InlineData("[a-z-[aeiou]]+", "xyz")]
    [InlineData("[]a]+", "]a]")]
    [InlineData(@"[\b]", "\b")]
    [InlineData(@"[\d-]+", "1-2")]
    [InlineData(@"[a\-z]+", "a-z")]
    [InlineData(@"[\x41-\x43]+", "ABC")]
    [InlineData(@"[\w\s]+", "a b")]
    [InlineData(".", "\n")]
    [InlineData("a{2}", "aa")]
    [InlineData("a{2,}", "aaaa")]
    [InlineData("a{2,3}", "aaa")]
    [InlineData("x{", "x{")]
    [InlineData("x{a}", "x{a}")]
    [InlineData("x{1,a}", "x{1,a}")]
    [InlineData("x{1", "x{1")]
    [InlineData("(?i)abc", "ABC")]
    [InlineData("(?i:a)b", "Ab")]
    [InlineData("(?i:a(?-i)b)c", "Abc")]
    [InlineData("(?-s:.)", "a")]
    [InlineData("(?mn)a", "a")]
    [InlineData("(?#comment)a", "a")]
    [InlineData("(?<name>a)b", "ab")]
    [InlineData("(?'name'a)b", "ab")]
    [InlineData("(a)(?:b)", "ab")]
    [InlineData("a|ab", "ab")]
    [InlineData("x|", "x")]
    [InlineData("a(?i)b|c", "aB")]
    [InlineData("(a|b)*c+", "abbacc")]
    [InlineData("(a*)*b", "aab")]
    [SuppressMessage("Design", "CA1062:Validate arguments of public methods", Justification = "xUnit supplies the arguments from [InlineData]; null is unreachable.")]
    public void NextMatch_SupportedSyntax_MatchesWholeInput(string pattern, string input) =>
        Assert.Equal(input.Length, TokenLength(pattern, input));

    [Theory]
    [InlineData("(?-s:.)", "\n")]
    [InlineData("[^a]", "a")]
    [InlineData("[a-z-[aeiou]]", "e")]
    [InlineData("(?i:a)b", "aB")]
    [InlineData(@"\P{L}", "a")]
    [InlineData(@"(?i)\P{Ll}", "a")]
    [InlineData(@"(?i)[\P{Ll}]", "a")]
    [InlineData(@"(?i)\W", "a")]
    public void NextMatch_SupportedSyntax_RejectsInput(string pattern, string input) =>
        Assert.Equal(0, TokenLength(pattern, input));

    [Fact]
    public void NextMatch_IgnoreCaseOption_FoldsClassesBeforeNegation()
    {
        Assert.Equal(3, TokenLength("[a-c]+", "AbC", RegexOptions.IgnoreCase));
        Assert.Equal(0, TokenLength("[^a]", "A", RegexOptions.IgnoreCase));
    }

    [Theory]
    [InlineData("^a")]
    [InlineData("a$")]
    [InlineData(@"\ba")]
    [InlineData(@"\Ba")]
    [InlineData(@"\Aa")]
    [InlineData(@"a\z")]
    [InlineData(@"a\Z")]
    [InlineData(@"\Ga")]
    [InlineData("a*?")]
    [InlineData("a{1,2}?")]
    [InlineData("(?=a)a")]
    [InlineData("(?!b)a")]
    [InlineData("(?<=a)b")]
    [InlineData("(?<!a)b")]
    [InlineData("(?>a)")]
    [InlineData("(?(a)a|b)")]
    [InlineData(@"(?<1>a)\1")]
    [InlineData(@"(?<n>a)\k<n>")]
    [InlineData("(?<b>x)(?<a-b>c)")]
    [InlineData(@"\p{IsGreek}")]
    [InlineData("(?x)a")]
    public void Constructor_UnsupportedSyntax_Throws(string pattern) =>
        Assert.Throws<NotSupportedException>(() => new DfaLexer([Pattern.New(pattern, Token)]));

    [Fact]
    public void Constructor_UnsupportedOption_Throws() =>
        Assert.Throws<NotSupportedException>(() => new DfaLexer([Pattern.New("a", Token, RegexOptions.IgnorePatternWhitespace)]));

    [Fact]
    public void Constructor_RegexObject_Throws() =>
        Assert.Throws<NotSupportedException>(() => new DfaLexer([Pattern.New(RegexA(), Token)]));

    [Fact]
    public void BuildDfa_RegexObject_Throws() =>
        Assert.Throws<NotSupportedException>(() => VocabularyBuilder.Create().Regex(RegexA(), Token).BuildDfa());

    [Fact]
    public void BuildDfa_LexesLikeBuild()
    {
        const string source = "select a1, 'it''s' from t -- comment\nwhere x >= 2.5";
        var builder = VocabularyBuilder.Create(RegexOptions.IgnoreCase)
            .Literal("select", 10)
            .Literal("from", 11)
            .Literal("where", 12)
            .Literal(">=", 13)
            .Literal(">", 14)
            .Literal(",", 15)
            .Regex("[a-z_][a-z0-9_]*", 1)
            .Regex(@"\d+(\.\d+)?", 2)
            .Regex("'([^']|'')*'", 3)
            .Regex(@"\s+", 4)
            .Regex("--[^\n]*", 4);

        Assert.Equal(Tokens(builder.Build(), source), Tokens(builder.BuildDfa(), source));
    }

    [Fact]
    public void NextMatch_LiteralIgnoreCase_MatchesAnyCase()
    {
        var lexer = new DfaLexer([Pattern.Literal("select", Token, ignoreCase: true)]);

        Assert.Equal(6, lexer.NextMatch("SeLeCt").Symbol.Length);
    }

    [Fact]
    public void NextMatch_LiteralIgnoreCase_FoldsSurrogatePairs()
    {
        var upper = char.ConvertFromUtf32(0x10400);
        var lower = char.ConvertFromUtf32(0x10428);
        var lexer = new DfaLexer([Pattern.Literal("x" + upper, Token, ignoreCase: true)]);

        Assert.Equal(3, lexer.NextMatch("X" + lower).Symbol.Length);
        Assert.Equal(3, lexer.NextMatch("x" + upper).Symbol.Length);
    }

    [Fact]
    public void Constructor_ExponentialStateCount_Throws() =>
        Assert.Throws<NotSupportedException>(() => new DfaLexer([Pattern.New("[ab]*a[ab]{17}", Token)]));

    [Fact]
    public void NextMatch_NoPatterns_ReturnsNoMatch() =>
        Assert.False(new DfaLexer([]).NextMatch("a").Symbol.IsMatch);

    // \d, \w and \s must agree with .NET on every UTF-16 code unit.
    [Theory]
    [InlineData(@"\d")]
    [InlineData(@"\w")]
    [InlineData(@"\s")]
    [SuppressMessage("Design", "CA1062:Validate arguments of public methods", Justification = "xUnit supplies the argument from [InlineData]; null is unreachable.")]
    public void CharacterClasses_MatchDotNet(string escape)
    {
        var regex = new Regex($@"\A{escape}\z");
        var set = escape[1] switch
        {
            'd' => CharSet.Digit,
            'w' => CharSet.Word,
            _ => CharSet.Space,
        };

        for (var c = 0; c <= char.MaxValue; ++c)
        {
            Assert.True(regex.IsMatch(((char)c).ToString()) == set.Contains(c), $"U+{c:X4}");
        }
    }

    private static List<(int, int, uint)> Tokens(ILexer lexer, string source)
    {
        var tokens = new List<(int, int, uint)>();
        var result = lexer.NextMatch(source);
        while (result.Symbol.IsMatch)
        {
            tokens.Add((result.Symbol.Offset, result.Symbol.Length, result.Symbol.TokenId));
            result = lexer.NextMatch(result);
        }

        tokens.Add((result.Symbol.Offset, result.Symbol.Length, result.Symbol.TokenId));
        return tokens;
    }
}
