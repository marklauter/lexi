using Lexi;
using Math.Parsing;
using Math.Parsing.Exceptions;
using System.Globalization;

namespace Math.REPL;

internal static class SourcePrinter
{
    public const string Prompt = "math:> ";
    private static readonly string Margin = new(' ', Prompt.Length);

    private static readonly Dictionary<uint, string> Names = new()
    {
        [TokenIds.INTEGER_LITERAL] = nameof(TokenIds.INTEGER_LITERAL),
        [TokenIds.FLOATING_POINT_LITERAL] = nameof(TokenIds.FLOATING_POINT_LITERAL),
        [TokenIds.SCIENTIFIC_NOTATION_LITERAL] = nameof(TokenIds.SCIENTIFIC_NOTATION_LITERAL),
        [TokenIds.ADD] = nameof(TokenIds.ADD),
        [TokenIds.SUBTRACT] = nameof(TokenIds.SUBTRACT),
        [TokenIds.MULTIPLY] = nameof(TokenIds.MULTIPLY),
        [TokenIds.DIVIDE] = nameof(TokenIds.DIVIDE),
        [TokenIds.MODULUS] = nameof(TokenIds.MODULUS),
        [TokenIds.OPEN_PARENTHESIS] = nameof(TokenIds.OPEN_PARENTHESIS),
        [TokenIds.CLOSE_PARENTHESIS] = nameof(TokenIds.CLOSE_PARENTHESIS),
        [Pattern.NoMatch] = nameof(Pattern.NoMatch),
    };

    // Every symbol up to end of source. A NoMatch symbol is kept, widened to a whole surrogate pair,
    // and lexing resumes after it.
    public static List<Symbol> Scan(Lexer lexer, string source)
    {
        var symbols = new List<Symbol>();
        var match = lexer.NextMatch(source);
        while (!match.Symbol.IsEndOfSource)
        {
            if (match.Symbol.IsMatch)
            {
                if (match.Symbol.TokenId != TokenIds.WHITE_SPACE)
                {
                    symbols.Add(match.Symbol);
                }

                match = lexer.NextMatch(match);
                continue;
            }

            var offset = match.Symbol.Offset;
            var length = char.IsSurrogatePair(source, offset) ? 2 : 1;
            symbols.Add(new Symbol(offset, length, Pattern.NoMatch));
            match = lexer.NextMatch(new Source(source, offset + length));
        }

        return symbols;
    }

    public static void Echo(string source, List<Symbol> symbols)
    {
        Console.Write(Margin);
        var offset = 0;
        foreach (var symbol in symbols)
        {
            Console.Write(source[offset..symbol.Offset]);
            Ink.Write(source.Substring(symbol.Offset, symbol.Length), ColorOf(symbol.TokenId));
            offset = symbol.Offset + symbol.Length;
        }

        Console.WriteLine(source[offset..]);
    }

    public static void Tokens(string source, List<Symbol> symbols)
    {
        Ink.WriteLine($"{"offset",8}{"length",8}  {"token",-30}text", ConsoleColor.DarkGray);
        foreach (var symbol in symbols)
        {
            Console.Write(string.Create(CultureInfo.InvariantCulture, $"{symbol.Offset,8}{symbol.Length,8}  "));
            var name = Names.GetValueOrDefault(symbol.TokenId) ?? symbol.TokenId.ToString(CultureInfo.InvariantCulture);
            Ink.Write($"{name,-30}", ColorOf(symbol.TokenId));
            Console.Out.WriteLine(source.AsSpan(symbol.Offset, symbol.Length));
        }
    }

    // A caret under the offending offset; tabs are copied so the caret lines up.
    public static void Error(string source, ParseException exception)
    {
        if (exception.Offset >= 0)
        {
            var pad = source[..System.Math.Min(exception.Offset, source.Length)]
                .Select(c => c == '\t' ? '\t' : ' ')
                .ToArray();
            Ink.WriteLine($"{Margin}{new string(pad)}^", ConsoleColor.Red);
        }

        Ink.WriteLine($"{Margin}{exception.Message}", ConsoleColor.Red);
    }

    private static ConsoleColor ColorOf(uint tokenId) => tokenId switch
    {
        TokenIds.ADD or TokenIds.SUBTRACT or TokenIds.MULTIPLY or TokenIds.DIVIDE or TokenIds.MODULUS => ConsoleColor.Cyan,
        TokenIds.OPEN_PARENTHESIS or TokenIds.CLOSE_PARENTHESIS => ConsoleColor.DarkGray,
        Pattern.NoMatch => ConsoleColor.Red,
        _ => ConsoleColor.Yellow,
    };
}
