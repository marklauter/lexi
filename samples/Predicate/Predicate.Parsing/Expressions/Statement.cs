namespace Predicate.Parsing.Expressions;

public sealed record Statement(
    Identifier From,
    Expression Predicate,
    int? Skip,
    int? Take);
