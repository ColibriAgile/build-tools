using BuildTools.Commands;
using BuildTools.Models;
using BuildTools.Services;
using Spectre.Console.Testing;
using System.CommandLine;
using System.Diagnostics.CodeAnalysis;

namespace BuildTools.Testes.Commands;

[ExcludeFromCodeCoverage]
public sealed class EmpacotarCommandTestes
{
    private readonly IEmpacotadorService _empacotadorService = Substitute.For<IEmpacotadorService>();
    private readonly TestConsole _console = new();
    private readonly Option<bool> _silenciosoOption = new("--silencioso", "-s") { Recursive = true };
    private readonly Option<bool> _semCorOption = new("--sem-cor", "-sc") { Recursive = true };
    private readonly Option<string> _resumoOption = new("--resumo", "-r") { Recursive = true };
    private readonly RootCommand _rootCommand = new("Colibri BuildTools - Empacotador de soluções");

    public EmpacotarCommandTestes()
    {
        var cmd = new EmpacotarCommand(_silenciosoOption, _semCorOption, _resumoOption, _empacotadorService, _console);
        _rootCommand.Add(cmd);
        _rootCommand.Add(_resumoOption);
        _rootCommand.Add(_silenciosoOption);
        _rootCommand.Add(_semCorOption);
    }

