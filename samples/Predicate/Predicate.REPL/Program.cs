using Lexi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Predicate.Parsing;
using Predicate.Parsing.Exceptions;
using Predicate.Parsing.Expressions;
using Predicate.REPL;
using System.Text;

using var host = Host
    .CreateDefaultBuilder(args)
    .ConfigureServices(services => services.AddParser())
    .Build();

var lexer = host.Services.GetRequiredService<Lexer>();
var parser = host.Services.GetRequiredService<Parser>();
var showTokens = false;

// UTF-8 in and out for box-drawing characters and non-ASCII input; restored on exit.
var (inputEncoding, outputEncoding) = (Console.InputEncoding, Console.OutputEncoding);
Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = Encoding.UTF8;
Console.CancelKeyPress += (_, _) => (Console.InputEncoding, Console.OutputEncoding) = (inputEncoding, outputEncoding);
Console.WriteLine("Enter a query, :tokens to toggle the token list, or an empty line to quit.");

try
{
    while (true)
    {
        Console.Write(SourcePrinter.Prompt);
        var source = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(source))
        {
            break;
        }

        if (source.Trim().Equals(":tokens", StringComparison.OrdinalIgnoreCase))
        {
            showTokens = !showTokens;
            Console.WriteLine(showTokens ? "token list on" : "token list off");
            continue;
        }

        Statement? statement = null;
        ParseException? error = null;
        try
        {
            statement = parser.Parse(source);
        }
        catch (ParseException exception)
        {
            error = exception;
        }

        var symbols = SourcePrinter.Scan(lexer, source);
        SourcePrinter.Echo(source, symbols);
        if (error is not null)
        {
            SourcePrinter.Error(source, error);
        }

        if (showTokens)
        {
            SourcePrinter.Tokens(source, symbols);
        }

        if (statement is not null)
        {
            TreePrinter.Print(statement);
        }

        Console.WriteLine();
    }
}
finally
{
    Console.InputEncoding = inputEncoding;
    Console.OutputEncoding = outputEncoding;
}
