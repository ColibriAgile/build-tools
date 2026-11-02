using System.Diagnostics.CodeAnalysis;
using BuildTools.Services;

namespace BuildTools.Testes.Services;

/// <summary>
/// Testes para a classe <see cref="ComandoServidorMcp"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class ComandoServidorMcpTestes
{
    [Theory]
    [InlineData(false, new[] { "mcp" })]
    [InlineData(true, new[] { "mcp", "--permitir-producao" })]
    public void Montar_ComExecutavelPublicado_DeveUsarOProprioExe(bool permitirProducao, string[] argumentosEsperados)
    {
        // Act
        var comando = ComandoServidorMcp.Montar(@"C:\Sistema Colibri\bin\tools\BuildTools.exe", @"C:\Sistema Colibri\bin\tools\", permitirProducao);

        // Assert
        comando.Comando.ShouldBe(@"C:\Sistema Colibri\bin\tools\BuildTools.exe");
        comando.Argumentos.ShouldBe(argumentosEsperados);
    }

    [Fact]
    public void Montar_ComProcessoDotnet_DeveUsarODotnetComADll()
    {
        // Act
        var comando = ComandoServidorMcp.Montar(@"C:\Program Files\dotnet\dotnet.exe", @"D:\build-tools\bin\", permitirProducao: false);

        // Assert
        comando.Comando.ShouldBe(@"C:\Program Files\dotnet\dotnet.exe");
        comando.Argumentos.ShouldBe([@"D:\build-tools\bin\BuildTools.dll", "mcp"]);
    }
}
