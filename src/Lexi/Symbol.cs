using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Lexi;

/// <summary>A token's offset, length, and token id.</summary>
[DebuggerDisplay("{Offset}, {Length}, {TokenId}")]
public readonly record struct Symbol
{
    /// <summary>Initializes a symbol.</summary>
    /// <param name="offset">The offset in the source.</param>
    /// <param name="length">The length.</param>
    /// <param name="tokenId">The token id.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Symbol(
        int offset,
        int length,
        uint tokenId)
    {
        Offset = offset < 0
            ? throw new ArgumentOutOfRangeException(nameof(offset))
            : offset;
        Length = length < 0
            ? throw new ArgumentOutOfRangeException(nameof(length))
            : length;
        TokenId = tokenId;
    }

    /// <summary>The offset in the source.</summary>
    public int Offset { get; }

    /// <summary>The length.</summary>
    public int Length { get; }

    /// <summary>The token id.</summary>
    public uint TokenId { get; }

    /// <summary>True for a matched token: not <see cref="Pattern.NoMatch"/>, not end of source, and not empty.</summary>
    public bool IsMatch => (TokenId & Pattern.NoMatch) == 0 && Length > 0 && !IsEndOfSource;

    /// <summary>True at the end of the source.</summary>
    public bool IsEndOfSource => (TokenId & Pattern.EndOfSource) != 0;

    /// <summary>True if <paramref name="tokenId"/> equals <see cref="TokenId"/>.</summary>
    /// <param name="tokenId">The token id.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Is(uint tokenId) => TokenId == tokenId;
}
