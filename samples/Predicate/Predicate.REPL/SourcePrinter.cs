using Lexi;
using Predicate.Parsing;
using Predicate.Parsing.Exceptions;
using System.Globalization;

namespace Predicate.REPL;

internal static class SourcePrinter
{
    public const string Prompt = "predicate:> ";
    private static readonly string Margin = new(' ', Prompt.Length);

    private static readonly Dictionary<uint, string> Names = new()
    {
        [TokenIds.FROM] = nameof(TokenIds.FROM),
        [TokenIds.WHERE] = nameof(TokenIds.WHERE),
        [TokenIds.SKIP] = nameof(TokenIds.SKIP),
        [TokenIds.TAKE] = nameof(TokenIds.TAKE),
        [TokenIds.IDENTIFIER] = nameof(TokenIds.IDENTIFIER),
        [TokenIds.LOGICAL_AND] = nameof(TokenIds.LOGICAL_AND),
        [TokenIds.LOGICAL_OR] = nameof(TokenIds.LOGICAL_OR),
        [TokenIds.EQUAL] = nameof(TokenIds.EQUAL),
        [TokenIds.NOT_EQUAL] = nameof(TokenIds.NOT_EQUAL),
        [TokenIds.LESS_THAN] = nameof(TokenIds.LESS_THAN),
        [TokenIds.LESS_THAN_OR_EQUAL] = nameof(TokenIds.LESS_THAN_OR_EQUAL),
        [TokenIds.GREATER_THAN] = nameof(TokenIds.GREATER_THAN),
        [TokenIds.GREATER_THAN_OR_EQUAL] = nameof(TokenIds.GREATER_THAN_OR_EQUAL),
        [TokenIds.STARTS_WITH] = nameof(TokenIds.STARTS_WITH),
        [TokenIds.ENDS_WITH] = nameof(TokenIds.ENDS_WITH),
        [TokenIds.CONTAINS] = nameof(TokenIds.CONTAINS),
        [TokenIds.OPEN_PARENTHESIS] = nameof(TokenIds.OPEN_PARENTHESIS),
        [TokenIds.CLOSE_PARENTHESIS] = nameof(TokenIds.CLOSE_PARENTHESIS),
        [TokenIds.TRUE] = nameof(TokenIds.TRUE),
        [TokenIds.FALSE] = nameof(TokenIds.FALSE),
        [TokenIds.NULL_LITERAL] = nameof(TokenIds.NULL_LITERAL),
        [TokenIds.INTEGER_LITERAL] = nameof(TokenIds.INTEGER_LITERAL),
        [TokenIds.FLOATING_POINT_LITERAL] = nameof(TokenIds.FLOATING_POINT_LITERAL),
        [TokenIds.SCIENTIFIC_NOTATION_LITERAL] = nameof(TokenIds.SCIENTIFIC_NOTATION_LITERAL),
        [TokenIds.STRING_LITERAL] = nameof(TokenIds.STRING_LITERAL),
        [TokenIds.CHAR_LITERAL] = nameof(TokenIds.CHAR_LITERAL),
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
            var pad = source[..Math.Min(exception.Offset, source.Length)]
                .Select(c => c == '\t' ? '\t' : ' ')
                .ToArray();
            Ink.WriteLine($"{Margin}{new string(pad)}^", ConsoleColor.Red);
        }

        Ink.WriteLine($"{Margin}{exception.Message}", ConsoleColor.Red);
    }

    private static ConsoleColor ColorOf(uint tokenId) => tokenId switch
    {
        TokenIds.FROM or TokenIds.WHERE or TokenIds.SKIP or TokenIds.TAKE => ConsoleColor.Blue,
        TokenIds.IDENTIFIER => ConsoleColor.Green,
        TokenIds.LOGICAL_AND or TokenIds.LOGICAL_OR
            or TokenIds.EQUAL or TokenIds.NOT_EQUAL
            or TokenIds.LESS_THAN or TokenIds.LESS_THAN_OR_EQUAL
            or TokenIds.GREATER_THAN or TokenIds.GREATER_THAN_OR_EQUAL
            or TokenIds.STARTS_WITH or TokenIds.ENDS_WITH or TokenIds.CONTAINS => ConsoleColor.Cyan,
        TokenIds.OPEN_PARENTHESIS or TokenIds.CLOSE_PARENTHESIS => ConsoleColor.DarkGray,
        Pattern.NoMatch => ConsoleColor.Red,
        _ => ConsoleColor.Yellow,
    };
}
