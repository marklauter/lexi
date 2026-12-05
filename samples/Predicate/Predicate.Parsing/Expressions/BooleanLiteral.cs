
namespace Predicate.Parsing.Expressions;

public sealed record BooleanLiteral(
    bool Value)
    : Expression
{
    public bool ToBoolean() => Value;

    public static BooleanLiteral FromBoolean(bool value) => new(value);

    public static BooleanLiteral FromString(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return bool.TryParse(value, out var result)
            ? new(result)
            : throw new InvalidOperationException($"value is not a bool '{value}'");
    }

    public override string ToString() => Value.ToString();
}
