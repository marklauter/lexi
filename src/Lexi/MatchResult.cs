using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Lexi;

/// <summary>One lex step: the <see cref="Symbol"/> read and the <see cref="Source"/> to continue from.</summary>
/// <param name="source">The source to continue from.</param>
/// <param name="symbol">The symbol read.</param>
[SuppressMessage("Design", "CA1051:Do not declare visible instance fields", Justification = "it's a struct")]
[DebuggerDisplay("{Source}, {Symbol}")]
[method: MethodImpl(MethodImplOptions.AggressiveInlining)]
public readonly ref struct MatchResult(
    Source source,
    Symbol symbol)
{
    /// <summary>Past the token on a match; at the offending character on an error; at the end on end of source.</summary>
    public readonly Source Source = source;

    /// <summary>The symbol read.</summary>
    public readonly Symbol Symbol = symbol;
}
