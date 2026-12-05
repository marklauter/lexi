namespace Math.Parsing.Expressions;

public sealed record Group(
    Expression Expression)
    : Expression
{
    public override IEnumerable<Expression> Children()
    {
        yield return Expression;
    }

    public override double Evaluate() => Expression.Evaluate();
}
