using System.Diagnostics.CodeAnalysis;
using BuildTools.Mcp;

namespace BuildTools.Testes.Mcp;

/// <summary>
/// Testes para a classe <see cref="GuardaProducao"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class GuardaProducaoTestes
{
    [Theory]
    [InlineData("producao", false, true)]
    [InlineData("PRODUCAO", false, true)]
    [InlineData("producao", true, false)]
    [InlineData("stage", false, false)]
    [InlineData("desenvolvimento", false, false)]
    public void Verificar_ConformeAmbienteELiberacao_DeveBloquearSoProducaoSemLiberacao(string ambiente, bool permitirProducao, bool deveBloquear)
    {
        // Act
        var ex = Record.Exception(() => GuardaProducao.Verificar(ambiente, new OpcoesServidorMcp(permitirProducao)));

        // Assert
        if (deveBloquear)
            ex.ShouldBeOfType<InvalidOperationException>().Message.ShouldContain("--permitir-producao");
        else
            ex.ShouldBeNull();
    }
}
