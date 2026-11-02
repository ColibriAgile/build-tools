using BuildTools.Commands;
using BuildTools.Mcp;
using BuildTools.Mcp.Tools;
using BuildTools.Services;
using BuildTools.Validation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Spectre.Console;
using System.CommandLine;
using System.IO.Abstractions;

namespace BuildTools;

/// <summary>
/// Configuração de serviços para o projeto.
/// </summary>
public static class Startup
{
    /// <summary>
    /// Configura os serviços necessários para o projeto.
    /// </summary>
    /// <param name="services">Coleção de serviços a serem configurados.</param>
    /// <returns>A coleção de serviços configurada.</returns>
    public static IServiceCollection ConfigureServices(this IServiceCollection services)
    {
        var console = AnsiConsole.Console;
        services.AddSingleton(console);
        services.AddSingleton<IFileSystem, FileSystem>();

        // Registrar serviços dependentes antes do EmpacotadorService para que a DI consiga resolver o construtor
        services.AddSingleton<IZipService, ZipService>();
        services.AddSingleton<IManifestoService, ManifestoService>();
        services.AddSingleton<IManifestoGeradorService, ManifestoGeradorService>();
        services.AddSingleton<ILeitorManifestoService, LeitorManifestoService>();
        services.AddSingleton<IAnalisadorScriptsService, AnalisadorScriptsService>();
        services.AddSingleton<IVersaoBaseService, VersaoBaseService>();
        services.AddSingleton<IArquivoService, ArquivoService>();
        services.AddSingleton<IEmpacotadorScriptsService, EmpacotadorScriptsService>();
        services.AddSingleton<IEmpacotadorService, EmpacotadorService>();
        services.AddSingleton<EmpacotarCommand>();
        services.AddSingleton<EmpacotarScriptsCommand>();

        // Serviços de Deploy
        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
        services.AddSingleton<IDeployService, DeployService>();
        // Transient: cada consumidor (deploy e Planejamento de deploy) guarda o próprio cliente S3.
        services.AddTransient<IS3Service, S3Service>();
        services.AddSingleton<IPlanejadorDeployService, PlanejadorDeployService>();
        services.AddSingleton<IMarketplaceService, MarketplaceService>();

        services.AddSingleton<IJwtService, JwtService>();
        services.AddSingleton<HttpClient>(provider =>
        {
            var httpClient = new HttpClient();
            httpClient.Timeout = TimeSpan.FromMinutes(5); // Timeout de 5 minutos
            httpClient.DefaultRequestHeaders.Add("User-Agent", "Colibri-BuildTools/1.0");
            return httpClient;
        });
        services.AddSingleton<DeployCommand>();
        services.AddSingleton<NotificarMarketCommand>();

        // Serviços de Assinatura
        services.AddSingleton<IAssinadorArquivo, AssinadorArquivo>();
        services.AddSingleton<IAssinaturaArquivoService, AssinaturaArquivoService>();
        services.AddSingleton<AssinaturaArquivoCommand>();

        // Serviços de Geração de Arquivos .perm
        services.AddSingleton<ICriptografiaService, CriptografiaService>();
        services.AddSingleton<IGerarPermService, GerarPermService>();
        services.AddSingleton<GerarPermCommand>();

        // Serviços de Geração de Eventos
        services.AddSingleton<IGerarEventosService, GerarEventosService>();
        services.AddSingleton<GerarEventosCommand>();

        // Servidor MCP
        services.AddSingleton<IVariaveisAmbiente, VariaveisAmbiente>();
        services.AddSingleton<IServidorMcp, ServidorMcp>();
        services.AddSingleton<McpCommand>();

        // Instalação do servidor MCP nos clientes
        services.AddSingleton<IProcessoAtual, ProcessoAtual>();
        services.AddSingleton<ILocalizadorExecutavel, LocalizadorExecutavel>();
        services.AddSingleton<IExecutorProcessos, ExecutorProcessos>();
        services.AddSingleton<IInstaladorMcpService, InstaladorMcpService>();
        services.AddSingleton<McpInstalarCommand>();
        services.AddSingleton<McpRemoverCommand>();

        var silenciosoOption = new Option<bool>("--silencioso", "-sl")
        {
            Description = "Executa o comando de forma silenciosa, exibindo apenas erros. (global)",
            Recursive = true
        };

        var semCorOption = new Option<bool>("--sem-cor", "-sc")
        {
            Description = "Desabilita cores ANSI na saída. (global)",
            Recursive = true
        };

        var resumoOption = new Option<string>("--resumo", "-r")
        {
            Description = "Exibe um resumo no formato especificado ao final. Opções: nenhum (padrão), markdown, console. (global)",
            Recursive = true
        };

        var ambienteOption = AmbienteValidator.CriarOpcaoAmbiente();

        services.AddKeyedSingleton("silencioso", silenciosoOption);
        services.AddKeyedSingleton("semCor", semCorOption);
        services.AddKeyedSingleton("resumo", resumoOption);
        services.AddKeyedSingleton("ambiente", ambienteOption);

        return services;
    }

