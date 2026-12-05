namespace Predicate.Parsing.Exceptions;

public sealed class UnexpectedEndOfSourceException
    : ParseException
{
    public UnexpectedEndOfSourceException()
    {
    }

    public UnexpectedEndOfSourceException(string? message) : base(message)
    {
    }

    public UnexpectedEndOfSourceException(string? message, Exception? innerException) : base(message, innerException)
    {
    }

    public UnexpectedEndOfSourceException(string? message, int offset) : base(message, offset)
    {
    }
}
