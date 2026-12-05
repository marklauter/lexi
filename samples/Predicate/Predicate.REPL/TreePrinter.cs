using Predicate.Parsing.Expressions;
using System.Globalization;

namespace Predicate.REPL;

internal static class TreePrinter
{
    public static void Print(Statement statement)
    {
        Ink.Write("from ", ConsoleColor.Blue);
        Ink.WriteLine(statement.From.Value, ConsoleColor.Green);
        Ink.WriteLine("where", ConsoleColor.Blue);
        Print(statement.Predicate, string.Empty, last: true);

        if (statement.Skip is int skip)
        {
            Ink.Write("skip ", ConsoleColor.Blue);
            Ink.WriteLine(skip.ToString(CultureInfo.InvariantCulture), ConsoleColor.Yellow);
        }

        if (statement.Take is int take)
        {
            Ink.Write("take ", ConsoleColor.Blue);
            Ink.WriteLine(take.ToString(CultureInfo.InvariantCulture), ConsoleColor.Yellow);
        }
    }

    private static void Print(Expression expression, string indent, bool last)
    {
        Ink.Write(indent + (last ? "└─ " : "├─ "), ConsoleColor.DarkGray);
        var childIndent = indent + (last ? "   " : "│  ");

        switch (expression)
        {
            case LogicalExpression logical:
                Ink.WriteLine(logical.Operator == LogicalOperators.And ? "and" : "or", ConsoleColor.Cyan);
                Print(logical.Left, childIndent, last: false);
                Print(logical.Right, childIndent, last: true);
                break;

            case ParentheticalExpression group:
                Ink.Write("( )", ConsoleColor.DarkGray);
                Ink.WriteLine("  Group", ConsoleColor.DarkGray);
                Print(group.Expression, childIndent, last: true);
                break;

            case ComparisonExpression comparison:
                Ink.Write(comparison.Left.ToString(), ConsoleColor.Green);
                Ink.Write($" {Symbol(comparison.Operator)} ", ConsoleColor.Cyan);
                Ink.Write(Literal(comparison.Right), ConsoleColor.Yellow);
                Ink.WriteLine($"  {Kind(comparison.Right)}", ConsoleColor.DarkGray);
                break;

            default:
                Ink.WriteLine(expression.ToString(), ConsoleColor.Red);
                break;
        }
    }

    private static string Symbol(ComparisonOperators op) => op switch
    {
        ComparisonOperators.Equal => "=",
        ComparisonOperators.NotEqual => "!=",
        ComparisonOperators.LessThan => "<",
        ComparisonOperators.LessThanOrEqual => "<=",
        ComparisonOperators.GreaterThan => ">",
        ComparisonOperators.GreaterThanOrEqual => ">=",
        ComparisonOperators.StartsWith => "startswith",
        ComparisonOperators.EndsWith => "endswith",
        ComparisonOperators.Contains => "contains",
        _ => op.ToString(),
    };

    private static string Kind(Expression literal) => literal switch
    {
        StringLiteral => "String",
        CharacterLiteral => "Char",
        NumericLiteral number => number.Type.ToString(),
        BooleanLiteral => "Boolean",
        NullLiteral => "Null",
        _ => literal.GetType().Name,
    };

    private static string Literal(Expression literal) => literal switch
    {
        StringLiteral text => $"\"{text.Value}\"",
        CharacterLiteral character => $"'{character.Value}'",
        BooleanLiteral boolean => boolean.Value ? "true" : "false",
        NullLiteral => "null",
        _ => literal.ToString(),
    };
}
