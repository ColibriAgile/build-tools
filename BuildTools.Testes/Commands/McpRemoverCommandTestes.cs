using System.CommandLine;
using System.Diagnostics.CodeAnalysis;
using BuildTools.Commands;
using BuildTools.Models;
using BuildTools.Services;
using Spectre.Console.Testing;

namespace BuildTools.Testes.Commands;

/// <summary>
/// Testes para a classe <see cref="McpRemoverCommand"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class McpRemoverCommandTestes
{
    private readonly IInstaladorMcpService _instaladorMcpService = Substitute.For<IInstaladorMcpService>();
    private readonly TestConsole _console = new TestConsole().Width(300);
    private readonly Option<bool> _silenciosoOption = new("--silencioso", "-sl") { Recursive = true };
    private readonly Option<bool> _semCorOption = new("--sem-cor", "-sc") { Recursive = true };
    private readonly RootCommand _rootCommand = new();

    public McpRemoverCommandTestes()
    {
        _rootCommand.Add(new McpRemoverCommand(_silenciosoOption, _semCorOption, _instaladorMcpService, _console));
        _rootCommand.Add(_silenciosoOption);
        _rootCommand.Add(_semCorOption);

        _instaladorMcpService.RemoverAsync(Arg.Any<ClienteMcp>()).Returns([]);
    }

    [Theory]
    [InlineData("mcp-remover", ClienteMcp.Todos)]
    [InlineData("mcp-remover --cliente claude", ClienteMcp.Claude)]
    [InlineData("mcp-remover -c codex", ClienteMcp.Codex)]
    public async Task InvokeAsync_ConformeCliente_DeveChamarServicoComOClienteEscolhido(string linha, ClienteMcp cliente)
    {
        // Act
        var resultado = await _rootCommand.Parse(linha).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.ShouldBe(0);
        await _instaladorMcpService.Received(1).RemoverAsync(cliente);
    }

    [Fact]
    public async Task InvokeAsync_ComRemovidoENaoRegistrado_DeveRetornarZeroEExibirSucessoEInformacao()
    {
        // Arrange
        _instaladorMcpService.RemoverAsync(ClienteMcp.Todos).Returns
        ([
            new ResultadoClienteMcp("Claude Code", SituacaoClienteMcp.Removido, null),
            new ResultadoClienteMcp("Codex", SituacaoClienteMcp.NaoRegistrado, null)
        ]);

        // Act
        var resultado = await _rootCommand.Parse("mcp-remover").InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.ShouldBe(0);
        _console.Output.ShouldContain("[SUCCESS] Claude Code: servidor MCP 'buildtools' removido.");
        _console.Output.ShouldContain("[INFO] Codex: servidor MCP 'buildtools' não estava registrado.");
    }

    [Fact]
    public async Task InvokeAsync_ComFalhaDeUmCliente_DeveRetornarUmEExibirErro()
    {
        // Arrange
        _instaladorMcpService.RemoverAsync(ClienteMcp.Claude).Returns
        ([
            new ResultadoClienteMcp("Claude Code", SituacaoClienteMcp.Falha, "erro do claude")
        ]);

        // Act
        var resultado = await _rootCommand.Parse("mcp-remover -c claude").InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.ShouldBe(1);
        _console.Output.ShouldContain("[ERROR] Claude Code: erro do claude");
    }
}
