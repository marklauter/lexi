namespace Math.Parsing.Expressions;

public sealed record Negation(
    Expression Operand)
    : Expression
{
    public override double Evaluate() => -Operand.Evaluate();

    public override IEnumerable<Expression> Children()
    {
        yield return Operand;
    }

    public override void Print(string indent = "")
    {
        var color = Console.ForegroundColor;
        Console.ForegroundColor = ConsoleColor.Magenta;

        Console.WriteLine($"{indent}{nameof(Negation)}");
        Operand.Print($"{indent}   ");

        Console.ForegroundColor = color;
    }
}
