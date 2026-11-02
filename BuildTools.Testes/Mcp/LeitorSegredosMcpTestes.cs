using System.Diagnostics.CodeAnalysis;
using BuildTools.Mcp;
using BuildTools.Services;

namespace BuildTools.Testes.Mcp;

/// <summary>
/// Testes para a classe <see cref="LeitorSegredosMcp"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class LeitorSegredosMcpTestes
{
    [Fact]
    public void ObterSenhaPacote_ComVariavelDefinida_DeveDevolverOValor()
    {
        // Arrange
        var variaveis = Substitute.For<IVariaveisAmbiente>();
        variaveis.Obter(LeitorSegredosMcp.VARIAVEL_SENHA_PACOTE).Returns("segredo-123");

        // Act & Assert
        new LeitorSegredosMcp(variaveis).ObterSenhaPacote().ShouldBe("segredo-123");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ObterChavePerm_ComVariavelAusenteOuVazia_DeveFalharCitandoSoONomeDaVariavel(string? valor)
    {
        // Arrange
        var variaveis = Substitute.For<IVariaveisAmbiente>();
        variaveis.Obter(LeitorSegredosMcp.VARIAVEL_CHAVE_PERM).Returns(valor);

        // Act
        var ex = Should.Throw<InvalidOperationException>(() => new LeitorSegredosMcp(variaveis).ObterChavePerm());

        // Assert
        ex.Message.ShouldContain(LeitorSegredosMcp.VARIAVEL_CHAVE_PERM);
    }
}
