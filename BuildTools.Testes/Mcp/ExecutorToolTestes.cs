using System.Diagnostics.CodeAnalysis;
using BuildTools.Mcp;
using BuildTools.Mcp.Resultados;
using ModelContextProtocol.Protocol;
using Spectre.Console;
using Spectre.Console.Testing;

namespace BuildTools.Testes.Mcp;

/// <summary>
/// Testes para a classe <see cref="ExecutorTool"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class ExecutorToolTestes
{
    private readonly TestConsole _consolePadrao = new();
    private readonly ConsoleRoteado _consoleRoteado;
    private readonly ExecutorTool _executor;

    public ExecutorToolTestes()
    {
        _consoleRoteado = new ConsoleRoteado(_consolePadrao);
        _executor = new ExecutorTool(_consoleRoteado);
    }

    private static FormatoResposta<NotificarMarketResultadoMcp, NotificarMarketResultadoMcp> Formato(Func<NotificarMarketResultadoMcp, bool>? sucesso = null)
        => new(McpJsonContext.Default.RespostaToolNotificarMarketResultadoMcp, static r => r, static r => $"# Pacote {r.Nome}", sucesso);

    private static NotificarMarketResultadoMcp Dado(string nome, bool sucesso = true)
        => new("https://mkt", nome, "1.0.0", false, sucesso);

    private static string Texto(CallToolResult resultado)
        => resultado.Content.OfType<TextContentBlock>().Single().Text;

    [Fact]
    public async Task ExecutarAcaoAsync_ComSucesso_DeveDevolverEstruturadoMarkdownEMensagens()
    {
        // Act
        var resultado = await _executor.ExecutarAcaoAsync
        (
            () =>
            {
                _consoleRoteado.MarkupLine("[yellow][[WARN]] cuidado[/]");

                return Task.FromResult(Dado("x"));
            },
            Formato(),
            TestContext.Current.CancellationToken
        );

        // Assert
        resultado.IsError.ShouldBe(false);
        var estruturado = resultado.StructuredContent.ShouldNotBeNull();
        estruturado.GetProperty("dados").GetProperty("nome").GetString().ShouldBe("x");
        var mensagem = estruturado.GetProperty("mensagens")[0];
        mensagem.GetProperty("nivel").GetString().ShouldBe("WARN");
        mensagem.GetProperty("texto").GetString().ShouldBe("cuidado");
        Texto(resultado).ShouldStartWith("# Pacote x");
        Texto(resultado).ShouldContain("**WARN**: cuidado");
        _consolePadrao.Output.ShouldBeEmpty();
    }

    [Fact]
    public async Task ExecutarAcaoAsync_ComPredicadoDeSucessoFalso_DeveMarcarErroEManterEstruturado()
    {
        // Act
        var resultado = await _executor.ExecutarAcaoAsync
        (
            static () => Task.FromResult(Dado("vazio", sucesso: false)),
            Formato(static r => r.Sucesso),
            TestContext.Current.CancellationToken
        );

        // Assert
        resultado.IsError.ShouldBe(true);
        resultado.StructuredContent.ShouldNotBeNull();
    }

    [Fact]
    public async Task ExecutarLeituraAsync_ComExcecao_DeveDevolverErroComMensagemEMensagensCapturadas()
    {
        // Act
        var resultado = await _executor.ExecutarLeituraAsync<NotificarMarketResultadoMcp, NotificarMarketResultadoMcp>
        (
            () =>
            {
                _consoleRoteado.MarkupLine("[blue][[INFO]] antes da falha[/]");

                throw new InvalidOperationException("falhou de propósito");
            },
            Formato()
        );

        // Assert
        resultado.IsError.ShouldBe(true);
        resultado.StructuredContent.ShouldBeNull();
        Texto(resultado).ShouldContain("falhou de propósito");
        Texto(resultado).ShouldContain("antes da falha");
    }

    [Fact]
    public async Task ExecutarAcaoAsync_ComDuasAcoesSimultaneas_NaoDeveSobreporExecucoes()
    {
        // Arrange
        var liberarPrimeira = new TaskCompletionSource();
        var primeiraIniciou = new TaskCompletionSource();
        var segundaIniciou = false;

        // Act
        var primeira = _executor.ExecutarAcaoAsync
        (
            async () =>
            {
                primeiraIniciou.SetResult();
                await liberarPrimeira.Task;

                return Dado("vazio", sucesso: false);
            },
            Formato(),
            TestContext.Current.CancellationToken
        );

        await primeiraIniciou.Task;

        var segunda = _executor.ExecutarAcaoAsync
        (
            () =>
            {
                segundaIniciou = true;

                return Task.FromResult(Dado("vazio", sucesso: false));
            },
            Formato(),
            TestContext.Current.CancellationToken
        );

        await Task.Delay(100, TestContext.Current.CancellationToken);
        var segundaIniciouAntesDeLiberar = segundaIniciou;
        liberarPrimeira.SetResult();
        await Task.WhenAll(primeira, segunda);

        // Assert
        segundaIniciouAntesDeLiberar.ShouldBeFalse();
        segundaIniciou.ShouldBeTrue();
    }

    [Fact]
    public async Task ExecutarLeituraAsync_DuranteAcao_NaoDeveEsperarAAcaoTerminar()
    {
        // Arrange
        var liberarAcao = new TaskCompletionSource();
        var acaoIniciou = new TaskCompletionSource();

        var acao = _executor.ExecutarAcaoAsync
        (
            async () =>
            {
                acaoIniciou.SetResult();
                await liberarAcao.Task;

                return Dado("vazio", sucesso: false);
            },
            Formato(),
            TestContext.Current.CancellationToken
        );

        await acaoIniciou.Task;

        // Act
        var leitura = await _executor.ExecutarLeituraAsync
        (
            static () => Task.FromResult(Dado("leitura")),
            Formato()
        );

        // Assert
        leitura.IsError.ShouldBe(false);
        acao.IsCompleted.ShouldBeFalse();

        liberarAcao.SetResult();
        await acao;
    }
}
