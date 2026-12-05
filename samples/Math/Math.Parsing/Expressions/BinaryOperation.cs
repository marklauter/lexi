namespace Math.Parsing.Expressions;

public sealed record BinaryOperation(
    Expression Left,
    Expression Right,
    uint OperatorId)
    : Expression
{
    public override double Evaluate()
    {
        var left = Left.Evaluate();
        var right = Right.Evaluate();
        return OperatorId switch
        {
            TokenIds.ADD => left + right,
            TokenIds.SUBTRACT => left - right,
            TokenIds.MULTIPLY => left * right,
            TokenIds.DIVIDE => left / right,
            TokenIds.MODULUS => left % right,
            _ => throw new NotSupportedException($"unexpected operator {OperatorId}"),
        };
    }

    public string Operator => OperatorId switch
    {
        TokenIds.ADD => "+",
        TokenIds.SUBTRACT => "-",
        TokenIds.MULTIPLY => "*",
        TokenIds.DIVIDE => "/",
        TokenIds.MODULUS => "%",
        _ => throw new NotSupportedException($"unexpected operator {OperatorId}"),
    };

    public override IEnumerable<Expression> Children()
    {
        yield return Left;
        yield return Right;
    }
}
