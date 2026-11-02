using System.CommandLine;
using System.Diagnostics.CodeAnalysis;
using BuildTools.Commands;
using BuildTools.Models;
using BuildTools.Services;
using Spectre.Console.Testing;

namespace BuildTools.Testes.Commands;

/// <summary>
/// Testes para a classe <see cref="McpInstalarCommand"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class McpInstalarCommandTestes
{
    private readonly IInstaladorMcpService _instaladorMcpService = Substitute.For<IInstaladorMcpService>();
    private readonly TestConsole _console = new TestConsole().Width(300);
    private readonly Option<bool> _silenciosoOption = new("--silencioso", "-sl") { Recursive = true };
    private readonly Option<bool> _semCorOption = new("--sem-cor", "-sc") { Recursive = true };
    private readonly RootCommand _rootCommand = new();

    public McpInstalarCommandTestes()
    {
        _rootCommand.Add(new McpInstalarCommand(_silenciosoOption, _semCorOption, _instaladorMcpService, _console));
        _rootCommand.Add(_silenciosoOption);
        _rootCommand.Add(_semCorOption);

        _instaladorMcpService.InstalarAsync(Arg.Any<ClienteMcp>(), Arg.Any<bool>()).Returns([]);
    }

    [Theory]
    [InlineData("mcp-instalar", ClienteMcp.Todos, false)]
    [InlineData("mcp-instalar --cliente claude", ClienteMcp.Claude, false)]
    [InlineData("mcp-instalar -c codex --permitir-producao", ClienteMcp.Codex, true)]
    [InlineData("mcp-instalar -c todos -pp", ClienteMcp.Todos, true)]
    public async Task InvokeAsync_ConformeOpcoes_DeveChamarServicoComClienteEProducao(string linha, ClienteMcp cliente, bool permitirProducao)
    {
        // Act
        var resultado = await _rootCommand.Parse(linha).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.ShouldBe(0);
        await _instaladorMcpService.Received(1).InstalarAsync(cliente, permitirProducao);
    }

    [Fact]
    public async Task InvokeAsync_ComClienteInvalido_DeveFalharSemChamarServico()
    {
        // Act
        var resultado = await _rootCommand.Parse("mcp-instalar --cliente cursor").InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.ShouldNotBe(0);
        await _instaladorMcpService.DidNotReceiveWithAnyArgs().InstalarAsync(default, default);
    }

    [Fact]
    public async Task InvokeAsync_ComRegistroEClienteAusente_DeveRetornarZeroEExibirSucessoEAviso()
    {
        // Arrange
        _instaladorMcpService.InstalarAsync(ClienteMcp.Todos, false).Returns
        ([
            new ResultadoClienteMcp("Claude Code", SituacaoClienteMcp.Registrado, null),
            new ResultadoClienteMcp("Codex", SituacaoClienteMcp.ClienteAusente, "'codex' não encontrado no PATH.")
        ]);

        // Act
        var resultado = await _rootCommand.Parse("mcp-instalar").InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.ShouldBe(0);
        _console.Output.ShouldContain("[SUCCESS] Claude Code: servidor MCP 'buildtools' registrado. Reinicie o Claude Code");
        _console.Output.ShouldContain("[WARN] Codex: 'codex' não encontrado no PATH.");
    }

    [Fact]
    public async Task InvokeAsync_SemNenhumClienteNoPath_DeveRetornarZeroEExibirUmAvisoPorCliente()
    {
        // Arrange
        _instaladorMcpService.InstalarAsync(ClienteMcp.Todos, false).Returns
        ([
            new ResultadoClienteMcp("Claude Code", SituacaoClienteMcp.ClienteAusente, "'claude' não encontrado no PATH."),
            new ResultadoClienteMcp("Codex", SituacaoClienteMcp.ClienteAusente, "'codex' não encontrado no PATH.")
        ]);

        // Act
        var resultado = await _rootCommand.Parse("mcp-instalar").InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.ShouldBe(0);
        _console.Output.ShouldContain("[WARN] Claude Code: 'claude' não encontrado no PATH.");
        _console.Output.ShouldContain("[WARN] Codex: 'codex' não encontrado no PATH.");
        _console.Output.ShouldNotContain("[ERROR]");
    }

    [Fact]
    public async Task InvokeAsync_ComFalhaDeUmClienteEmModoSilencioso_DeveRetornarUmEExibirSoOErro()
    {
        // Arrange
        _instaladorMcpService.InstalarAsync(ClienteMcp.Todos, false).Returns
        ([
            new ResultadoClienteMcp("Claude Code", SituacaoClienteMcp.Registrado, null),
            new ResultadoClienteMcp("Codex", SituacaoClienteMcp.Falha, "erro do codex")
        ]);

        // Act
        var resultado = await _rootCommand.Parse("mcp-instalar --silencioso").InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.ShouldBe(1);
        _console.Output.ShouldContain("[ERROR] Codex: erro do codex");
        _console.Output.ShouldNotContain("[SUCCESS]");
        _console.Output.ShouldNotContain("[INFO]");
    }

    [Fact]
    public async Task InvokeAsync_QuandoServicoLancaExcecao_DeveRetornarUmEExibirErro()
    {
        // Arrange
        _instaladorMcpService.InstalarAsync(ClienteMcp.Todos, false).Returns<IReadOnlyList<ResultadoClienteMcp>>(static _ => throw new InvalidOperationException("falhou"));

        // Act
        var resultado = await _rootCommand.Parse("mcp-instalar").InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.ShouldBe(1);
        _console.Output.ShouldContain("[ERROR] falhou");
    }
}