    [Fact]
    public async Task InvokeAsync_QuandoEmpacotamentoComSucesso_DeveExibirMensagemDeSucesso()
    {
        // Arrange
        const string PASTA = @"C:\pasta";
        const string SAIDA = @"C:\saida";
        const string CAMINHO_PACOTE = @"C:\saida\pacote.zip";

        _empacotadorService.Empacotar(PASTA, SAIDA, Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<string>())
            .Returns(new EmpacotamentoResultado(CAMINHO_PACOTE, @"c:\saida\manifesto.dat", [
                new ArquivoIncluido("manifesto.dat", 1024),
                new ArquivoIncluido("arquivo1.txt", 2048)
            ]));

        // Act
        var result = await _rootCommand.Parse
        ([
            "empacotar",
            "--pasta", PASTA,
            "--saida", SAIDA
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBe(0);
        _console.Output.ShouldContain("SUCCESS");
        _console.Output.ShouldContain(CAMINHO_PACOTE);
    }

    [Fact]
    public async Task InvokeAsync_QuandoEmpacotamentoFalha_DeveExibirMensagemDeErro()
    {
        // Arrange
        const string PASTA = @"C:\pasta";
        const string SAIDA = @"C:\saida";

        _empacotadorService.Empacotar(PASTA, SAIDA, Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<string>())
            .Returns(static _ => throw new Exception("Falha ao empacotar"));

        // Act
        var result = await _rootCommand.Parse
        ([
            "empacotar",
            "--pasta", PASTA,
            "--saida", SAIDA
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotBe(0);
        _console.Output.ShouldContain("ERROR");
        _console.Output.ShouldContain("Falha ao empacotar");
    }

    [Fact]
    public async Task InvokeAsync_QuandoResumoTrue_DeveExibirResumoMarkdown()
    {
        // Arrange
        const string PASTA = @"C:\pasta";
        const string SAIDA = @"C:\saida";
        const string CAMINHO_PACOTE = @"C:\saida\pacote.zip";

        _empacotadorService.Empacotar(PASTA, SAIDA, Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<string>())
            .Returns(new EmpacotamentoResultado(CAMINHO_PACOTE, @"c:\saida\manifesto.dat", [
                new ArquivoIncluido("manifesto.dat", 1024),
                new ArquivoIncluido("arquivo1.txt", 2048)
            ]));

        // Act
        var result = await _rootCommand.Parse
        ([
            "empacotar",
            "--pasta", PASTA,
            "--saida", SAIDA,
            "--resumo", "markdown"
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBe(0);
        _console.Output.ShouldContain("Resumo do empacotamento");
        _console.Output.ShouldContain(CAMINHO_PACOTE);
    }

    [Fact]
    public async Task InvokeAsync_QuandoSilenciosoTrue_NaoDeveExibirMensagensDeInfoOuSucesso()
    {
        // Arrange
        const string PASTA = @"C:\pasta";
        const string SAIDA = @"C:\saida";
        const string CAMINHO_PACOTE = @"C:\saida\pacote.zip";

        _empacotadorService.Empacotar(PASTA, SAIDA, Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>())
            .Returns(new EmpacotamentoResultado(CAMINHO_PACOTE, @"c:\saida\manifesto.dat", [
                new ArquivoIncluido("manifesto.dat", 1024),
                new ArquivoIncluido("arquivo1.txt", 2048)
            ]));

        // Act
        var result = await _rootCommand.Parse
        ([
            "empacotar",
            "--pasta", PASTA,
            "--saida", SAIDA,
            "--silencioso", "true"
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBe(0);
        _console.Output.ShouldNotContain("INFO");
        _console.Output.ShouldNotContain("SUCCESS");
    }

    [Fact]
    public async Task InvokeAsync_QuandoSemCorTrue_DeveDesabilitarAnsiConsole()
    {
        // Arrange
        const string PASTA = @"C:\pasta";
        const string SAIDA = @"C:\saida";
        const string CAMINHO_PACOTE = @"C:\saida\pacote.zip";

        _empacotadorService.Empacotar(PASTA, SAIDA, Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>())
            .Returns(new EmpacotamentoResultado(CAMINHO_PACOTE, @"c:\saida\manifesto.dat", [
                new ArquivoIncluido("manifesto.dat", 1024),
                new ArquivoIncluido("arquivo1.txt", 2048)
            ]));

        // Act
        var result = await _rootCommand.Parse
        ([
            "empacotar",
            "--pasta", PASTA,
            "--saida", SAIDA,
            "--sem-cor", "true"
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBe(0);
        _console.Output.ShouldContain("SUCCESS");
        _console.Profile.Capabilities.Ansi.ShouldBeFalse();
    }

    [Fact]
    public async Task InvokeAsync_QuandoResumoConsole_DeveExibirResumoConsole()
    {
        // Arrange
        const string PASTA = @"C:\pasta";
        const string SAIDA = @"C:\saida";
        const string CAMINHO_PACOTE = @"C:\saida\pacote.cmpkg";

        _empacotadorService.Empacotar(PASTA, SAIDA, Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>())
            .Returns(new EmpacotamentoResultado(CAMINHO_PACOTE, @"c:\saida\manifesto.dat", 
            [
                new ArquivoIncluido("manifesto.dat", 1024),
                new ArquivoIncluido("arquivo1.txt", 2048),
                new ArquivoIncluido("dados.csv", 4096)
            ]));

        // Act
        var result = await _rootCommand.Parse
        ([
            "empacotar",
            "--pasta", PASTA,
            "--saida", SAIDA,
            "--resumo", "console"
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBe(0);
        _console.Output.ShouldContain("Resumo do Empacotamento");
        _console.Output.ShouldContain("Pacote Gerado");
        _console.Output.ShouldContain("Arquivos Incluídos");
        _console.Output.ShouldContain("pacote.cmpkg");
        _console.Output.ShouldContain("manifesto.dat");
        _console.Output.ShouldContain("arquivo1.txt");
        _console.Output.ShouldContain("dados.csv");
    }

    [Fact]
    public async Task InvokeAsync_QuandoParametroScriptsInformado_DevePassarParaServico()
    {
        // Arrange
        const string PASTA = @"C:\pasta";
        const string SAIDA = @"C:\saida";
        const string SCRIPTS = @"C:\scripts";
        const string CAMINHO_PACOTE = @"C:\saida\pacote.zip";

        _empacotadorService.Empacotar(PASTA, SAIDA, Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), SCRIPTS)
            .Returns(new EmpacotamentoResultado(CAMINHO_PACOTE, @"c:\saida\manifesto.dat", 
            [
                new ArquivoIncluido("manifesto.dat", 1024),
                new ArquivoIncluido("scripts_1.zip", 8192)
            ]));

        // Act
        var result = await _rootCommand.Parse
        ([
            "empacotar",
            "--pasta", PASTA,
            "--saida", SAIDA,
            "--scripts", SCRIPTS
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBe(0);
        _empacotadorService.Received(1).Empacotar(PASTA, SAIDA, Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), SCRIPTS);
    }

    [Fact]
    public async Task InvokeAsync_QuandoParametroScriptsNaoInformado_DevePassarNullParaServico()
    {
        // Arrange
        const string PASTA = @"C:\pasta";
        const string SAIDA = @"C:\saida";
        const string CAMINHO_PACOTE = @"C:\saida\pacote.zip";

        _empacotadorService.Empacotar(PASTA, SAIDA, Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), null)
            .Returns(new EmpacotamentoResultado(CAMINHO_PACOTE, @"c:\saida\manifesto.dat", [
                new ArquivoIncluido("manifesto.dat", 1024),
                new ArquivoIncluido("arquivo1.txt", 2048)
            ]));

        // Act
        var result = await _rootCommand.Parse
        ([
            "empacotar",
            "--pasta", PASTA,
            "--saida", SAIDA
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBe(0);
        _empacotadorService.Received(1).Empacotar(PASTA, SAIDA, Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), null);
    }

    [Fact]
    public async Task InvokeAsync_QuandoErroNoProcessamentoScripts_DeveExibirMensagemDeErro()
    {
        // Arrange
        const string PASTA = @"C:\pasta";
        const string SAIDA = @"C:\saida";
        const string SCRIPTS = @"C:\scripts";

        _empacotadorService.Empacotar(PASTA, SAIDA, Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), SCRIPTS)
            .Returns(static _ => throw new DirectoryNotFoundException("A pasta de scripts não foi encontrada"));

        // Act
        var result = await _rootCommand.Parse
        ([
            "empacotar",
            "--pasta", PASTA,
            "--saida", SAIDA,
            "--scripts", SCRIPTS
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotBe(0);
        _console.Output.ShouldContain("ERROR");
        _console.Output.ShouldContain("A pasta de scripts não foi encontrada");
    }
}
