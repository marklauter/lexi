namespace Math.Parsing.Expressions;

public sealed record Number(
    NumericTypes Type,
    double Value)
    : Expression
{
    public bool IsNaN() => Type == NumericTypes.NotANumber;

    public override double Evaluate() => Value;

    public override IEnumerable<Expression> Children() => [];
}
