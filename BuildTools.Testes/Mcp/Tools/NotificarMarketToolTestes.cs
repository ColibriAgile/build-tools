using System.Diagnostics.CodeAnalysis;
using BuildTools.Mcp;
using BuildTools.Mcp.Tools;
using BuildTools.Models;
using BuildTools.Services;

namespace BuildTools.Testes.Mcp.Tools;

/// <summary>
/// Testes para a classe <see cref="NotificarMarketTool"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class NotificarMarketToolTestes
{
    private const string PASTA = @"C:\saida";
    private const string URL = "https://qa-marketplace.exemplo";

    private readonly ContextoTool _contexto = new();
    private readonly IManifestoService _manifestoService = Substitute.For<IManifestoService>();
    private readonly IMarketplaceService _marketplaceService = Substitute.For<IMarketplaceService>();
    private readonly ManifestoDeploy _manifesto = new() { Nome = "MeuPacote", Versao = "1.0.0", Develop = true };

    public NotificarMarketToolTestes()
    {
        _manifestoService.LerManifestoDeployAsync(PASTA).Returns(_manifesto);
        _marketplaceService.ObterUrlMarketplace(Arg.Any<string>(), Arg.Any<string?>()).Returns(URL);
    }

    private NotificarMarketTool CriarTool(bool permitirProducao = false)
        => new(_contexto.Executor, _manifestoService, _marketplaceService, new OpcoesServidorMcp(permitirProducao));

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task NotificarMarketAsync_ConformeRespostaDoMarketplace_DeveRefletirSucessoEErro(bool notificou, bool erroEsperado)
    {
        // Arrange
        _marketplaceService.NotificarPacoteAsync(URL, _manifesto).Returns(notificou);

        // Act
        var resultado = await CriarTool().NotificarMarketAsync(PASTA, "stage", cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.IsError.ShouldBe(erroEsperado);
        var dados = ContextoTool.Dados(resultado);
        dados.GetProperty("nome").GetString().ShouldBe("MeuPacote");
        dados.GetProperty("sucesso").GetBoolean().ShouldBe(notificou);
        _marketplaceService.Received(1).ObterUrlMarketplace("stage", null);
    }

    [Fact]
    public async Task NotificarMarketAsync_EmProducaoSemLiberacao_DeveFalharSemNotificar()
    {
        // Act
        var resultado = await CriarTool().NotificarMarketAsync(PASTA, "producao", cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.IsError.ShouldBe(true);
        ContextoTool.Texto(resultado).ShouldContain("--permitir-producao");
        await _marketplaceService.DidNotReceiveWithAnyArgs().NotificarPacoteAsync(default!, default!);
        await _manifestoService.DidNotReceiveWithAnyArgs().LerManifestoDeployAsync(default!);
    }
}
