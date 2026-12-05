using Math.Parsing;
using Math.Parsing.Expressions;
using System.Globalization;

namespace Math.REPL;

internal static class TreePrinter
{
    public static void Print(Expression expression)
    {
        Print(expression, string.Empty, root: true, last: true);
        Ink.Write("= ", ConsoleColor.DarkGray);
        Ink.WriteLine(expression.Evaluate().ToString(CultureInfo.InvariantCulture), ConsoleColor.Green);
    }

    private static void Print(Expression expression, string indent, bool root, bool last)
    {
        if (!root)
        {
            Ink.Write(indent + (last ? "└─ " : "├─ "), ConsoleColor.DarkGray);
        }

        var childIndent = root ? string.Empty : indent + (last ? "   " : "│  ");
        switch (expression)
        {
            case BinaryOperation operation:
                Node(operation.Operator, ConsoleColor.Magenta, OperatorName(operation.OperatorId));
                Print(operation.Left, childIndent, root: false, last: false);
                Print(operation.Right, childIndent, root: false, last: true);
                break;

            case Negation negation:
                Node("-", ConsoleColor.Magenta, nameof(Negation));
                Print(negation.Operand, childIndent, root: false, last: true);
                break;

            case Group group:
                Ink.WriteLine("( )", ConsoleColor.DarkGray);
                Print(group.Expression, childIndent, root: false, last: true);
                break;

            case Number number:
                Node(number.IsNaN() ? "NaN" : number.Value.ToString(CultureInfo.InvariantCulture), ConsoleColor.Yellow, number.Type.ToString());
                break;

            default:
                Ink.WriteLine(expression.ToString(), ConsoleColor.Red);
                break;
        }
    }

    // The node's text, then its kind dimmed so an operator glyph doesn't read as part of the tree lines.
    private static void Node(string text, ConsoleColor color, string kind)
    {
        Ink.Write(text, color);
        Ink.WriteLine($"  {kind}", ConsoleColor.DarkGray);
    }

    private static string OperatorName(uint operatorId) => operatorId switch
    {
        TokenIds.ADD => "Add",
        TokenIds.SUBTRACT => "Subtract",
        TokenIds.MULTIPLY => "Multiply",
        TokenIds.DIVIDE => "Divide",
        TokenIds.MODULUS => "Modulus",
        _ => nameof(BinaryOperation),
    };
}
