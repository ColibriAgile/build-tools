using System.Diagnostics.CodeAnalysis;
using BuildTools.Mcp;
using BuildTools.Mcp.Tools;
using BuildTools.Models;
using BuildTools.Services;
using Spectre.Console;

namespace BuildTools.Testes.Mcp.Tools;

/// <summary>
/// Testes para a classe <see cref="DeployTool"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class DeployToolTestes
{
    private const string PASTA = @"C:\deploy";

    private readonly ContextoTool _contexto = new();
    private readonly IDeployService _deployService = Substitute.For<IDeployService>();

    private DeployTool CriarTool(bool permitirProducao = false)
        => new(_contexto.Executor, _deployService, new OpcoesServidorMcp(permitirProducao));

    private void ConfigurarResultado(int enviados, int falharam)
    {
        _deployService
            .ExecutarDeployAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<bool>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<string?>())
            .Returns
            (
                _ =>
                {
                    _contexto.ConsoleRoteado.MarkupLine("[yellow][[WARN]] Arquivo .cmpkg não encontrado para manifesto outro.dat[/]");

                    return new DeployResultado
                    {
                        Ambiente = "desenvolvimento",
                        ArquivosEnviados = [.. Enumerable.Range(0, enviados).Select(static i => new DeployArquivo { NomeArquivoS3 = $"p{i}.cmpkg" })],
                        ArquivosFalharam = [.. Enumerable.Range(0, falharam).Select(static i => new DeployArquivo { NomeArquivoS3 = $"f{i}.cmpkg", MensagemErro = "falha" })]
                    };
                }
            );
    }

    [Fact]
    public async Task DeployAsync_EmProducaoSemLiberacao_DeveFalharSemChamarODeploy()
    {
        // Act
        var resultado = await CriarTool().DeployAsync(PASTA, "producao", cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.IsError.ShouldBe(true);
        ContextoTool.Texto(resultado).ShouldContain("--permitir-producao");
        await _deployService.DidNotReceiveWithAnyArgs().ExecutarDeployAsync(default!, default!, default!);
    }

    [Fact]
    public async Task DeployAsync_EmProducaoComLiberacao_DeveExecutarSemSimulacaoECredenciaisDoAmbiente()
    {
        // Arrange
        ConfigurarResultado(enviados: 1, falharam: 0);

        // Act
        var resultado = await CriarTool(permitirProducao: true).DeployAsync(PASTA, "producao", forcar: true, awsRegion: "sa-east-1", cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.IsError.ShouldBe(false);
        await _deployService.Received(1).ExecutarDeployAsync(PASTA, "producao", "ncr-colibri-prod", null, false, true, null, null, "sa-east-1");
    }

    [Fact]
    public async Task DeployAsync_ComAvisoDoServico_DeveDevolverOAvisoNasMensagensENoTexto()
    {
        // Arrange
        ConfigurarResultado(enviados: 1, falharam: 0);

        // Act
        var resultado = await CriarTool().DeployAsync(PASTA, bucket: "outro-bucket", cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        var mensagem = resultado.StructuredContent!.Value.GetProperty("mensagens")[0];
        mensagem.GetProperty("nivel").GetString().ShouldBe("WARN");
        mensagem.GetProperty("texto").GetString().ShouldBe("Arquivo .cmpkg não encontrado para manifesto outro.dat");
        ContextoTool.Texto(resultado).ShouldContain("**WARN**: Arquivo .cmpkg não encontrado");
        await _deployService.Received(1).ExecutarDeployAsync(PASTA, "desenvolvimento", "outro-bucket", null, false, false, null, null, null);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    public async Task DeployAsync_SemEnvioOuComFalha_DeveMarcarErroComResultadoEstruturado(int enviados, int falharam)
    {
        // Arrange
        ConfigurarResultado(enviados, falharam);

        // Act
        var resultado = await CriarTool().DeployAsync(PASTA, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.IsError.ShouldBe(true);
        ContextoTool.Dados(resultado).GetProperty("falharam").GetArrayLength().ShouldBe(falharam);
    }

    [Theory]
    [InlineData(@"deploy", "desenvolvimento", "'pasta'")]
    [InlineData(PASTA, "homologacao", "homologacao")]
    public async Task DeployAsync_ComEntradaInvalida_DeveFalharSemChamarODeploy(string pasta, string ambiente, string trecho)
    {
        // Act
        var resultado = await CriarTool().DeployAsync(pasta, ambiente, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.IsError.ShouldBe(true);
        ContextoTool.Texto(resultado).ShouldContain(trecho);
        await _deployService.DidNotReceiveWithAnyArgs().ExecutarDeployAsync(default!, default!, default!);
    }
}
