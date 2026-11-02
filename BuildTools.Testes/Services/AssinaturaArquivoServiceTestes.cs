using System.Diagnostics.CodeAnalysis;
using BuildTools.Services;

namespace BuildTools.Testes.Services;

/// <summary>
/// Testes para a classe <see cref="AssinaturaArquivoService"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class AssinaturaArquivoServiceTestes : IDisposable
{
    private readonly string _pasta = Path.Combine(Path.GetTempPath(), $"assinatura-servico-{Guid.NewGuid():N}");
    private readonly IAssinadorArquivo _assinador = Substitute.For<IAssinadorArquivo>();
    private readonly AssinaturaArquivoService _servico;

    public AssinaturaArquivoServiceTestes()
    {
        Directory.CreateDirectory(_pasta);
        _servico = new AssinaturaArquivoService(_assinador);
    }

    public void Dispose() => Directory.Delete(_pasta, recursive: true);

    private string CriarArquivo(string nome, int tamanho)
    {
        var caminho = Path.Combine(_pasta, nome);
        File.WriteAllBytes(caminho, new byte[tamanho]);

        return caminho;
    }

    [Fact]
    public void ValidarEntrada_ComArquivoInexistente_DeveFalharComMensagemDaCli()
    {
        // Arrange
        var caminho = Path.Combine(_pasta, "nao-existe.exe");

        // Act & Assert
        Should.Throw<FileNotFoundException>(() => _servico.ValidarEntrada(caminho)).Message.ShouldBe($"Arquivo não encontrado: {caminho}");
    }

    [Fact]
    public void ValidarEntrada_ComExtensaoDiferenteDeExe_DeveFalharComMensagemDaCli()
    {
        // Arrange
        var caminho = CriarArquivo("app.dll", 2048);

        // Act & Assert
        Should.Throw<InvalidOperationException>(() => _servico.ValidarEntrada(caminho)).Message.ShouldBe($"Arquivo deve ter extensão .exe. Arquivo: {caminho}");
    }

    [Theory]
    [InlineData(true, true, "Arquivo possui assinatura válida")]
    [InlineData(false, false, "Arquivo não possui assinatura válida ou está corrompido")]
    public void Executar_ComValidacao_DeveInformarSeAAssinaturaEValida(bool valida, bool sucessoEsperado, string mensagemEsperada)
    {
        // Arrange
        var caminho = CriarArquivo("app.exe", 2048);
        _assinador.ValidarArquivo(caminho).Returns(valida);

        // Act
        var resultado = _servico.Executar(caminho, validar: true, forcar: false);

        // Assert
        resultado.Sucesso.ShouldBe(sucessoEsperado);
        resultado.Mensagem.ShouldBe(mensagemEsperada);
        resultado.OperacaoValidacao.ShouldBeTrue();
        _assinador.DidNotReceiveWithAnyArgs().AssinarArquivo(default!, default);
    }

    [Theory]
    [InlineData(2048, true, false, false, true, "Arquivo assinado com sucesso")]
    [InlineData(2048, true, true, false, true, "Arquivo re-assinado com sucesso")]
    [InlineData(2048, false, false, true, false, "Arquivo já está assinado. Use --forcar para re-assinar")]
    [InlineData(100, false, false, false, false, "Arquivo muito pequeno para ser assinado (mínimo 1024 bytes)")]
    [InlineData(2048, false, true, true, false, "Falha ao assinar o arquivo")]
    public void Executar_ComAssinatura_DeveDevolverAMensagemDaCli
    (
        int tamanho,
        bool assinou,
        bool forcar,
        bool jaAssinado,
        bool sucessoEsperado,
        string mensagemEsperada
    )
    {
        // Arrange
        var caminho = CriarArquivo("app.exe", tamanho);
        _assinador.AssinarArquivo(caminho, forcar).Returns(assinou);
        _assinador.ValidarArquivo(caminho).Returns(jaAssinado);

        // Act
        var resultado = _servico.Executar(caminho, validar: false, forcar);

        // Assert
        resultado.Sucesso.ShouldBe(sucessoEsperado);
        resultado.Mensagem.ShouldBe(mensagemEsperada);
        resultado.TamanhoArquivo.ShouldBe(tamanho);
        resultado.ForcarReAssinatura.ShouldBe(forcar);
    }
}
