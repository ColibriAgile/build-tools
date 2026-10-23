using System.Diagnostics.CodeAnalysis;
using BuildTools.Mcp.Tools;
using BuildTools.Models;
using BuildTools.Services;

namespace BuildTools.Testes.Mcp.Tools;

/// <summary>
/// Testes para a classe <see cref="ValidarScriptsTool"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class ValidarScriptsToolTestes
{
    private readonly ContextoTool _contexto = new();
    private readonly IAnalisadorScriptsService _analisador = Substitute.For<IAnalisadorScriptsService>();

    [Fact]
    public async Task ValidarScriptsAsync_ComAnalise_DevePublicarModoEProblemasComoTexto()
    {
        // Arrange
        _analisador.Analisar(@"C:\scripts").Returns
        (
            new AnaliseScripts
            (
                @"C:\scripts",
                ModoScripts.Bruto,
                [],
                EstadoConfigJson.Ausente,
                [new SubpastaScripts("02Extras", false, EstadoConfigJson.Ausente, 1)],
                ["A subpasta '02Extras' não tem config.json válido (Ausente); ela é ignorada."]
            )
        );

        var tool = new ValidarScriptsTool(_contexto.Executor, _analisador);

        // Act
        var resultado = await tool.ValidarScriptsAsync(@"C:\scripts");

        // Assert
        resultado.IsError.ShouldBe(false);
        var dados = ContextoTool.Dados(resultado);
        dados.GetProperty("modo").GetString().ShouldBe("bruto");
        dados.GetProperty("subpastas")[0].GetProperty("configJson").GetString().ShouldBe("Ausente");
        ContextoTool.Texto(resultado).ShouldContain("## Problemas");
        ContextoTool.Texto(resultado).ShouldContain("**Modo**: bruto");
    }
}
