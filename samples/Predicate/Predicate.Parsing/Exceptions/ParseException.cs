namespace Predicate.Parsing.Exceptions;

public class ParseException
    : Exception
{
    public ParseException()
    {
    }

    public ParseException(string? message) : base(message)
    {
    }

    public ParseException(string? message, Exception? innerException) : base(message, innerException)
    {
    }

    public ParseException(string? message, int offset) : base(message) => Offset = offset;

    /// <summary>The source offset of the error, or -1 when unknown.</summary>
    public int Offset { get; } = -1;
}
