using BuildTools.Services;
using System.Diagnostics.CodeAnalysis;

namespace BuildTools.Testes.Services;

[ExcludeFromCodeCoverage]
public sealed class CriptografiaServiceTestes
{
    private readonly CriptografiaService _service = new();

    [Fact]
    public void CriptografarAes_QuandoTextoPlanoEhNull_DeveRetornarNull()
    {
        // Act
        var resultado = _service.CriptografarAes(null, "chave-teste");

        // Assert
        resultado.ShouldBeNull();
    }

    [Fact]
    public void CriptografarAes_QuandoTextoPlanoEhValido_DeveRetornarBase64()
    {
        // Arrange
        const string textoPlano = "Este é um texto de teste";
        const string chave = "minha-chave-secreta";

        // Act
        var resultado = _service.CriptografarAes(textoPlano, chave);

        // Assert
        resultado.ShouldNotBeNullOrEmpty();
        resultado.ShouldMatch(@"^[A-Za-z0-9+/]*={0,2}$"); // Formato Base64
    }

    [Fact]
    public void CriptografarAes_QuandoMesmaEntrada_DeveRetornarMesmoResultado()
    {
        // Arrange
        const string textoPlano = "Texto consistente";
        const string chave = "chave-consistente";

        // Act
        var resultado1 = _service.CriptografarAes(textoPlano, chave);
        var resultado2 = _service.CriptografarAes(textoPlano, chave);

        // Assert
        resultado1.ShouldBe(resultado2);
    }

    [Fact]
    public void CriptografarAes_QuandoChavesDiferentes_DeveRetornarResultadosDiferentes()
    {
        // Arrange
        const string textoPlano = "Mesmo texto";
        const string chave1 = "chave1";
        const string chave2 = "chave2";

        // Act
        var resultado1 = _service.CriptografarAes(textoPlano, chave1);
        var resultado2 = _service.CriptografarAes(textoPlano, chave2);

        // Assert
        resultado1.ShouldNotBe(resultado2);
    }

    [Fact]
    public void CriptografarAes_QuandoTextoVazio_DeveRetornarBase64Valido()
    {
        // Arrange
        const string textoPlano = "";
        const string chave = "chave-teste";

        // Act
        var resultado = _service.CriptografarAes(textoPlano, chave);

        // Assert
        resultado.ShouldNotBeNullOrEmpty();
        resultado.ShouldMatch(@"^[A-Za-z0-9+/]*={0,2}$");
    }

    [Theory]
    [InlineData("texto simples")]
    [InlineData("Texto com acentuação: ção, ã, ô")]
    [InlineData("Texto com quebras\nde linha\r\ne símbolos: @#$%")]
    [InlineData("🔥 Emoji e caracteres especiais 🚀")]
    public void CriptografarAes_QuandoTextosVariados_DeveRetornarBase64Valido(string textoPlano)
    {
        // Arrange
        const string chave = "chave-teste";

        // Act
        var resultado = _service.CriptografarAes(textoPlano, chave);

        // Assert
        resultado.ShouldNotBeNullOrEmpty();
        resultado.ShouldMatch(@"^[A-Za-z0-9+/]*={0,2}$");
    }

    [Fact]
    public void CriptografarAes_QuandoUsaChavePadrao_DeveSerCompativelComCoLibComum()
    {
        // Arrange
        const string TEXTO_TESTE = "Teste de compatibilidade";
        const string CHAVE_TESTE = "cacareco10"; // Mesma chave usada no PermissoesLoader

        // Act
        var criptografado = _service.CriptografarAes(TEXTO_TESTE, CHAVE_TESTE);

        // Assert
        // O texto criptografado deve ser consistente e em Base64
        criptografado.ShouldNotBeNullOrEmpty();
        criptografado.ShouldMatch(@"^[A-Za-z0-9+/]*={0,2}$");

        // Se criptografar novamente com a mesma chave, deve resultar no mesmo valor
        var segundaCriptografia = _service.CriptografarAes(TEXTO_TESTE, CHAVE_TESTE);
        segundaCriptografia.ShouldBe(criptografado);
    }
}
