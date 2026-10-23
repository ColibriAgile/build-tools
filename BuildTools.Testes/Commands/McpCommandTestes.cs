using System.CommandLine;
using System.Diagnostics.CodeAnalysis;
using BuildTools.Commands;
using BuildTools.Mcp;

namespace BuildTools.Testes.Commands;

/// <summary>
/// Testes para a classe <see cref="McpCommand"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class McpCommandTestes
{
    private readonly IServidorMcp _servidorMcp = Substitute.For<IServidorMcp>();

    [Theory]
    [InlineData("mcp", false)]
    [InlineData("mcp --permitir-producao", true)]
    [InlineData("mcp -pp", true)]
    public async Task Handle_ConformeFlag_DeveIniciarServidorComALiberacaoDeProducaoCorreta(string linha, bool permitirProducao)
    {
        // Arrange
        var rootCommand = new RootCommand { new McpCommand(_servidorMcp) };

        // Act
        var resultado = await rootCommand.Parse(linha).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.ShouldBe(0);
        await _servidorMcp.Received(1).ExecutarAsync(new OpcoesServidorMcp(permitirProducao), Arg.Any<CancellationToken>());
    }
}
