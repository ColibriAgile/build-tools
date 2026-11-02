using System.Diagnostics.CodeAnalysis;
using BuildTools.Mcp.Tools;
using BuildTools.Models;
using BuildTools.Services;

namespace BuildTools.Testes.Mcp.Tools;

/// <summary>
/// Testes para a classe <see cref="LerManifestoTool"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class LerManifestoToolTestes
{
    private readonly ContextoTool _contexto = new();
    private readonly ILeitorManifestoService _leitor = Substitute.For<ILeitorManifestoService>();

    [Fact]
    public async Task LerManifestoAsync_ComLeitura_DevePublicarRegrasEDependencias()
    {
        // Arrange
        var origem = new ManifestoOrigemLido
        (
            "manifesto.server",
            "MeuPacote",
            "1.0.0",
            null,
            [new RegraManifestoLida(null, @"^.*\.cfg$", "cfg", [])],
            new Dictionary<string, string> { ["POS"] = "11.2.*" }
        );

        _leitor.LerAsync(@"C:\fonte").Returns(new LeituraManifesto(@"C:\fonte", origem, null));
        var tool = new LerManifestoTool(_contexto.Executor, _leitor);

        // Act
        var resultado = await tool.LerManifestoAsync(@"C:\fonte");

        // Assert
        resultado.IsError.ShouldBe(false);
        var dados = ContextoTool.Dados(resultado);
        dados.GetProperty("origem").GetProperty("dependencias").GetProperty("POS").GetString().ShouldBe("11.2.*");
        dados.GetProperty("origem").GetProperty("regras")[0].GetProperty("arquivos").GetArrayLength().ShouldBe(0);
        ContextoTool.Texto(resultado).ShouldContain("**nenhum arquivo**");
        ContextoTool.Texto(resultado).ShouldContain("POS 11.2.*");
    }

    [Fact]
    public async Task LerManifestoAsync_ComCaminhoRelativo_DeveFalharSemLer()
    {
        // Arrange
        var tool = new LerManifestoTool(_contexto.Executor, _leitor);

        // Act
        var resultado = await tool.LerManifestoAsync("fonte");

        // Assert
        resultado.IsError.ShouldBe(true);
        ContextoTool.Texto(resultado).ShouldContain("'pasta'");
        await _leitor.DidNotReceiveWithAnyArgs().LerAsync(default!);
    }
}
