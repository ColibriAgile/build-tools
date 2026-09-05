using BuildTools.Commands;
using BuildTools.Models;
using BuildTools.Services;
using Spectre.Console.Testing;
using System.CommandLine;
using System.Diagnostics.CodeAnalysis;

namespace BuildTools.Testes.Commands;

[ExcludeFromCodeCoverage]
public sealed class GerarPermCommandTestes
{
    private readonly IGerarPermService _gerarPermService = Substitute.For<IGerarPermService>();
    private readonly TestConsole _console = new();
    private readonly Option<bool> _silenciosoOption = new("--silencioso", "-s") { Recursive = true };
    private readonly Option<bool> _semCorOption = new("--sem-cor", "-sc") { Recursive = true };
    private readonly Option<string> _resumoOption = new("--resumo", "-r") { Recursive = true };
    private readonly RootCommand _rootCommand = new("Colibri BuildTools - Empacotador de soluções");

    public GerarPermCommandTestes()
    {
        var cmd = new GerarPermCommand(_silenciosoOption, _semCorOption, _resumoOption, _gerarPermService, _console);
        _rootCommand.Add(cmd);
        _rootCommand.Add(_resumoOption);
        _rootCommand.Add(_silenciosoOption);
        _rootCommand.Add(_semCorOption);
    }

