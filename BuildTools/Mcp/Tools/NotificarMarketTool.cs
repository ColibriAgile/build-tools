using System.ComponentModel;
using BuildTools.Mcp.Resultados;
using BuildTools.Services;
using BuildTools.Validation;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace BuildTools.Mcp.Tools;

/// <summary>
/// Tool <c>notificar_market</c>: notifica o marketplace sobre o Pacote do manifesto.dat de uma pasta, sem upload.
/// </summary>
/// <param name="executor">Executor das Tools.</param>
/// <param name="manifestoService">Serviço de manifestos.</param>
/// <param name="marketplaceService">Serviço do marketplace.</param>
/// <param name="opcoes">Opções do servidor MCP (Liberação de produção).</param>
[McpServerToolType]
public sealed class NotificarMarketTool
(
    ExecutorTool executor,
    IManifestoService manifestoService,
    IMarketplaceService marketplaceService,
    OpcoesServidorMcp opcoes
)
{
    private static readonly FormatoResposta<NotificarMarketResultadoMcp, NotificarMarketResultadoMcp> _formato = new
    (
        McpJsonContext.Default.RespostaToolNotificarMarketResultadoMcp,
        static r => r,
        static r => $"# Notificação do marketplace\n\n- **Pacote**: {r.Nome} v{r.Versao} (develop: {(r.Develop ? "sim" : "não")})\n- **URL**: {r.UrlMarketplace}\n- **Resultado**: {(r.Sucesso ? "notificado" : "falha na notificação")}",
        static r => r.Sucesso
    );

    /// <summary>
    /// Notifica o marketplace sobre o Pacote do manifesto.dat da pasta.
    /// </summary>
    /// <param name="pasta">Pasta com o manifesto.dat.</param>
    /// <param name="ambiente">Ambiente do marketplace.</param>
    /// <param name="mktUrl">URL do marketplace.</param>
    /// <param name="cancellationToken">Token de cancelamento.</param>
    /// <returns>Resultado da Tool.</returns>
    [McpServerTool
    (
        Name = "notificar_market",
        ReadOnly = false,
        Destructive = true,
        Idempotent = false,
        OpenWorld = true,
        UseStructuredContent = true,
        OutputSchemaType = typeof(RespostaTool<NotificarMarketResultadoMcp>)
    )]
    [Description("Notifica o marketplace sobre o Pacote descrito no manifesto.dat de uma pasta, sem enviar ao S3. Ação externa. O ambiente 'producao' exige que o servidor tenha sido iniciado com --permitir-producao.")]
    public Task<CallToolResult> NotificarMarketAsync
    (
        [Description("Caminho absoluto da pasta que contém o manifesto.dat.")] string pasta,
        [Description("Ambiente: desenvolvimento, stage ou producao.")] string ambiente = "desenvolvimento",
        [Description("URL do marketplace. Sem valor, usa a URL padrão do ambiente (opcional).")] string? mktUrl = null,
        CancellationToken cancellationToken = default
    )
        => executor.ExecutarAcaoAsync
        (
            async () =>
            {
                ValidadorEntradaMcp.ExigirCaminhoAbsoluto(nameof(pasta), pasta);
                AmbienteValidator.ValidarAmbiente(ambiente);
                GuardaProducao.Verificar(ambiente, opcoes);

                var manifesto = await manifestoService.LerManifestoDeployAsync(pasta).ConfigureAwait(false);
                var url = marketplaceService.ObterUrlMarketplace(ambiente, mktUrl);
                var sucesso = await marketplaceService.NotificarPacoteAsync(url, manifesto).ConfigureAwait(false);

                return new NotificarMarketResultadoMcp(url, manifesto.Nome, manifesto.Versao, manifesto.Develop, sucesso);
            },
            _formato,
            cancellationToken
        );
}
