using System.Diagnostics.CodeAnalysis;
using BuildTools.Mcp.Tools;
using BuildTools.Models;
using BuildTools.Services;

namespace BuildTools.Testes.Mcp.Tools;

/// <summary>
/// Testes para a classe <see cref="PlanejarDeployTool"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class PlanejarDeployToolTestes
{
    private const string PASTA = @"C:\deploy";

    private readonly ContextoTool _contexto = new();
    private readonly IPlanejadorDeployService _planejador = Substitute.For<IPlanejadorDeployService>();

    [Fact]
    public async Task PlanejarDeployAsync_EmProducaoSemLiberacao_DevePlanejarComBucketPadraoEDescreverARenomeacao()
    {
        // Arrange
        var pacote = new PacotePlanejado
        (
            "manifesto.dat",
            "MeuPacote",
            "1.0.0",
            false,
            "clb_meupacote_1_0_0.cmpkg",
            false,
            @"C:\deploy\gerado.cmpkg",
            "packages/clb_meupacote_1_0_0.cmpkg",
            "https://b.s3.us-east-2.amazonaws.com/packages/clb_meupacote_1_0_0.cmpkg",
            ExistenciaS3.NaoVerificado,
            null
        );

        _planejador.PlanejarAsync(PASTA, "producao", "ncr-colibri-prod", null, null)
            .Returns(new PlanoDeploy("producao", "ncr-colibri-prod", "us-east-2", "https://mkt", false, [pacote]));

        var tool = new PlanejarDeployTool(_contexto.Executor, _planejador);

        // Act
        var resultado = await tool.PlanejarDeployAsync(PASTA, "producao");

        // Assert
        resultado.IsError.ShouldBe(false);
        var publicado = ContextoTool.Dados(resultado).GetProperty("pacotes")[0];
        publicado.GetProperty("existenciaS3").GetString().ShouldBe("NaoVerificado");
        publicado.GetProperty("renomearDe").GetString().ShouldBe(@"C:\deploy\gerado.cmpkg");
        ContextoTool.Texto(resultado).ShouldContain("o deploy renomearia gerado.cmpkg");
    }
}
