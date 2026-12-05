
namespace Predicate.Parsing.Expressions;

public sealed record Identifier(
    string Value)
    : Expression
{
    public string Value { get; } = Value ?? throw new ArgumentNullException(nameof(Value));

    public static Identifier FromString(string value) => new(value);

    public override string ToString() => Value;
}
