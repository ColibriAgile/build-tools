using System.Diagnostics.CodeAnalysis;
using BuildTools.Mcp;
using BuildTools.Mcp.Tools;
using BuildTools.Models;
using BuildTools.Services;

namespace BuildTools.Testes.Mcp.Tools;

/// <summary>
/// Testes para a classe <see cref="EmpacotarTool"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class EmpacotarToolTestes
{
    private const string PASTA = @"C:\fonte\pacote";
    private const string SAIDA = @"C:\fonte\saida";
    private const string SENHA = "senha-super-secreta";

    private readonly ContextoTool _contexto = new();
    private readonly IEmpacotadorService _empacotadorService = Substitute.For<IEmpacotadorService>();
    private readonly EmpacotarTool _tool;

    public EmpacotarToolTestes()
    {
        _tool = new EmpacotarTool(_contexto.Executor, _empacotadorService, _contexto.LeitorSegredos);

        _empacotadorService
            .Empacotar(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<string?>())
            .Returns(new EmpacotamentoResultado(@"C:\fonte\saida\pacote.cmpkg", @"C:\fonte\saida\manifesto.dat", [new ArquivoIncluido("app.dll", 2048)]));
    }

    [Fact]
    public async Task EmpacotarAsync_ComUsarSenhaEVariavelDefinida_DeveUsarASenhaSemExporNoResultado()
    {
        // Arrange
        _contexto.VariaveisAmbiente.Obter(LeitorSegredosMcp.VARIAVEL_SENHA_PACOTE).Returns(SENHA);

        // Act
        var resultado = await _tool.EmpacotarAsync(PASTA, SAIDA, versao: "2.0.0", develop: true, usarSenha: true, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.IsError.ShouldBe(false);
        _empacotadorService.Received(1).Empacotar(PASTA, SAIDA, SENHA, "2.0.0", true, null);
        var dados = ContextoTool.Dados(resultado);
        dados.GetProperty("caminhoPacote").GetString().ShouldBe(@"C:\fonte\saida\pacote.cmpkg");
        dados.GetProperty("arquivosIncluidos")[0].GetProperty("tamanhoBytes").GetInt64().ShouldBe(2048);
        ContextoTool.Texto(resultado).ShouldContain("Resumo do empacotamento");
        ContextoTool.Json(resultado).ShouldNotContain(SENHA);
        ContextoTool.Texto(resultado).ShouldNotContain(SENHA);
    }

    [Fact]
    public async Task EmpacotarAsync_SemUsarSenha_DeveEmpacotarSemSenha()
    {
        // Act
        var resultado = await _tool.EmpacotarAsync(PASTA, SAIDA, scripts: @"C:\fonte\scripts", cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.IsError.ShouldBe(false);
        _empacotadorService.Received(1).Empacotar(PASTA, SAIDA, string.Empty, null, false, @"C:\fonte\scripts");
    }

    [Fact]
    public async Task EmpacotarAsync_ComUsarSenhaSemVariavel_DeveFalharSemEmpacotar()
    {
        // Act
        var resultado = await _tool.EmpacotarAsync(PASTA, SAIDA, usarSenha: true, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.IsError.ShouldBe(true);
        ContextoTool.Texto(resultado).ShouldContain(LeitorSegredosMcp.VARIAVEL_SENHA_PACOTE);
        _empacotadorService.DidNotReceiveWithAnyArgs().Empacotar(default!, default!);
    }

    [Theory]
    [InlineData(@"fonte\pacote", SAIDA, null, "pasta")]
    [InlineData(PASTA, @".\saida", null, "saida")]
    [InlineData(PASTA, SAIDA, @"scripts", "scripts")]
    public async Task EmpacotarAsync_ComCaminhoRelativo_DeveFalharCitandoOParametro(string pasta, string saida, string? scripts, string parametro)
    {
        // Act
        var resultado = await _tool.EmpacotarAsync(pasta, saida, scripts: scripts, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        resultado.IsError.ShouldBe(true);
        ContextoTool.Texto(resultado).ShouldContain($"'{parametro}'");
        _empacotadorService.DidNotReceiveWithAnyArgs().Empacotar(default!, default!);
    }
}