    /// <summary>
    /// Configura todos os comandos para a aplicação.
    /// </summary>
    /// <param name="serviceProvider">
    /// O provedor de serviços a ser utilizado para resolver dependências.
    /// </param>
    /// <returns>
    /// O comando raiz configurado com todos os comandos e opções globais.
    /// </returns>
    public static RootCommand ConfigureCommands(this IServiceProvider serviceProvider)
    {
        var rootCommand = new RootCommand("Colibri BuildTools - Empacotador de soluções");

        var silenciosoOption = serviceProvider.GetRequiredKeyedService<Option<bool>>("silencioso");
        var semCorOption = serviceProvider.GetRequiredKeyedService<Option<bool>>("semCor");
        var resumoOption = serviceProvider.GetRequiredKeyedService<Option<string>>("resumo");

        rootCommand.Add(silenciosoOption);
        rootCommand.Add(semCorOption);
        rootCommand.Add(resumoOption);

        var empacotarCommand = serviceProvider.GetRequiredService<EmpacotarCommand>();
        var empacotarScriptsCommand = serviceProvider.GetRequiredService<EmpacotarScriptsCommand>();
        var deployCommand = serviceProvider.GetRequiredService<DeployCommand>();
        var notificarMarketCommand = serviceProvider.GetRequiredService<NotificarMarketCommand>();
        var assinaturaArquivoCommand = serviceProvider.GetRequiredService<AssinaturaArquivoCommand>();
        var gerarPermCommand = serviceProvider.GetRequiredService<GerarPermCommand>();
        var gerarEventosCommand = serviceProvider.GetRequiredService<GerarEventosCommand>();
        var mcpCommand = serviceProvider.GetRequiredService<McpCommand>();
        var mcpInstalarCommand = serviceProvider.GetRequiredService<McpInstalarCommand>();
        var mcpRemoverCommand = serviceProvider.GetRequiredService<McpRemoverCommand>();

        rootCommand.Add(empacotarCommand);
        rootCommand.Add(empacotarScriptsCommand);
        rootCommand.Add(deployCommand);
        rootCommand.Add(notificarMarketCommand);
        rootCommand.Add(assinaturaArquivoCommand);
        rootCommand.Add(gerarPermCommand);
        rootCommand.Add(gerarEventosCommand);
        rootCommand.Add(mcpCommand);
        rootCommand.Add(mcpInstalarCommand);
        rootCommand.Add(mcpRemoverCommand);

        return rootCommand;
    }

    /// <summary>
    /// Configura o modo MCP sobre os serviços do BuildTools: console roteado, executor das Tools e servidor stdio.
    /// </summary>
    /// <param name="services">Coleção já configurada por <see cref="ConfigureServices"/>.</param>
    /// <param name="opcoes">Opções definidas por quem inicia o servidor.</param>
    /// <param name="consolePadrao">Console usado fora das chamadas de Tool (stderr).</param>
    /// <returns>A coleção de serviços configurada.</returns>
    public static IServiceCollection ConfigureMcp(this IServiceCollection services, OpcoesServidorMcp opcoes, IAnsiConsole consolePadrao)
    {
        var consoleRoteado = new ConsoleRoteado(consolePadrao);
        services.Replace(ServiceDescriptor.Singleton<IAnsiConsole>(consoleRoteado));
        services.AddSingleton(consoleRoteado);
        services.AddSingleton(opcoes);
        services.AddSingleton<ExecutorTool>();
        services.AddSingleton<LeitorSegredosMcp>();

        services.AddLogging
        (
            static builder => builder
                .AddConsole(static o => o.LogToStandardErrorThreshold = LogLevel.Trace)
                .SetMinimumLevel(LogLevel.Warning)
        );

        var opcoesJson = McpJsonContext.CriarOpcoesServidor();

        services.AddMcpServer()
            .WithStdioServerTransport()
            .WithTools<EmpacotarTool>(opcoesJson)
            .WithTools<EmpacotarScriptsTool>(opcoesJson)
            .WithTools<GerarPermTool>(opcoesJson)
            .WithTools<GerarEventosTool>(opcoesJson)
            .WithTools<AssinarTool>(opcoesJson)
            .WithTools<ValidarAssinaturaTool>(opcoesJson)
            .WithTools<DeployTool>(opcoesJson)
            .WithTools<NotificarMarketTool>(opcoesJson)
            .WithTools<PlanejarDeployTool>(opcoesJson)
            .WithTools<LerManifestoTool>(opcoesJson)
            .WithTools<ValidarScriptsTool>(opcoesJson);

        return services;
    }
}
