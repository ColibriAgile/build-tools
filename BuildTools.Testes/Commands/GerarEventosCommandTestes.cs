using BuildTools.Commands;
using BuildTools.Models;
using BuildTools.Services;
using Spectre.Console.Testing;
using System.CommandLine;
using System.Diagnostics.CodeAnalysis;

namespace BuildTools.Testes.Commands;

[ExcludeFromCodeCoverage]
public sealed class GerarEventosCommandTestes
{
    private readonly IGerarEventosService _gerarEventosService = Substitute.For<IGerarEventosService>();
    private readonly TestConsole _console = new();
    private readonly Option<bool> _silenciosoOption = new("--silencioso", "-s") { Recursive = true };
    private readonly Option<bool> _semCorOption = new("--sem-cor", "-sc") { Recursive = true };
    private readonly Option<string> _resumoOption = new("--resumo", "-r") { Recursive = true };
    private readonly RootCommand _rootCommand = new("Colibri BuildTools - Empacotador de soluções");

    public GerarEventosCommandTestes()
    {
        var cmd = new GerarEventosCommand(_silenciosoOption, _semCorOption, _resumoOption, _gerarEventosService, _console);
        _rootCommand.Add(cmd);
        _rootCommand.Add(_resumoOption);
        _rootCommand.Add(_silenciosoOption);
        _rootCommand.Add(_semCorOption);
    }

