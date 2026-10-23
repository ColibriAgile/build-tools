using System.Diagnostics.CodeAnalysis;
using BuildTools.Mcp;

namespace BuildTools.Testes.Mcp;

/// <summary>
/// Testes para a classe <see cref="ValidadorEntradaMcp"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class ValidadorEntradaMcpTestes
{
    [Theory]
    [InlineData(@"C:\pacotes\saida")]
    [InlineData(@"C:\permissoes\*.yml")]
    [InlineData(@"\\servidor\compartilhamento\pasta")]
    public void ExigirCaminhoAbsoluto_ComCaminhoAbsoluto_DeveDevolverOValor(string caminho)
    {
        // Act & Assert
        ValidadorEntradaMcp.ExigirCaminhoAbsoluto("pasta", caminho).ShouldBe(caminho);
    }

    [Theory]
    [InlineData(@"saida")]
    [InlineData(@".\saida")]
    [InlineData(@"\pasta-sem-unidade")]
    [InlineData(@"")]
    [InlineData(null)]
    public void ExigirCaminhoAbsoluto_ComCaminhoRelativoOuVazio_DeveFalharCitandoOParametro(string? caminho)
    {
        // Act
        var ex = Should.Throw<ArgumentException>(() => ValidadorEntradaMcp.ExigirCaminhoAbsoluto("saida", caminho));

        // Assert
        ex.Message.ShouldContain("'saida'");
    }

    [Fact]
    public void ExigirCaminhoAbsolutoOpcional_ComValorVazio_DeveDevolverNulo()
    {
        // Act & Assert
        ValidadorEntradaMcp.ExigirCaminhoAbsolutoOpcional("scripts", " ").ShouldBeNull();
    }
}
