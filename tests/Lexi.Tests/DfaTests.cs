using Lexi.Automata;
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace Lexi.Tests;

[ExcludeFromCodeCoverage]
public sealed class DfaTests
{
    private static Dfa Build(params (string Pattern, uint TokenId)[] patterns) =>
        Dfa.Build([.. patterns.Select(p => (RegexParser.Parse(p.Pattern, RegexOptions.Singleline), p.TokenId))]);

    // Subset construction gives ab|cb six states: dead, start, after a, after c, and one accepting state per branch.
    // The two middle states and the two accepting states are equivalent.
    [Fact]
    public void Build_MergesEquivalentStates() =>
        Assert.Equal(4, Build(("ab|cb", 1)).Accepts.Length);

    [Fact]
    public void Build_MergesAcrossPatternsWithTheSameToken() =>
        Assert.Equal(4, Build(("ab", 1), ("cb", 1)).Accepts.Length);

    [Fact]
    public void Build_KeepsStatesThatLeadToDifferentTokens() =>
        Assert.Equal(6, Build(("ab", 1), ("cb", 2)).Accepts.Length);

    // The start state and the state after "ab" behave the same.
    [Fact]
    public void Build_MergesTheStartState() =>
        Assert.Equal(3, Build(("(ab)*", 1)).Accepts.Length);

    [Fact]
    public void Build_NoPatterns_StartIsTheDeadState()
    {
        var dfa = Build();

        _ = Assert.Single(dfa.Accepts);
        Assert.Equal(Dfa.DeadState, dfa.Start);
    }

    // A chain of states splits one block per class step; Hopcroft keeps that from going quadratic.
    [Fact]
    public void Build_LongChain_Minimizes() =>
        Assert.Equal(20_002, Build(("a{20000}", 1)).Accepts.Length);
}
