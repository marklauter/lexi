using Lexi;
using Math.Parsing;
using Math.Parsing.Exceptions;
using Math.Parsing.Expressions;
using Math.REPL;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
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
Console.WriteLine("Enter an expression, :tokens to toggle the token list, or an empty line to quit.");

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

        Expression? expression = null;
        ParseException? error = null;
        try
        {
            expression = parser.Parse(source);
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

        if (expression is not null)
        {
            TreePrinter.Print(expression);
        }

        Console.WriteLine();
    }
}
finally
{
    Console.InputEncoding = inputEncoding;
    Console.OutputEncoding = outputEncoding;
}