    [Fact]
    public async Task InvokeAsync_QuandoGeracaoComSucesso_DeveExibirMensagemDeSucesso()
    {
        // Arrange
        var sourceFolders = new[] { @"C:\fonte1", @"C:\fonte2" };
        const string TARGET_FILE = @"C:\saida\eventos.json";

        var eventosEncontrados = new Dictionary<string, IReadOnlyList<string>>
        {
            { "EventoTeste", new List<string> { "Evento1", "Evento2" }.AsReadOnly() },
            { "EventoSistema", new List<string> { "Iniciou", "Parou" }.AsReadOnly() }
        };

        var arquivosProcessados = new List<string> { @"C:\fonte1\eventos.eventos.pas", @"C:\fonte2\sistema.eventos.pas" };
        var pastasVerificadas = new List<string> { @"C:\fonte1", @"C:\fonte2" };

        _gerarEventosService.GerarEventosJson(Arg.Any<IReadOnlyList<string>>(), TARGET_FILE)
            .Returns(new GerarEventosResultado(TARGET_FILE, eventosEncontrados, arquivosProcessados, pastasVerificadas));

        // Act
        var result = await _rootCommand.Parse
        ([
            "gerar-eventos",
            "--source-folders", sourceFolders[0],
            "--source-folders", sourceFolders[1],
            "--target-file", TARGET_FILE
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBe(0);
        _console.Output.ShouldContain("Iniciando geração do arquivo eventos.json");
        _console.Output.ShouldContain("Geração concluída");
        _console.Output.ShouldContain("Total de tipos de eventos encontrados: 2");
        _console.Output.ShouldContain("Total de arquivos processados: 2");

        _gerarEventosService.Received(1).GerarEventosJson(
            Arg.Is<IReadOnlyList<string>>(list => list.Count == 2 && list.Contains(@"C:\fonte1") && list.Contains(@"C:\fonte2")),
            TARGET_FILE
        );
    }

    [Fact]
    public async Task InvokeAsync_ComParametroSilencioso_NaoDeveExibirMensagensDeLog()
    {
        // Arrange
        var sourceFolders = new[] { @"C:\fonte" };
        const string TARGET_FILE = @"C:\saida\eventos.json";

        var eventosEncontrados = new Dictionary<string, IReadOnlyList<string>>();
        var arquivosProcessados = new List<string>();
        var pastasVerificadas = new List<string> { @"C:\fonte" };

        _gerarEventosService.GerarEventosJson(Arg.Any<IReadOnlyList<string>>(), TARGET_FILE)
            .Returns(new GerarEventosResultado(TARGET_FILE, eventosEncontrados, arquivosProcessados, pastasVerificadas));

        // Act
        var result = await _rootCommand.Parse
        ([
            "gerar-eventos",
            "--source-folders", sourceFolders[0],
            "--target-file", TARGET_FILE,
            "--silencioso"
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBe(0);
        _console.Output.ShouldNotContain("Iniciando geração");
        _console.Output.ShouldNotContain("Geração concluída");
    }

    [Fact]
    public async Task InvokeAsync_ComResumoConsole_DeveExibirResumoNoConsole()
    {
        // Arrange
        var sourceFolders = new[] { @"C:\fonte" };
        const string TARGET_FILE = @"C:\saida\eventos.json";

        var eventosEncontrados = new Dictionary<string, IReadOnlyList<string>>
        {
            { "EventoTeste", new List<string> { "Evento1", "Evento2" }.AsReadOnly() }
        };

        var arquivosProcessados = new List<string> { @"C:\fonte\eventos.eventos.pas" };
        var pastasVerificadas = new List<string> { @"C:\fonte" };

        _gerarEventosService.GerarEventosJson(Arg.Any<IReadOnlyList<string>>(), TARGET_FILE)
            .Returns(new GerarEventosResultado(TARGET_FILE, eventosEncontrados, arquivosProcessados, pastasVerificadas));

        // Act
        var result = await _rootCommand.Parse
        ([
            "gerar-eventos",
            "--source-folders", sourceFolders[0],
            "--target-file", TARGET_FILE,
            "--resumo", "console"
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBe(0);
        _console.Output.ShouldContain("Resumo da Geração do Arquivo eventos.json");
        _console.Output.ShouldContain("EventoTeste");
        _console.Output.ShouldContain("Pastas verificadas");
    }

    [Fact]
    public async Task InvokeAsync_ComResumoMarkdown_DeveExibirResumoEmMarkdown()
    {
        // Arrange
        var sourceFolders = new[] { @"C:\fonte" };
        const string TARGET_FILE = @"C:\saida\eventos.json";

        var eventosEncontrados = new Dictionary<string, IReadOnlyList<string>>
        {
            { "EventoTeste", new List<string> { "Evento1" }.AsReadOnly() }
        };

        var arquivosProcessados = new List<string> { @"C:\fonte\eventos.eventos.pas" };
        var pastasVerificadas = new List<string> { @"C:\fonte" };

        _gerarEventosService.GerarEventosJson(Arg.Any<IReadOnlyList<string>>(), TARGET_FILE)
            .Returns(new GerarEventosResultado(TARGET_FILE, eventosEncontrados, arquivosProcessados, pastasVerificadas));

        // Act
        var result = await _rootCommand.Parse
        ([
            "gerar-eventos",
            "--source-folders", sourceFolders[0],
            "--target-file", TARGET_FILE,
            "--resumo", "markdown"
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBe(0);
        _console.Output.ShouldContain("# Resumo da Geração do Arquivo eventos.json");
        _console.Output.ShouldContain("| Tipo de Evento | Quantidade | Eventos |");
    }

    [Fact]
    public async Task InvokeAsync_QuandoOcorreExcecao_DeveExibirMensagemDeErro()
    {
        // Arrange
        var sourceFolders = new[] { @"C:\fonte" };
        const string TARGET_FILE = @"C:\saida\eventos.json";

        _gerarEventosService
            .When(x => x.GerarEventosJson(Arg.Any<IReadOnlyList<string>>(), Arg.Any<string>()))
            .Do(x => throw new InvalidOperationException("Erro de teste"));

        // Act
        var result = await _rootCommand.Parse
        ([
            "gerar-eventos",
            "--source-folders", sourceFolders[0],
            "--target-file", TARGET_FILE
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotBe(0);
        _console.Output.ShouldContain("ERROR");
        _console.Output.ShouldContain("Erro de teste");
        _console.Output.ShouldContain("Erro de teste");
    }

    [Fact]
    public async Task InvokeAsync_ComSourceFoldersComVirgula_DeveProcessarCorretamente()
    {
        // Arrange
        const string SOURCE_FOLDERS_COM_VIRGULA = @"C:\fonte1,C:\fonte2,C:\fonte3";
        const string TARGET_FILE = @"C:\saida\eventos.json";

        var eventosEncontrados = new Dictionary<string, IReadOnlyList<string>>();
        var arquivosProcessados = new List<string>();
        var pastasVerificadas = new List<string> { @"C:\fonte1", @"C:\fonte2", @"C:\fonte3" };

        _gerarEventosService.GerarEventosJson(Arg.Any<IReadOnlyList<string>>(), TARGET_FILE)
            .Returns(new GerarEventosResultado(TARGET_FILE, eventosEncontrados, arquivosProcessados, pastasVerificadas));

        // Act
        var result = await _rootCommand.Parse
        ([
            "gerar-eventos",
            "--source-folders", SOURCE_FOLDERS_COM_VIRGULA,
            "--target-file", TARGET_FILE
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBe(0);
        _gerarEventosService.Received(1).GerarEventosJson(
            Arg.Is<IReadOnlyList<string>>(list => 
                list.Count == 3 && 
                list.Contains(@"C:\fonte1") && 
                list.Contains(@"C:\fonte2") && 
                list.Contains(@"C:\fonte3")),
            TARGET_FILE
        );
    }

    [Fact]
    public async Task InvokeAsync_ComParametroSemCor_DeveDesabilitarCoresAnsi()
    {
        // Arrange
        var sourceFolders = new[] { @"C:\fonte" };
        const string TARGET_FILE = @"C:\saida\eventos.json";

        var eventosEncontrados = new Dictionary<string, IReadOnlyList<string>>();
        var arquivosProcessados = new List<string>();
        var pastasVerificadas = new List<string> { @"C:\fonte" };

        _gerarEventosService.GerarEventosJson(Arg.Any<IReadOnlyList<string>>(), TARGET_FILE)
            .Returns(new GerarEventosResultado(TARGET_FILE, eventosEncontrados, arquivosProcessados, pastasVerificadas));

        // Act
        var result = await _rootCommand.Parse
        ([
            "gerar-eventos",
            "--source-folders", sourceFolders[0],
            "--target-file", TARGET_FILE,
            "--sem-cor"
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBe(0);
        _console.Profile.Capabilities.Ansi.ShouldBeFalse();
    }
}
