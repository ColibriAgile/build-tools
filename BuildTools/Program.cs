using System.CommandLine;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;

[assembly: InternalsVisibleTo("BuildTools.Testes")]

namespace BuildTools;

[ExcludeFromCodeCoverage]
file static class Program
{
    private static async Task Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        
        var rootCommand = new ServiceCollection()
            .ConfigureServices()
            .BuildServiceProvider()
            .ConfigureCommands();

        CommandLineConfiguration config = new(rootCommand)
        {
            EnableDefaultExceptionHandler = true
        };

        var exitCode = await config
            .Parse(args)
            .InvokeAsync()
            .ConfigureAwait(false);

        if (Debugger.IsAttached)
        {
            Console.WriteLine("Digite qualquer tecla para sair...");
            Console.Read();
        }

        Environment.Exit(exitCode);
    }
}