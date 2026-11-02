using System.ComponentModel;
using BuildTools.Mcp.Resultados;
using BuildTools.Models;
using BuildTools.Resumos;
using BuildTools.Services;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace BuildTools.Mcp.Tools;

/// <summary>
/// Tool <c>assinar</c>: assina um arquivo .exe.
/// </summary>
/// <param name="executor">Executor das Tools.</param>
/// <param name="assinaturaArquivoService">Serviço de assinatura.</param>
[McpServerToolType]
public sealed class AssinarTool(ExecutorTool executor, IAssinaturaArquivoService assinaturaArquivoService)
{
    private static readonly FormatoResposta<AssinaturaArquivoResultado, AssinaturaResultadoMcp> _formato = new
    (
        McpJsonContext.Default.RespostaToolAssinaturaResultadoMcp,
        AssinaturaResultadoMcp.De,
        static r => FormatadorMarkdownMcp.RenderizarResumo(c => new ResumoAssinaturaArquivoMarkdown(c, r)),
        static r => r.Sucesso
    );

    /// <summary>
    /// Assina um arquivo .exe.
    /// </summary>
    /// <param name="arquivo">Arquivo .exe.</param>
    /// <param name="forcar">Força a re-assinatura de arquivo já assinado.</param>
    /// <param name="cancellationToken">Token de cancelamento.</param>
    /// <returns>Resultado da Tool.</returns>
    [McpServerTool
    (
        Name = "assinar",
        ReadOnly = false,
        Destructive = true,
        Idempotent = false,
        OpenWorld = false,
        UseStructuredContent = true,
        OutputSchemaType = typeof(RespostaTool<AssinaturaResultadoMcp>)
    )]
    [Description("Assina um arquivo .exe (altera o arquivo). Para só conferir a assinatura, use validar_assinatura.")]
    public Task<CallToolResult> AssinarAsync
    (
        [Description("Caminho absoluto do arquivo .exe.")] string arquivo,
        [Description("Força a re-assinatura quando o arquivo já está assinado.")] bool forcar = false,
        CancellationToken cancellationToken = default
    )
        => executor.ExecutarAcaoAsync
        (
            () =>
            {
                ValidadorEntradaMcp.ExigirCaminhoAbsoluto(nameof(arquivo), arquivo);

                return Task.Run(() => assinaturaArquivoService.Executar(arquivo, validar: false, forcar), cancellationToken);
            },
            _formato,
            cancellationToken
        );
}
