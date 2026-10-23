using System.Diagnostics.CodeAnalysis;
using BuildTools.Services;

namespace BuildTools.Testes.Services;

/// <summary>
/// Testes para a classe <see cref="ExecutorProcessos"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class ExecutorProcessosTestes : IDisposable
{
    private readonly string _pasta = Path.Combine(Path.GetTempPath(), $"executor processos {Guid.NewGuid():N}");

    public ExecutorProcessosTestes()
    {
        Directory.CreateDirectory(_pasta);
    }

    public void Dispose() => Directory.Delete(_pasta, recursive: true);

    [Fact]
    public async Task ExecutarAsync_ComCmdEmPastaComEspaco_DevePassarArgumentosIntegrosEDevolverCodigoDeSaida()
    {
        // Arrange
        var script = Path.Combine(_pasta, "eco teste.cmd");
        await File.WriteAllTextAsync(script, "@echo off\r\necho [%~1][%~2][%~3]\r\necho erro 1>&2\r\nexit /b 3\r\n", TestContext.Current.CancellationToken);

        // Act
        var resultado = await new ExecutorProcessos().ExecutarAsync(script, ["mcp", @"C:\Sistema Colibri\bin\tools\BuildTools.exe", "--"]);

        // Assert
        resultado.CodigoSaida.ShouldBe(3);
        resultado.Saida.Trim().ShouldBe(@"[mcp][C:\Sistema Colibri\bin\tools\BuildTools.exe][--]");
        resultado.Erro.Trim().ShouldBe("erro");
    }

    [Fact]
    public void CriarInicio_ComExe_DeveUsarArgumentList()
    {
        // Act
        var info = ExecutorProcessos.CriarInicio(@"C:\local\bin\claude.exe", ["mcp", "add", @"C:\Sistema Colibri\BuildTools.exe"]);

        // Assert
        info.FileName.ShouldBe(@"C:\local\bin\claude.exe");
        info.ArgumentList.ShouldBe(["mcp", "add", @"C:\Sistema Colibri\BuildTools.exe"]);
        info.UseShellExecute.ShouldBeFalse();
        info.CreateNoWindow.ShouldBeTrue();
    }

    [Theory]
    [InlineData("mcp", "mcp")]
    [InlineData(@"C:\Sistema Colibri\x.exe", @"""C:\Sistema Colibri\x.exe""")]
    [InlineData("a&b", @"""a&b""")]
    [InlineData("", @"""""")]
    public void Citar_ConformeConteudo_DeveColocarAspasSoQuandoNecessario(string valor, string esperado)
    {
        // Act & Assert
        ExecutorProcessos.Citar(valor).ShouldBe(esperado);
    }
}
