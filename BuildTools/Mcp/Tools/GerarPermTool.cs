using System.ComponentModel;
using BuildTools.Mcp.Resultados;
using BuildTools.Models;
using BuildTools.Resumos;
using BuildTools.Services;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace BuildTools.Mcp.Tools;

/// <summary>
/// Tool <c>gerar_perm</c>: gera arquivos .perm criptografados a partir de arquivos .yml.
/// </summary>
/// <param name="executor">Executor das Tools.</param>
/// <param name="gerarPermService">Serviço de geração de .perm.</param>
/// <param name="leitorSegredos">Leitor da chave de criptografia.</param>
[McpServerToolType]
public sealed class GerarPermTool(ExecutorTool executor, IGerarPermService gerarPermService, LeitorSegredosMcp leitorSegredos)
{
    private static readonly FormatoResposta<GerarPermResultado, GerarPermResultadoMcp> _formato = new
    (
        McpJsonContext.Default.RespostaToolGerarPermResultadoMcp,
        GerarPermResultadoMcp.De,
        static r => FormatadorMarkdownMcp.RenderizarResumo(c => new ResumoGerarPermMarkdown(c, r))
    );

    /// <summary>
    /// Gera arquivos .perm a partir de um arquivo .yml ou de uma máscara.
    /// </summary>
    /// <param name="origem">Arquivo .yml ou máscara.</param>
    /// <param name="destino">Pasta de saída.</param>
    /// <param name="cancellationToken">Token de cancelamento.</param>
    /// <returns>Resultado da Tool.</returns>
    [McpServerTool
    (
        Name = "gerar_perm",
        ReadOnly = false,
        Destructive = true,
        Idempotent = false,
        OpenWorld = false,
        UseStructuredContent = true,
        OutputSchemaType = typeof(RespostaTool<GerarPermResultadoMcp>)
    )]
    [Description("Gera arquivos .perm criptografados a partir de arquivos .yml. A chave vem da variável de ambiente BUILDTOOLS_CHAVE_PERM do servidor.")]
    public Task<CallToolResult> GerarPermAsync
    (
        [Description(@"Caminho absoluto do arquivo .yml ou máscara (ex.: C:\Permissoes\*.yml).")] string origem,
        [Description("Caminho absoluto da pasta de saída dos arquivos .perm.")] string destino,
        CancellationToken cancellationToken = default
    )
        => executor.ExecutarAcaoAsync
        (
            () =>
            {
                ValidadorEntradaMcp.ExigirCaminhoAbsoluto(nameof(origem), origem);
                ValidadorEntradaMcp.ExigirCaminhoAbsoluto(nameof(destino), destino);
                var chave = leitorSegredos.ObterChavePerm();

                return Task.Run(() => gerarPermService.GerarArquivosPerm(origem, chave, destino), cancellationToken);
            },
            _formato,
            cancellationToken
        );
}
