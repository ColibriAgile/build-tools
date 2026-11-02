using System.ComponentModel;
using BuildTools.Mcp.Resultados;
using BuildTools.Models;
using BuildTools.Resumos;
using BuildTools.Services;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace BuildTools.Mcp.Tools;

/// <summary>
/// Tool <c>gerar_eventos</c>: gera o eventos.json a partir de arquivos *.eventos.pas.
/// </summary>
/// <param name="executor">Executor das Tools.</param>
/// <param name="gerarEventosService">Serviço de geração de eventos.</param>
[McpServerToolType]
public sealed class GerarEventosTool(ExecutorTool executor, IGerarEventosService gerarEventosService)
{
    private static readonly FormatoResposta<GerarEventosResultado, GerarEventosResultadoMcp> _formato = new
    (
        McpJsonContext.Default.RespostaToolGerarEventosResultadoMcp,
        GerarEventosResultadoMcp.De,
        static r => FormatadorMarkdownMcp.RenderizarResumo(c => new ResumoGerarEventosMarkdown(c, r))
    );

    /// <summary>
    /// Gera o eventos.json a partir das pastas de origem.
    /// </summary>
    /// <param name="pastasOrigem">Pastas onde buscar arquivos *.eventos.pas.</param>
    /// <param name="arquivoDestino">Arquivo .json ou pasta de saída.</param>
    /// <param name="cancellationToken">Token de cancelamento.</param>
    /// <returns>Resultado da Tool.</returns>
    [McpServerTool
    (
        Name = "gerar_eventos",
        ReadOnly = false,
        Destructive = true,
        Idempotent = false,
        OpenWorld = false,
        UseStructuredContent = true,
        OutputSchemaType = typeof(RespostaTool<GerarEventosResultadoMcp>)
    )]
    [Description("Gera o arquivo eventos.json a partir dos arquivos *.eventos.pas das pastas de origem.")]
    public Task<CallToolResult> GerarEventosAsync
    (
        [Description("Caminhos absolutos das pastas onde buscar arquivos *.eventos.pas.")] string[] pastasOrigem,
        [Description("Caminho absoluto do arquivo .json final ou da pasta de saída.")] string arquivoDestino,
        CancellationToken cancellationToken = default
    )
        => executor.ExecutarAcaoAsync
        (
            () =>
            {
                if (pastasOrigem is null || pastasOrigem.Length == 0)
                    throw new ArgumentException($"O parâmetro '{nameof(pastasOrigem)}' precisa de pelo menos uma pasta.", nameof(pastasOrigem));

                foreach (var pastaOrigem in pastasOrigem)
                    ValidadorEntradaMcp.ExigirCaminhoAbsoluto(nameof(pastasOrigem), pastaOrigem);

                ValidadorEntradaMcp.ExigirCaminhoAbsoluto(nameof(arquivoDestino), arquivoDestino);

                return Task.Run(() => gerarEventosService.GerarEventosJson(pastasOrigem, arquivoDestino), cancellationToken);
            },
            _formato,
            cancellationToken
        );
}
