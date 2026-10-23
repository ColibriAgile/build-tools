using System.Diagnostics.CodeAnalysis;
using BuildTools.Mcp.Tools;
using BuildTools.Services;

namespace BuildTools.Testes.Mcp.Tools;

/// <summary>
/// Testes para a classe <see cref="AssinarTool"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class AssinarToolTestes : IDisposable
{
    private readonly string _pasta = Path.Combine(Path.GetTempPath(), $"assinar-tool-{Guid.NewGuid():N}");
    private readonly ContextoTool _contexto = new();
    private readonly AssinarTool _tool;

    public AssinarToolTestes()
    {
        Directory.CreateDirectory(_pasta);
        _tool = new AssinarTool(_contexto.Executor, new AssinaturaArquivoService(new AssinadorArquivo()));
    }

    public void Dispose() => Directory.Delete(_pasta, recursive: true);

    [Fact]
    public async Task AssinarAsync_ComExeNaoAssinado_DeveAssinarOArquivo()
    {
        // Arrange
        var caminho = Path.Combine(_pasta, "app.exe");
        await File.WriteAllBytesAsync(caminho, new byte[2048], TestContext.Current.CancellationToken);

        // Act
        var resultado = await _tool.AssinarAsync(caminho, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.IsError.ShouldBe(false);
        ContextoTool.Dados(resultado).GetProperty("operacao").GetString().ShouldBe("assinatura");
        new FileInfo(caminho).Length.ShouldBe(2048 + 16);
    }

    [Fact]
    public async Task AssinarAsync_ComExeJaAssinadoSemForcar_DeveMarcarErroComAMensagemDaCli()
    {
        // Arrange
        var caminho = Path.Combine(_pasta, "app.exe");
        await File.WriteAllBytesAsync(caminho, new byte[2048], TestContext.Current.CancellationToken);
        await _tool.AssinarAsync(caminho, cancellationToken: TestContext.Current.CancellationToken);

        // Act
        var resultado = await _tool.AssinarAsync(caminho, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.IsError.ShouldBe(true);
        ContextoTool.Dados(resultado).GetProperty("mensagem").GetString().ShouldBe("Arquivo já está assinado. Use --forcar para re-assinar");
    }

    [Fact]
    public async Task AssinarAsync_ComCaminhoRelativo_DeveFalharCitandoOParametro()
    {
        // Act
        var resultado = await _tool.AssinarAsync("app.exe", cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.IsError.ShouldBe(true);
        ContextoTool.Texto(resultado).ShouldContain("'arquivo'");
    }
}
