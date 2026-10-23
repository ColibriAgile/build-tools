using System.ComponentModel;
using BuildTools.Mcp.Resultados;
using BuildTools.Models;
using BuildTools.Resumos;
using BuildTools.Services;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace BuildTools.Mcp.Tools;

/// <summary>
/// Tool <c>empacotar</c>: gera um Pacote .cmpkg conforme o Manifesto de origem.
/// </summary>
/// <param name="executor">Executor das Tools.</param>
/// <param name="empacotadorService">Serviço de empacotamento.</param>
/// <param name="leitorSegredos">Leitor da senha do Pacote.</param>
[McpServerToolType]
public sealed class EmpacotarTool(ExecutorTool executor, IEmpacotadorService empacotadorService, LeitorSegredosMcp leitorSegredos)
{
    private static readonly FormatoResposta<EmpacotamentoResultado, EmpacotarResultadoMcp> _formato = new
    (
        McpJsonContext.Default.RespostaToolEmpacotarResultadoMcp,
        EmpacotarResultadoMcp.De,
        static r => FormatadorMarkdownMcp.RenderizarResumo(c => new ResumoCmpkgMarkdown(c, r))
    );

    /// <summary>
    /// Empacota os arquivos de uma pasta num Pacote .cmpkg.
    /// </summary>
    /// <param name="pasta">Pasta de origem, com o Manifesto de origem.</param>
    /// <param name="saida">Pasta de saída do Pacote.</param>
    /// <param name="versao">Versão que sobrescreve a do manifesto.</param>
    /// <param name="develop">Marca o Pacote como versão de desenvolvimento.</param>
    /// <param name="scripts">Pasta de scripts.</param>
    /// <param name="usarSenha">Protege o Pacote com a senha da variável de ambiente.</param>
    /// <param name="cancellationToken">Token de cancelamento.</param>
    /// <returns>Resultado da Tool.</returns>
    [McpServerTool
    (
        Name = "empacotar",
        ReadOnly = false,
        Destructive = true,
        Idempotent = false,
        OpenWorld = false,
        UseStructuredContent = true,
        OutputSchemaType = typeof(RespostaTool<EmpacotarResultadoMcp>)
    )]
    [Description("Empacota os arquivos de uma pasta num Pacote .cmpkg conforme o Manifesto de origem (manifesto.server ou manifesto.local) e grava o Manifesto expandido (manifesto.dat) na origem e na saída.")]
    public Task<CallToolResult> EmpacotarAsync
    (
        [Description("Caminho absoluto da pasta de origem, que contém o Manifesto de origem.")] string pasta,
        [Description("Caminho absoluto da pasta de saída do Pacote.")] string saida,
        [Description("Versão do Pacote. Sobrescreve a versão do manifesto (opcional).")] string? versao = null,
        [Description("Marca o Pacote como versão de desenvolvimento.")] bool develop = false,
        [Description("Caminho absoluto da pasta de scripts: zips *scripts*.zip prontos ou scripts brutos com config.json (opcional).")] string? scripts = null,
        [Description("Protege o Pacote com a senha da variável de ambiente BUILDTOOLS_SENHA_PACOTE do servidor.")] bool usarSenha = false,
        CancellationToken cancellationToken = default
    )
        => executor.ExecutarAcaoAsync
        (
            () =>
            {
                ValidadorEntradaMcp.ExigirCaminhoAbsoluto(nameof(pasta), pasta);
                ValidadorEntradaMcp.ExigirCaminhoAbsoluto(nameof(saida), saida);
                var pastaScripts = ValidadorEntradaMcp.ExigirCaminhoAbsolutoOpcional(nameof(scripts), scripts);
                var senha = usarSenha ? leitorSegredos.ObterSenhaPacote() : string.Empty;

                return Task.Run(() => empacotadorService.Empacotar(pasta, saida, senha, versao, develop, pastaScripts), cancellationToken);
            },
            _formato,
            cancellationToken
        );
}
