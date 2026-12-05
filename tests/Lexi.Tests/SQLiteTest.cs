using System.Text.RegularExpressions;

namespace Lexi.Tests;

public sealed class SQLiteTest
{
    internal enum StatementTokens : uint
    {
        Create,
        Select,
        Alter,
        Drop,
        Insert,
        Update,
        Delete,
        Whitespace,
    }

    private static readonly Lexer Lexer = VocabularyBuilder
        .Create(RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
        .Regex("CREATE", (uint)StatementTokens.Create)
        .Regex(nameof(StatementTokens.Select), (uint)StatementTokens.Select)
        .Regex(nameof(StatementTokens.Alter), (uint)StatementTokens.Alter)
        .Regex(nameof(StatementTokens.Drop), (uint)StatementTokens.Drop)
        .Regex(nameof(StatementTokens.Insert), (uint)StatementTokens.Insert)
        .Regex(nameof(StatementTokens.Update), (uint)StatementTokens.Update)
        .Regex(nameof(StatementTokens.Delete), (uint)StatementTokens.Delete)
        .Ignore(CommonPatterns.NewLine())
        .Ignore(CommonPatterns.Whitespace())
        .Build();

    [Fact]
    public void SQLiteCreateStatement()
    {
        var sql = File.ReadAllText("sqlitecreate.txt");
        var result = Lexer.NextMatch(sql);
        Assert.True(result.Symbol.IsMatch);
    }
}
