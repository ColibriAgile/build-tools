using BuildTools.Commands;
using BuildTools.Models;
using BuildTools.Services;
using Spectre.Console.Testing;
using System.CommandLine;
using System.Diagnostics.CodeAnalysis;

namespace BuildTools.Testes.Commands;

[ExcludeFromCodeCoverage]
public sealed class EmpacotarScriptsCommandTestes
{
    private readonly IFileSystem _fileSystem = Substitute.For<IFileSystem>();
    private readonly TestConsole _console = new();
    private readonly IEmpacotadorScriptsService _service;
    private readonly Option<bool> _silenciosoOption = new("--silencioso", "-s") { Recursive = true };
    private readonly Option<bool> _semCorOption = new("--sem-cor", "-sc") { Recursive = true };
    private readonly Option<string> _resumoOption = new("--resumo", "-r") { Recursive = true };
    private readonly RootCommand _rootCommand = new("Colibri BuildTools - Empacotador de soluções");

    public EmpacotarScriptsCommandTestes()
    {
        _service = Substitute.For<IEmpacotadorScriptsService>();
        var cmd = new EmpacotarScriptsCommand(_silenciosoOption, _semCorOption, _resumoOption, _fileSystem, _console, _service);
        _rootCommand.Add(_resumoOption);
        _rootCommand.Add(_silenciosoOption);
        _rootCommand.Add(_semCorOption);
        _rootCommand.Add(cmd);
    }

    [Fact]
    public async Task InvokeAsync_QuandoProcessarEmpacotamentoLancaExcecao_DeveExibirErro()
    {
        // Arrange
        const string PASTA_ORIGEM = @"C:\pasta";
        const string PASTA_MANIFESTO = @"C:\pasta_manifesto";
        const string PASTA_SAIDA = @"C:\saida";
        _fileSystem.Directory.Exists(PASTA_ORIGEM).Returns(true);
        _fileSystem.Directory.CreateDirectory(PASTA_SAIDA).Returns(Substitute.For<IDirectoryInfo>());
        _service.Empacotar(PASTA_ORIGEM, PASTA_MANIFESTO, PASTA_SAIDA, true, false).Returns(static _ => throw new Exception("Falha interna"));

        // Act
        var result = await _rootCommand.Parse(["empacotar_scripts", "--pasta", PASTA_ORIGEM, "--pasta-manifesto", PASTA_MANIFESTO, "--saida", PASTA_SAIDA]).InvokeAsync();

        // Assert
        result.ShouldNotBe(0);
        _console.Output.ShouldContain("ERROR");
    }

    [Fact]
    public async Task InvokeAsync_QuandoResumoTrue_DeveExibirResumoMarkdown()
    {
        // Arrange
        const string PASTA_ORIGEM = @"C:\pasta";
        const string PASTA_MANIFESTO = @"C:\pasta_manifesto";
        const string PASTA_SAIDA = @"C:\saida";

        var resultado = new EmpacotamentoScriptResultado
        (
            ["arquivo1.sql", "arquivo2.sql"],
            [("_scripts01.zip", "scripts.zip")],
            CaminhoPacote: @"C:\saida\pacote.cmpkg",
            CaminhoManifestoDat: @"C:\pasta_manifesto\manifesto.dat"
        );

        _service.Empacotar(PASTA_ORIGEM, PASTA_MANIFESTO, PASTA_SAIDA, true, false).Returns(resultado);
        _fileSystem.Directory.GetCurrentDirectory().Returns(PASTA_ORIGEM);

        // Act
        var result = await _rootCommand.Parse(["empacotar_scripts", "--pasta", PASTA_ORIGEM, "--pasta-manifesto", PASTA_MANIFESTO, "--saida", PASTA_SAIDA, "--resumo", "markdown"]).InvokeAsync();

        // Assert
        result.ShouldBe(0);
        _console.Output.ShouldContain("## Resumo dos pacotes gerados");
    }

    [Fact]
    public async Task InvokeAsync_QuandoResumoTrue_DeveExibirResumoConsole()
    {
        // Arrange
        const string PASTA_ORIGEM = @"C:\pasta";
        const string PASTA_MANIFESTO = @"C:\pasta_manifesto";
        const string PASTA_SAIDA = @"C:\saida";

        var resultado = new EmpacotamentoScriptResultado
        (
            ["_01scriptsSqlServer.zip", "scriptsPgSql.zip"],
            [("_01scriptsSqlServer.zip", "scriptsSqlServer.zip")],
            CaminhoPacote: @"C:\saida\pacote.cmpkg",
            CaminhoManifestoDat: @"C:\pasta_manifesto\manifesto.dat"
        );

        _service.Empacotar(PASTA_ORIGEM, PASTA_MANIFESTO, PASTA_SAIDA, true, false).Returns(resultado);
        _fileSystem.Directory.GetCurrentDirectory().Returns(PASTA_ORIGEM);

        // Act
        var result = await _rootCommand.Parse(["empacotar_scripts", "--pasta", PASTA_ORIGEM, "--pasta-manifesto", PASTA_MANIFESTO, "--saida", PASTA_SAIDA, "--resumo", "console"]).InvokeAsync();

        // Assert
        result.ShouldBe(0);
        _console.Output.ShouldContain("Resumo dos pacotes gerados");
        _console.Output.ShouldContain("scriptsPgSql.zip");
        _console.Output.ShouldContain("scriptsSqlServer.zip");
    }

