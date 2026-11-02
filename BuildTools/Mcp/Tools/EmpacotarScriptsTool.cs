using System.ComponentModel;
using BuildTools.Mcp.Resultados;
using BuildTools.Models;
using BuildTools.Resumos;
using BuildTools.Services;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace BuildTools.Mcp.Tools;

/// <summary>
/// Tool <c>empacotar_scripts</c>: gera os zips de scripts SQL de uma pasta.
/// </summary>
/// <param name="executor">Executor das Tools.</param>
/// <param name="empacotadorScriptsService">Serviço de empacotamento de scripts.</param>
[McpServerToolType]
public sealed class EmpacotarScriptsTool(ExecutorTool executor, IEmpacotadorScriptsService empacotadorScriptsService)
{
    private static readonly FormatoResposta<EmpacotamentoScriptResultado, EmpacotarScriptsResultadoMcp> _formato = new
    (
        McpJsonContext.Default.RespostaToolEmpacotarScriptsResultadoMcp,
        EmpacotarScriptsResultadoMcp.De,
        static r => FormatadorMarkdownMcp.RenderizarResumo(c => new ResumoScriptsMarkdown(c, r))
    );

    /// <summary>
    /// Empacota os scripts SQL de uma pasta em zips.
    /// </summary>
    /// <param name="pasta">Pasta de origem dos scripts.</param>
    /// <param name="saida">Pasta de saída dos zips.</param>
    /// <param name="padronizarNomes">Padroniza os nomes dos zips gerados.</param>
    /// <param name="cancellationToken">Token de cancelamento.</param>
    /// <returns>Resultado da Tool.</returns>
    [McpServerTool
    (
        Name = "empacotar_scripts",
        ReadOnly = false,
        Destructive = true,
        Idempotent = false,
        OpenWorld = false,
        UseStructuredContent = true,
        OutputSchemaType = typeof(RespostaTool<EmpacotarScriptsResultadoMcp>)
    )]
    [Description("Empacota os scripts SQL (.sql/.migration) de uma pasta organizada com config.json e subpastas numeradas em arquivos zip.")]
    public Task<CallToolResult> EmpacotarScriptsAsync
    (
        [Description("Caminho absoluto da pasta de origem dos scripts.")] string pasta,
        [Description("Caminho absoluto da pasta de saída dos zips.")] string saida,
        [Description("Padroniza os nomes dos zips gerados.")] bool padronizarNomes = true,
        CancellationToken cancellationToken = default
    )
        => executor.ExecutarAcaoAsync
        (
            () =>
            {
                ValidadorEntradaMcp.ExigirCaminhoAbsoluto(nameof(pasta), pasta);
                ValidadorEntradaMcp.ExigirCaminhoAbsoluto(nameof(saida), saida);

                return Task.Run(() => empacotadorScriptsService.Empacotar(pasta, saida, padronizarNomes, silencioso: false), cancellationToken);
            },
            _formato,
            cancellationToken
        );
}
