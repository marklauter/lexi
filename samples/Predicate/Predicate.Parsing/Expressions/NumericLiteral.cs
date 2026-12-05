using System.Globalization;

namespace Predicate.Parsing.Expressions;

public sealed record NumericLiteral(
    NumericTypes Type,
    double Value)
    : Expression
{
    public NumericTypes Type { get; } = Enum.IsDefined(Type)
        ? Type
        : throw new ArgumentOutOfRangeException(nameof(Type));

    public bool IsNaN() => Type == NumericTypes.NotANumber;

    public int ToInt32() => Convert.ToInt32(Math.Round(Value, 0));

    public static NumericLiteral FromInt32(int value) => new(
            NumericTypes.Integer,
            Convert.ToDouble(value));

    public double ToDouble() => Value;

    public static NumericLiteral FromDouble(double value) => new(
            NumericTypes.FloatingPoint,
            value);

    public override string ToString() => Type switch
    {
        NumericTypes.ScientificNotation or NumericTypes.FloatingPoint => Value
            .ToString(CultureInfo.InvariantCulture),
        NumericTypes.Integer => Convert.ToInt32(double.Round(Value, 0))
            .ToString(CultureInfo.InvariantCulture),
        NumericTypes.NotANumber or _ => "NaN",
    };
}
