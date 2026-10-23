using BuildTools.Commands;
using BuildTools.Mcp;
using BuildTools.Services;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;
using Spectre.Console;
using System.Diagnostics.CodeAnalysis;

namespace BuildTools.Testes;

[ExcludeFromCodeCoverage]
public sealed class StartupTestes
{
    [Fact]
    public void ConfigureServices_DeveRegistrarServicosEsperados()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.ConfigureServices();
        var provider = services.BuildServiceProvider();

        // Assert
        provider.GetService<IFileSystem>().ShouldNotBeNull();
        provider.GetService<IEmpacotadorService>().ShouldNotBeNull();
        provider.GetService<EmpacotarCommand>().ShouldNotBeNull();
        provider.GetService<EmpacotarScriptsCommand>().ShouldNotBeNull();
        provider.GetService<IEmpacotadorScriptsService>().ShouldNotBeNull();
        provider.GetService<IZipService>().ShouldNotBeNull();
        provider.GetService<IManifestoService>().ShouldNotBeNull();
        provider.GetService<IArquivoService>().ShouldNotBeNull();
        provider.GetService<IManifestoGeradorService>().ShouldNotBeNull();
        provider.GetService<IAnsiConsole>().ShouldNotBeNull();
        provider.GetService<IInstaladorMcpService>().ShouldNotBeNull();
        provider.GetService<McpInstalarCommand>().ShouldNotBeNull();
        provider.GetService<McpRemoverCommand>().ShouldNotBeNull();
    }

    [Fact]
    public void ConfigureRootCommand_DeveAdicionarOpcoesGlobais()
    {
        // Arrange
        var serviceProvider = new ServiceCollection()
            .ConfigureServices()
            .BuildServiceProvider();

        // Act
        var rootCommand = serviceProvider.ConfigureCommands();

        // Assert
        rootCommand.ShouldNotBeNull();
        rootCommand.Options.Count.ShouldBe(5);
        rootCommand.Options.ShouldContain(static o => o.Name == "--silencioso");
        rootCommand.Options.ShouldContain(static o => o.Name == "--sem-cor");
        rootCommand.Options.ShouldContain(static o => o.Name == "--resumo");
        rootCommand.Children.ShouldContain(static c => c is EmpacotarCommand);
        rootCommand.Children.ShouldContain(static c => c is EmpacotarScriptsCommand);
        rootCommand.Children.ShouldContain(static c => c is McpCommand);
        rootCommand.Children.ShouldContain(static c => c is McpInstalarCommand);
        rootCommand.Children.ShouldContain(static c => c is McpRemoverCommand);
    }

    [Fact]
    public void ConfigureMcp_DeveRotearConsoleERegistrarServidor()
    {
        // Arrange
        var services = new ServiceCollection().ConfigureServices();

        // Act
        services.ConfigureMcp(new OpcoesServidorMcp(false), new Spectre.Console.Testing.TestConsole());
        var provider = services.BuildServiceProvider();

        // Assert
        provider.GetRequiredService<IAnsiConsole>().ShouldBeOfType<ConsoleRoteado>();
        provider.GetRequiredService<IAnsiConsole>().ShouldBeSameAs(provider.GetRequiredService<ConsoleRoteado>());
        provider.GetRequiredService<OpcoesServidorMcp>().PermitirProducao.ShouldBeFalse();
        provider.GetService<ExecutorTool>().ShouldNotBeNull();
        provider.GetService<McpServer>().ShouldNotBeNull();
    }
}
