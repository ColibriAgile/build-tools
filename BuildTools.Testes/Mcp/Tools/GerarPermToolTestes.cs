using System.Diagnostics.CodeAnalysis;
using BuildTools.Mcp;
using BuildTools.Mcp.Tools;
using BuildTools.Models;
using BuildTools.Services;

namespace BuildTools.Testes.Mcp.Tools;

/// <summary>
/// Testes para a classe <see cref="GerarPermTool"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class GerarPermToolTestes
{
    private const string CHAVE = "chave-perm-secreta";

    private readonly ContextoTool _contexto = new();

    [Fact]
    public async Task GerarPermAsync_ComChaveNaVariavel_DeveGerarSemExporAChave()
    {
        // Arrange
        _contexto.VariaveisAmbiente.Obter(LeitorSegredosMcp.VARIAVEL_CHAVE_PERM).Returns(CHAVE);
        var servico = Substitute.For<IGerarPermService>();
        servico.GerarArquivosPerm(@"C:\perm\*.yml", CHAVE, @"C:\perm\saida")
            .Returns(new GerarPermResultado([new ArquivoPermProcessado(@"C:\perm\a.yml", @"C:\perm\saida\a.perm", 10)], @"C:\perm\saida"));

        var tool = new GerarPermTool(_contexto.Executor, servico, _contexto.LeitorSegredos);

        // Act
        var resultado = await tool.GerarPermAsync(@"C:\perm\*.yml", @"C:\perm\saida", TestContext.Current.CancellationToken);

        // Assert
        resultado.IsError.ShouldBe(false);
        ContextoTool.Dados(resultado).GetProperty("arquivos")[0].GetProperty("arquivoPerm").GetString().ShouldBe(@"C:\perm\saida\a.perm");
        ContextoTool.Json(resultado).ShouldNotContain(CHAVE);
        ContextoTool.Texto(resultado).ShouldNotContain(CHAVE);
    }

    [Fact]
    public async Task GerarPermAsync_SemChaveNaVariavel_DeveFalharSemGerar()
    {
        // Arrange
        var servico = Substitute.For<IGerarPermService>();
        var tool = new GerarPermTool(_contexto.Executor, servico, _contexto.LeitorSegredos);

        // Act
        var resultado = await tool.GerarPermAsync(@"C:\perm\*.yml", @"C:\perm\saida", TestContext.Current.CancellationToken);

        // Assert
        resultado.IsError.ShouldBe(true);
        ContextoTool.Texto(resultado).ShouldContain(LeitorSegredosMcp.VARIAVEL_CHAVE_PERM);
        servico.DidNotReceiveWithAnyArgs().GerarArquivosPerm(default!, default!, default);
    }
}
