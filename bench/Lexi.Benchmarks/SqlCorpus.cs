namespace Lexi.Benchmarks;

/// <summary>SQLite's keywords and operators, and a SQL source built from them.</summary>
internal static class SqlCorpus
{
    internal const uint Identifier = 0;
    internal const uint Number = 1;
    internal const uint String = 2;
    internal const uint FirstOperator = 100;
    internal const uint FirstKeyword = 200;

    // The keywords the source uses come first, so a vocabulary of 20 or more keywords holds all of them.
    internal static readonly string[] Keywords =
    [
        "SELECT", "FROM", "WHERE", "AND", "OR", "NOT", "NULL", "IS", "IN", "LIKE",
        "ORDER", "BY", "LIMIT", "INSERT", "INTO", "VALUES", "UPDATE", "SET", "DELETE", "AS",
        "ABORT", "ACTION", "ADD", "AFTER", "ALL", "ALTER", "ALWAYS", "ANALYZE", "ASC", "ATTACH",
        "AUTOINCREMENT", "BEFORE", "BEGIN", "BETWEEN", "CASCADE", "CASE", "CAST", "CHECK", "COLLATE", "COLUMN",
        "COMMIT", "CONFLICT", "CONSTRAINT", "CREATE", "CROSS", "CURRENT", "CURRENT_DATE", "CURRENT_TIME", "CURRENT_TIMESTAMP", "DATABASE",
        "DEFAULT", "DEFERRABLE", "DEFERRED", "DESC", "DETACH", "DISTINCT", "DO", "DROP", "EACH", "ELSE",
        "END", "ESCAPE", "EXCEPT", "EXCLUDE", "EXCLUSIVE", "EXISTS", "EXPLAIN", "FAIL", "FILTER", "FIRST",
        "FOLLOWING", "FOR", "FOREIGN", "FULL", "GENERATED", "GLOB", "GROUP", "GROUPS", "HAVING", "IF",
        "IGNORE", "IMMEDIATE", "INDEX", "INDEXED", "INITIALLY", "INNER", "INSTEAD", "INTERSECT", "ISNULL", "JOIN",
        "KEY", "LAST", "LEFT", "MATCH", "MATERIALIZED", "NATURAL", "NO", "NOTHING", "NOTNULL", "NULLS",
        "OF", "OFFSET", "ON", "OTHERS", "OUTER", "OVER", "PARTITION", "PLAN", "PRAGMA",
        "PRECEDING", "PRIMARY", "QUERY", "RAISE", "RANGE", "RECURSIVE", "REFERENCES", "REGEXP", "REINDEX", "RELEASE",
        "RENAME", "REPLACE", "RESTRICT", "RETURNING", "RIGHT", "ROLLBACK", "ROW", "ROWS", "SAVEPOINT", "TABLE",
        "TEMP", "TEMPORARY", "THEN", "TIES", "TO", "TRANSACTION", "TRIGGER", "UNBOUNDED", "UNION", "UNIQUE",
        "USING", "VACUUM", "VIEW", "VIRTUAL", "WHEN", "WINDOW", "WITH", "WITHOUT",
    ];

    internal static readonly string[] Operators =
    [
        "||", "*", "/", "%", "+", "-", "<<", ">>", "&", "|", "<", "<=", ">", ">=", "=", "==", "!=", "<>",
        "~", "(", ")", ",", ";", ".", "->", "->>", "?",
    ];

    internal static readonly string[] Statements =
    [
        "SELECT {i}, {i}, {i} FROM {i} WHERE {i} = {n} AND {i} <> {s} ORDER BY {i} LIMIT {n};",
        "SELECT {i} FROM {i} WHERE {i} IS NOT NULL OR {i} LIKE {s};",
        "INSERT INTO {i} ({i}, {i}) VALUES ({n}, {s});",
        "UPDATE {i} SET {i} = {i} + {n} WHERE {i} IN ({n}, {n}, {n});",
        "DELETE FROM {i} WHERE {i} >= {n} AND ({i} * {n}) < {n};",
        "SELECT {i}.{i} AS {i} FROM {i} WHERE {i} || {s} != {s};",
    ];

    // SELECTED and FROMMER start with keywords: the identifier wins by the longest match.
    internal static readonly string[] Words =
    [
        "id", "name", "color", "price", "quantity", "orders", "customers", "status", "created_at", "SELECTED",
        "FROMMER", "total", "amount", "label", "owner", "updated", "region", "item_count", "notes", "is_active",
    ];

    /// <summary>The identifier, number and string patterns.</summary>
    internal static Pattern[] Values() =>
    [
        Pattern.New(@"[A-Za-z_][A-Za-z0-9_]*", Identifier),
        Pattern.New(@"\d+(\.\d+)?", Number),
        Pattern.New("'([^']|'')*'", String),
    ];

    /// <summary>The keyword, operator, identifier, number and string patterns.</summary>
    internal static VocabularyBuilder Vocabulary()
    {
        var builder = VocabularyBuilder.Create();
        for (var i = 0; i < Keywords.Length; ++i)
        {
            _ = builder.Literal(Keywords[i], FirstKeyword + (uint)i);
        }

        for (var i = 0; i < Operators.Length; ++i)
        {
            _ = builder.Literal(Operators[i], FirstOperator + (uint)i);
        }

        return builder.Match(Values());
    }

    internal static string Source(int statementCount)
    {
        var random = new Random(42);
        var builder = new System.Text.StringBuilder();
        for (var i = 0; i < statementCount; ++i)
        {
            var statement = Statements[random.Next(Statements.Length)];
            var rest = statement.AsSpan();
            while (rest.IndexOf('{') is var start and >= 0)
            {
                _ = builder.Append(rest[..start]);
                _ = rest[start + 1] switch
                {
                    'i' => builder.Append(Words[random.Next(Words.Length)]),
                    'n' => builder.Append(random.Next(10_000)),
                    _ => builder.Append("'text'"),
                };
                rest = rest[(start + 3)..];
            }

            _ = builder.Append(rest).Append(' ');

            _ = builder.Append("-- comment\n");
        }

        return builder.ToString();
    }
}
