using System.Diagnostics.CodeAnalysis;
using BuildTools.Mcp;
using BuildTools.Mcp.Tools;
using BuildTools.Models;
using BuildTools.Services;

namespace BuildTools.Testes.Mcp.Tools;

/// <summary>
/// Testes para a classe <see cref="GerarEventosTool"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class GerarEventosToolTestes
{
    private readonly ContextoTool _contexto = new();

    [Fact]
    public async Task GerarEventosAsync_ComPastasAbsolutas_DeveGerarEPublicarEventosPorTipo()
    {
        // Arrange
        var servico = Substitute.For<IGerarEventosService>();
        servico.GerarEventosJson(Arg.Is<IReadOnlyList<string>>(p => p.SequenceEqual(new[] { @"C:\fonte\a", @"C:\fonte\b" })), @"C:\saida\eventos.json")
            .Returns
            (
                new GerarEventosResultado
                (
                    @"C:\saida\eventos.json",
                    new Dictionary<string, IReadOnlyList<string>> { ["venda"] = ["aberta", "fechada"] },
                    [@"C:\fonte\a\x.eventos.pas"],
                    [@"C:\fonte\a", @"C:\fonte\b"]
                )
            );

        var tool = new GerarEventosTool(_contexto.Executor, servico);

        // Act
        var resultado = await tool.GerarEventosAsync([@"C:\fonte\a", @"C:\fonte\b"], @"C:\saida\eventos.json", TestContext.Current.CancellationToken);

        // Assert
        resultado.IsError.ShouldBe(false);
        ContextoTool.Dados(resultado).GetProperty("eventos").GetProperty("venda")[1].GetString().ShouldBe("fechada");
    }

    [Theory]
    [InlineData(new string[0], @"C:\saida", "pastasOrigem")]
    [InlineData(new[] { @"C:\fonte\a", @"relativa" }, @"C:\saida", "pastasOrigem")]
    [InlineData(new[] { @"C:\fonte\a" }, @"saida", "arquivoDestino")]
    public async Task GerarEventosAsync_ComEntradaInvalida_DeveFalharSemGerar(string[] pastas, string destino, string parametro)
    {
        // Arrange
        var servico = Substitute.For<IGerarEventosService>();
        var tool = new GerarEventosTool(_contexto.Executor, servico);

        // Act
        var resultado = await tool.GerarEventosAsync(pastas, destino, TestContext.Current.CancellationToken);

        // Assert
        resultado.IsError.ShouldBe(true);
        ContextoTool.Texto(resultado).ShouldContain($"'{parametro}'");
        servico.DidNotReceiveWithAnyArgs().GerarEventosJson(default!, default!);
    }
}
