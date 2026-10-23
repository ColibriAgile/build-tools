using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using BuildTools.Mcp.Tools;
using BuildTools.Services;

namespace BuildTools.Testes.Mcp.Tools;

/// <summary>
/// Testes para a classe <see cref="ValidarAssinaturaTool"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class ValidarAssinaturaToolTestes : IDisposable
{
    private readonly string _pasta = Path.Combine(Path.GetTempPath(), $"validar-assinatura-tool-{Guid.NewGuid():N}");
    private readonly ContextoTool _contexto = new();
    private readonly ValidarAssinaturaTool _tool;

    public ValidarAssinaturaToolTestes()
    {
        Directory.CreateDirectory(_pasta);
        _tool = new ValidarAssinaturaTool(_contexto.Executor, new AssinaturaArquivoService(new AssinadorArquivo()));
    }

    public void Dispose() => Directory.Delete(_pasta, recursive: true);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ValidarAssinaturaAsync_ConformeAssinatura_DeveInformarSemAlterarOArquivo(bool assinado)
    {
        // Arrange
        var caminho = Path.Combine(_pasta, "app.exe");
        await File.WriteAllBytesAsync(caminho, RandomNumberGenerator.GetBytes(4096), TestContext.Current.CancellationToken);

        if (assinado)
            new AssinadorArquivo().AssinarArquivo(caminho);

        var hashAntes = SHA256.HashData(await File.ReadAllBytesAsync(caminho, TestContext.Current.CancellationToken));

        // Act
        var resultado = await _tool.ValidarAssinaturaAsync(caminho);

        // Assert
        resultado.IsError.ShouldBe(false);
        var dados = ContextoTool.Dados(resultado);
        dados.GetProperty("sucesso").GetBoolean().ShouldBe(assinado);
        dados.GetProperty("operacao").GetString().ShouldBe("validacao");
        SHA256.HashData(await File.ReadAllBytesAsync(caminho, TestContext.Current.CancellationToken)).ShouldBe(hashAntes);
    }

    [Fact]
    public async Task ValidarAssinaturaAsync_ComArquivoInexistente_DeveFalharComMensagem()
    {
        // Act
        var resultado = await _tool.ValidarAssinaturaAsync(Path.Combine(_pasta, "nao-existe.exe"));

        // Assert
        resultado.IsError.ShouldBe(true);
        ContextoTool.Texto(resultado).ShouldContain("Arquivo não encontrado");
    }
}
