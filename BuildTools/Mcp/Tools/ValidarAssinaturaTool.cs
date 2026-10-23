using System.ComponentModel;
using BuildTools.Mcp.Resultados;
using BuildTools.Models;
using BuildTools.Resumos;
using BuildTools.Services;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace BuildTools.Mcp.Tools;

/// <summary>
/// Tool <c>validar_assinatura</c>: confere a assinatura de um arquivo .exe sem alterá-lo.
/// </summary>
/// <param name="executor">Executor das Tools.</param>
/// <param name="assinaturaArquivoService">Serviço de assinatura.</param>
[McpServerToolType]
public sealed class ValidarAssinaturaTool(ExecutorTool executor, IAssinaturaArquivoService assinaturaArquivoService)
{
    private static readonly FormatoResposta<AssinaturaArquivoResultado, AssinaturaResultadoMcp> _formato = new
    (
        McpJsonContext.Default.RespostaToolAssinaturaResultadoMcp,
        AssinaturaResultadoMcp.De,
        static r => FormatadorMarkdownMcp.RenderizarResumo(c => new ResumoAssinaturaArquivoMarkdown(c, r))
    );

    /// <summary>
    /// Confere se um arquivo .exe tem assinatura válida.
    /// </summary>
    /// <param name="arquivo">Arquivo .exe.</param>
    /// <returns>Resultado da Tool.</returns>
    [McpServerTool
    (
        Name = "validar_assinatura",
        ReadOnly = true,
        Destructive = false,
        Idempotent = true,
        OpenWorld = false,
        UseStructuredContent = true,
        OutputSchemaType = typeof(RespostaTool<AssinaturaResultadoMcp>)
    )]
    [Description("Confere se um arquivo .exe tem assinatura válida, sem alterar o arquivo. O campo 'sucesso' indica se a assinatura é válida.")]
    public Task<CallToolResult> ValidarAssinaturaAsync([Description("Caminho absoluto do arquivo .exe.")] string arquivo)
        => executor.ExecutarLeituraAsync
        (
            () =>
            {
                ValidadorEntradaMcp.ExigirCaminhoAbsoluto(nameof(arquivo), arquivo);

                return Task.Run(() => assinaturaArquivoService.Executar(arquivo, validar: true, forcar: false));
            },
            _formato
        );
}
