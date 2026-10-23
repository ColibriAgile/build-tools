using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using BuildTools.Models;
using BuildTools.Services;

namespace BuildTools.Testes.Services;

/// <summary>
/// Testes para a classe <see cref="InstaladorMcpService"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class InstaladorMcpServiceTestes
{
    private const string CLAUDE = @"C:\local\bin\claude.exe";
    private const string CODEX = @"C:\codex\codex.exe";
    private const string EXE = @"C:\Sistema Colibri\bin\tools\BuildTools.exe";

    private readonly IExecutorProcessos _executor = Substitute.For<IExecutorProcessos>();
    private readonly ILocalizadorExecutavel _localizador = Substitute.For<ILocalizadorExecutavel>();
    private readonly IProcessoAtual _processo = Substitute.For<IProcessoAtual>();
    private readonly InstaladorMcpService _servico;
    private readonly List<(string Arquivo, string[] Argumentos)> _chamadas = [];

    public InstaladorMcpServiceTestes()
    {
        _processo.CaminhoProcesso.Returns(EXE);
        _processo.PastaBase.Returns(@"C:\Sistema Colibri\bin\tools\");
        _localizador.Localizar("claude").Returns(CLAUDE);
        _localizador.Localizar("codex").Returns(CODEX);
        ResponderCom(0);
        _servico = new InstaladorMcpService(_executor, _localizador, _processo);
    }

    private void ResponderCom(int codigoAdd, int codigoRemove = 0, string erro = "")
        => _executor.ExecutarAsync(Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>()).Returns
        (
            chamada =>
            {
                var argumentos = chamada.ArgAt<IReadOnlyList<string>>(1).ToArray();
                _chamadas.Add((chamada.ArgAt<string>(0), argumentos));

                return argumentos[1] == "add"
                    ? new ResultadoProcesso(codigoAdd, string.Empty, erro)
                    : new ResultadoProcesso(codigoRemove, string.Empty, erro);
            }
        );

    [Fact]
    public async Task InstalarAsync_ComOsDoisClientes_DeveRemoverEAdicionarComOsArgumentosExatos()
    {
        // Act
        var resultados = await _servico.InstalarAsync(ClienteMcp.Todos, permitirProducao: false);

        // Assert
        resultados.ShouldBe([new ResultadoClienteMcp("Claude Code", SituacaoClienteMcp.Registrado, null), new ResultadoClienteMcp("Codex", SituacaoClienteMcp.Registrado, null)]);
        _chamadas.Select(static c => $"{c.Arquivo} {string.Join(' ', c.Argumentos)}").ShouldBe
        (
            [
                $"{CLAUDE} mcp remove buildtools -s user",
                $"{CLAUDE} mcp add buildtools -s user -- {EXE} mcp",
                $"{CODEX} mcp remove buildtools",
                $"{CODEX} mcp add buildtools -- {EXE} mcp"
            ]
        );
        _chamadas.ShouldAllBe(static c => !c.Argumentos.Contains("-e") && !c.Argumentos.Contains("--env"));
    }

    [Fact]
    public async Task InstalarAsync_SoCodexComProducaoERegistroAnteriorAusente_DeveIgnorarAFalhaDoRemove()
    {
        // Arrange
        ResponderCom(codigoAdd: 0, codigoRemove: 1, erro: "No MCP server named 'buildtools' found.");

        // Act
        var resultados = await _servico.InstalarAsync(ClienteMcp.Codex, permitirProducao: true);

        // Assert
        resultados.ShouldHaveSingleItem().Situacao.ShouldBe(SituacaoClienteMcp.Registrado);
        _chamadas.Last().Argumentos.ShouldBe(["mcp", "add", "buildtools", "--", EXE, "mcp", "--permitir-producao"]);
        _chamadas.ShouldNotContain(static c => c.Arquivo == CLAUDE);
    }

    [Fact]
    public async Task InstalarAsync_ComClienteAusenteEFalhaNoOutro_DeveReportarCadaSituacao()
    {
        // Arrange
        _localizador.Localizar("claude").Returns((string?)null);
        ResponderCom(codigoAdd: 2, erro: "permissão negada\n");

        // Act
        var resultados = await _servico.InstalarAsync(ClienteMcp.Todos, permitirProducao: false);

        // Assert
        resultados[0].ShouldBe(new ResultadoClienteMcp("Claude Code", SituacaoClienteMcp.ClienteAusente, "'claude' não encontrado no PATH."));
        resultados[1].ShouldBe(new ResultadoClienteMcp("Codex", SituacaoClienteMcp.Falha, "permissão negada"));
    }

    [Theory]
    // Saídas reais com registro ausente: claude 2.1.309 (código 1, stderr) e codex-cli 0.164.0 (código 0, stdout).
    [InlineData(1, "", "No MCP server named \"buildtools\" in user scope\n", SituacaoClienteMcp.NaoRegistrado)]
    [InlineData(0, "No MCP server named 'buildtools' found.\n", "", SituacaoClienteMcp.NaoRegistrado)]
    [InlineData(0, "Removed MCP server buildtools\n", "", SituacaoClienteMcp.Removido)]
    [InlineData(1, "", "permissão negada\n", SituacaoClienteMcp.Falha)]
    [InlineData(-1, "", "Tempo limite de 60 s excedido ao executar claude.exe.", SituacaoClienteMcp.Falha)]
    public async Task RemoverAsync_ConformeSaidaDaCli_DeveIndicarNaoRegistradoRemovidoOuFalha(int codigo, string saida, string erro, SituacaoClienteMcp esperado)
    {
        // Arrange
        _executor.ExecutarAsync(CLAUDE, Arg.Any<IReadOnlyList<string>>()).Returns(new ResultadoProcesso(codigo, saida, erro));

        // Act
        var resultados = await _servico.RemoverAsync(ClienteMcp.Claude);

        // Assert
        resultados.ShouldHaveSingleItem().Situacao.ShouldBe(esperado);
        await _executor.Received(1).ExecutarAsync(CLAUDE, Arg.Is<IReadOnlyList<string>>(static a => a.SequenceEqual(new[] { "mcp", "remove", "buildtools", "-s", "user" })));
    }

    [Fact]
    public async Task RemoverAsync_ComFalha_DeveDevolverODetalheDaCli()
    {
        // Arrange
        _executor.ExecutarAsync(CODEX, Arg.Any<IReadOnlyList<string>>()).Returns(new ResultadoProcesso(-1, string.Empty, "Tempo limite de 60 s excedido ao executar codex.exe."));

        // Act
        var resultados = await _servico.RemoverAsync(ClienteMcp.Codex);

        // Assert
        resultados.ShouldHaveSingleItem().ShouldBe(new ResultadoClienteMcp("Codex", SituacaoClienteMcp.Falha, "Tempo limite de 60 s excedido ao executar codex.exe."));
    }

    [Fact]
    public async Task InstalarAsync_QuandoACliDeUmClienteNaoInicia_DeveReportarFalhaESeguirParaOOutro()
    {
        // Arrange
        _executor.ExecutarAsync(CLAUDE, Arg.Is<IReadOnlyList<string>>(static a => a[1] == "add"))
            .Returns<ResultadoProcesso>(static _ => throw new Win32Exception(5, "Acesso negado"));

        // Act
        var resultados = await _servico.InstalarAsync(ClienteMcp.Todos, permitirProducao: false);

        // Assert
        resultados.ShouldBe([new ResultadoClienteMcp("Claude Code", SituacaoClienteMcp.Falha, "Acesso negado"), new ResultadoClienteMcp("Codex", SituacaoClienteMcp.Registrado, null)]);
    }

    [Fact]
    public async Task RemoverAsync_QuandoACliDeUmClienteNaoInicia_DeveReportarFalhaESeguirParaOOutro()
    {
        // Arrange
        _executor.ExecutarAsync(CLAUDE, Arg.Any<IReadOnlyList<string>>())
            .Returns<ResultadoProcesso>(static _ => throw new InvalidOperationException("Processo não iniciado"));

        // Act
        var resultados = await _servico.RemoverAsync(ClienteMcp.Todos);

        // Assert
        resultados.ShouldBe([new ResultadoClienteMcp("Claude Code", SituacaoClienteMcp.Falha, "Processo não iniciado"), new ResultadoClienteMcp("Codex", SituacaoClienteMcp.Removido, null)]);
    }
}
