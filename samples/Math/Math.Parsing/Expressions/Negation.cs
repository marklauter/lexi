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
}