    [Fact]
    public async Task InvokeAsync_QuandoGeracaoComSucesso_DeveExibirMensagemDeSucesso()
    {
        // Arrange
        const string ORIGEM = @"C:\teste\*.yml";
        const string CHAVE = "minha-chave";
        const string DESTINO = @"C:\saida";

        var arquivosProcessados = new List<ArquivoPermProcessado>
        {
            new(@"C:\teste\config1.yml", @"C:\saida\config1.perm", 1024),
            new(@"C:\teste\config2.yml", @"C:\saida\config2.perm", 2048)
        };

        _gerarPermService.GerarArquivosPerm(ORIGEM, CHAVE, DESTINO)
            .Returns(new GerarPermResultado(arquivosProcessados, DESTINO));

        // Act
        var result = await _rootCommand.Parse
        ([
            "gerar-perm",
            "--origem", ORIGEM,
            "--chave", CHAVE,
            "--destino", DESTINO
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBe(0);
        _console.Output.ShouldContain("Iniciando geração de arquivos .perm");
        _console.Output.ShouldContain("Geração concluída");
        _console.Output.ShouldContain("Total de arquivos processados: 2");
    }

    [Fact]
    public async Task InvokeAsync_QuandoModoSilencioso_NaoDeveExibirMensagensDeLog()
    {
        // Arrange
        const string ORIGEM = @"C:\teste\config.yml";
        const string CHAVE = "chave";

        var arquivosProcessados = new List<ArquivoPermProcessado>
        {
            new(ORIGEM, @"C:\saida\config.perm", 1024)
        };

        _gerarPermService.GerarArquivosPerm(ORIGEM, CHAVE, null)
            .Returns(new GerarPermResultado(arquivosProcessados, @"C:\current"));

        // Act
        var result = await _rootCommand.Parse
        ([
            "gerar-perm",
            "--origem", ORIGEM,
            "--chave", CHAVE,
            "--silencioso"
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBe(0);
        _console.Output.ShouldNotContain("Iniciando geração");
        _console.Output.ShouldNotContain("Geração concluída");
    }

    [Fact]
    public async Task InvokeAsync_QuandoResumoConsole_DeveExibirRelatorioConsole()
    {
        // Arrange
        const string ORIGEM = @"C:\teste\config.yml";
        const string CHAVE = "chave";

        var arquivosProcessados = new List<ArquivoPermProcessado>
        {
            new(ORIGEM, @"C:\saida\config.perm", 1024)
        };

        _gerarPermService.GerarArquivosPerm(ORIGEM, CHAVE, null)
            .Returns(new GerarPermResultado(arquivosProcessados, @"C:\saida"));

        // Act
        var result = await _rootCommand.Parse
        ([
            "gerar-perm",
            "--origem", ORIGEM,
            "--chave", CHAVE,
            "--resumo", "console"
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBe(0);
        _console.Output.ShouldContain("Resumo da Geração de Arquivos .perm");
        _console.Output.ShouldContain("config.yml");
        _console.Output.ShouldContain("config.perm");
    }

    [Fact]
    public async Task InvokeAsync_QuandoResumoMarkdown_DeveExibirRelatorioMarkdown()
    {
        // Arrange
        const string ORIGEM = @"C:\teste\config.yml";
        const string CHAVE = "chave";

        var arquivosProcessados = new List<ArquivoPermProcessado>
        {
            new(ORIGEM, @"C:\saida\config.perm", 1024)
        };

        _gerarPermService.GerarArquivosPerm(ORIGEM, CHAVE, null)
            .Returns(new GerarPermResultado(arquivosProcessados, @"C:\saida"));

        // Act
        var result = await _rootCommand.Parse
        ([
            "gerar-perm",
            "--origem", ORIGEM,
            "--chave", CHAVE,
            "--resumo", "markdown"
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBe(0);
        _console.Output.ShouldContain("## Resumo da Geração de Arquivos .perm");
        _console.Output.ShouldContain("| Arquivo Original (.yml)");
        _console.Output.ShouldContain("config.yml");
    }

    [Fact]
    public async Task InvokeAsync_QuandoSemCor_DeveDesabilitarAnsi()
    {
        // Arrange
        const string ORIGEM = @"C:\teste\config.yml";
        const string CHAVE = "chave";

        var arquivosProcessados = new List<ArquivoPermProcessado>
        {
            new(ORIGEM, @"C:\saida\config.perm", 1024)
        };

        _gerarPermService.GerarArquivosPerm(ORIGEM, CHAVE, null)
            .Returns(new GerarPermResultado(arquivosProcessados, @"C:\saida"));

        // Act
        var result = await _rootCommand.Parse
        ([
            "gerar-perm",
            "--origem", ORIGEM,
            "--chave", CHAVE,
            "--sem-cor"
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBe(0);
        _console.Profile.Capabilities.Ansi.ShouldBeFalse();
    }

    [Fact]
    public async Task InvokeAsync_QuandoServicoLancaExcecao_DeveExibirErroERetornarCodigoErro()
    {
        // Arrange
        const string ORIGEM = @"C:\teste\config.yml";
        const string CHAVE = "chave";
        const string MENSAGEM_ERRO = "Arquivo não encontrado";

        _gerarPermService
            .When(x => x.GerarArquivosPerm(ORIGEM, CHAVE, null))
            .Do(x => throw new FileNotFoundException(MENSAGEM_ERRO));

        // Act
        var result = await _rootCommand.Parse
        ([
            "gerar-perm",
            "--origem", ORIGEM,
            "--chave", CHAVE
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotBe(0);
        _console.Output.ShouldContain("ERROR");
        _console.Output.ShouldContain(MENSAGEM_ERRO);
    }

    [Fact]
    public async Task InvokeAsync_QuandoParametrosObrigatoriosNaoInformados_DeveRetornarErro()
    {
        // Act
        var result = await _rootCommand.Parse(["gerar-perm"]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotBe(0);
    }

    [Fact]
    public async Task InvokeAsync_QuandoSemDestino_DevePassarNullParaServico()
    {
        // Arrange
        const string ORIGEM = @"C:\teste\config.yml";
        const string CHAVE = "chave";

        var arquivosProcessados = new List<ArquivoPermProcessado>
        {
            new(ORIGEM, @"C:\current\config.perm", 1024)
        };

        _gerarPermService.GerarArquivosPerm(ORIGEM, CHAVE, null)
            .Returns(new GerarPermResultado(arquivosProcessados, @"C:\current"));

        // Act
        var result = await _rootCommand.Parse
        ([
            "gerar-perm",
            "--origem", ORIGEM,
            "--chave", CHAVE
        ]).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldBe(0);
        _gerarPermService.Received(1).GerarArquivosPerm(ORIGEM, CHAVE, null);
    }
}
