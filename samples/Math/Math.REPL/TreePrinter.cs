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
                Ink.WriteLine(operation.Operator, ConsoleColor.Magenta);
                Print(operation.Left, childIndent, root: false, last: false);
                Print(operation.Right, childIndent, root: false, last: true);
                break;

            case Negation negation:
                Ink.WriteLine("-", ConsoleColor.Magenta);
                Print(negation.Operand, childIndent, root: false, last: true);
                break;

            case Group group:
                Ink.WriteLine("( )", ConsoleColor.DarkGray);
                Print(group.Expression, childIndent, root: false, last: true);
                break;

            case Number number:
                Ink.WriteLine(number.IsNaN() ? "NaN" : number.Value.ToString(CultureInfo.InvariantCulture), ConsoleColor.Yellow);
                break;

            default:
                Ink.WriteLine(expression.ToString(), ConsoleColor.Red);
                break;
        }
    }
}
