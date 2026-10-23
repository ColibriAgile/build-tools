using System.Diagnostics.CodeAnalysis;
using BuildTools.Mcp;
using BuildTools.Mcp.Tools;
using BuildTools.Models;
using BuildTools.Services;
using Spectre.Console;

namespace BuildTools.Testes.Mcp.Tools;

/// <summary>
/// Testes para a classe <see cref="EmpacotarScriptsTool"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class EmpacotarScriptsToolTestes
{
    private readonly ContextoTool _contexto = new();

    [Fact]
    public async Task EmpacotarScriptsAsync_ComRenomeacoes_DevePublicarParesECapturarMensagensDoServico()
    {
        // Arrange
        var servico = Substitute.For<IEmpacotadorScriptsService>();
        servico.Empacotar(@"C:\scripts", @"C:\saida", true, false).Returns
        (
            _ =>
            {
                _contexto.ConsoleRoteado.MarkupLine("[green][[SUCCESS]] Pacote gerado: _scripts01.zip[/]");

                return new EmpacotamentoScriptResultado([@"C:\saida\_scripts01.zip"], [("_scripts01base.zip", "_scripts01.zip")]);
            }
        );

        var tool = new EmpacotarScriptsTool(_contexto.Executor, servico);

        // Act
        var resultado = await tool.EmpacotarScriptsAsync(@"C:\scripts", @"C:\saida", cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.IsError.ShouldBe(false);
        var renomeado = ContextoTool.Dados(resultado).GetProperty("arquivosRenomeados")[0];
        renomeado.GetProperty("antigo").GetString().ShouldBe("_scripts01base.zip");
        renomeado.GetProperty("novo").GetString().ShouldBe("_scripts01.zip");
        var mensagem = resultado.StructuredContent!.Value.GetProperty("mensagens")[0];
        mensagem.GetProperty("nivel").GetString().ShouldBe("SUCCESS");
        _contexto.ConsolePadrao.Output.ShouldBeEmpty();
    }
}
