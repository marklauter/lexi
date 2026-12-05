namespace Math.Parsing.Expressions;

public abstract record Expression
{
    public abstract double Evaluate();

    public abstract IEnumerable<Expression> Children();
}