    [Fact]
    public async Task InvokeAsync_QuandoSilenciosoTrue_NaoDeveExibirMensagens()
    {
        // Arrange
        const string PASTA_ORIGEM = @"C:\pasta";
        const string PASTA_MANIFESTO = @"C:\pasta_manifesto";
        const string PASTA_SAIDA = @"C:\saida";

        var resultado = new EmpacotamentoScriptResultado
        (
            ["_01scriptsSqlServer.zip", "scriptsPgSql.zip"],
            [("_01scriptsSqlServer.zip", "scriptsSqlServer.zip")],
            CaminhoPacote: @"C:\saida\pacote.cmpkg",
            CaminhoManifestoDat: @"C:\pasta_manifesto\manifesto.dat"
        );

        _service.Empacotar(PASTA_ORIGEM, PASTA_MANIFESTO, PASTA_SAIDA, true, true).Returns(resultado);
        _fileSystem.Directory.GetCurrentDirectory().Returns(PASTA_ORIGEM);

        // Act
        var result = await _rootCommand.Parse
        (
            [
                "empacotar_scripts",
                "--pasta",
                PASTA_ORIGEM,
                "--pasta-manifesto",
                PASTA_MANIFESTO,
                "--saida",
                PASTA_SAIDA,
                "--silencioso",
                "true"
            ]
        ).InvokeAsync();

        // Assert
        result.ShouldBe(0);
        _console.Output.ShouldNotContain("INFO");
        _console.Output.ShouldNotContain("SUCCESS");
    }

    [Fact]
    public async Task InvokeAsync_QuandoSemCorTrue_DeveDesabilitarAnsiConsole()
    {
        // Arrange
        const string PASTA_ORIGEM = @"C:\pasta";
        const string PASTA_MANIFESTO = @"C:\pasta_manifesto";
        const string PASTA_SAIDA = @"C:\saida";

        var resultado = new EmpacotamentoScriptResultado
        (
            ["_01scriptsSqlServer.zip", "scriptsPgSql.zip"],
            [("_01scriptsSqlServer.zip", "scriptsSqlServer.zip")],
            CaminhoPacote: @"C:\saida\pacote.cmpkg",
            CaminhoManifestoDat: @"C:\pasta_manifesto\manifesto.dat"
        );

        _service.Empacotar(PASTA_ORIGEM, PASTA_MANIFESTO, PASTA_SAIDA, true, false).Returns(resultado);
        _fileSystem.Directory.GetCurrentDirectory().Returns(PASTA_ORIGEM);

        // Act
        var result = await _rootCommand.Parse
        (
            [
                "empacotar_scripts",
                "--pasta",
                PASTA_ORIGEM,
                "--pasta-manifesto",
                PASTA_MANIFESTO,
                "--saida",
                PASTA_SAIDA,
                "--sem-cor",
                "true"
            ]
        ).InvokeAsync();

        // Assert
        result.ShouldBe(0);
        _console.Profile.Capabilities.Ansi.ShouldBeFalse();
    }

    [Fact]
    public async Task InvokeAsync_QuandoVersaoEspecificada_DevePassarVersaoParaServico()
    {
        // Arrange
        const string PASTA_ORIGEM = @"C:\pasta";
        const string PASTA_MANIFESTO = @"C:\pasta_manifesto";
        const string PASTA_SAIDA = @"C:\saida";
        const string VERSAO = "1.2.3";
        var resultado = new EmpacotamentoScriptResultado([], [], @"C:\saida\pacote.cmpkg", @"C:\manifesto\manifesto.dat");
        _service.Empacotar(PASTA_ORIGEM, PASTA_MANIFESTO, PASTA_SAIDA, true, false, VERSAO).Returns(resultado);

        // Act
        var result = await _rootCommand.Parse(["empacotar_scripts", "--pasta", PASTA_ORIGEM, "--pasta-manifesto", PASTA_MANIFESTO, "--saida", PASTA_SAIDA, "--versao", VERSAO]).InvokeAsync();

        // Assert
        result.ShouldBe(0);
        _service.Received(1).Empacotar(PASTA_ORIGEM, PASTA_MANIFESTO, PASTA_SAIDA, true, false, VERSAO);
    }

    [Fact]
    public async Task InvokeAsync_QuandoVersaoNaoEspecificada_DevePassarNullParaServico()
    {
        // Arrange
        const string PASTA_ORIGEM = @"C:\pasta";
        const string PASTA_MANIFESTO = @"C:\pasta_manifesto";
        const string PASTA_SAIDA = @"C:\saida";
        var resultado = new EmpacotamentoScriptResultado([], [], @"C:\saida\pacote.cmpkg", @"C:\manifesto\manifesto.dat");
        _service.Empacotar(PASTA_ORIGEM, PASTA_MANIFESTO, PASTA_SAIDA, true, false, null).Returns(resultado);

        // Act
        var result = await _rootCommand.Parse(["empacotar_scripts", "--pasta", PASTA_ORIGEM, "--pasta-manifesto", PASTA_MANIFESTO, "--saida", PASTA_SAIDA]).InvokeAsync();

        // Assert
        result.ShouldBe(0);
        _service.Received(1).Empacotar(PASTA_ORIGEM, PASTA_MANIFESTO, PASTA_SAIDA, true, false, null);
    }
}
