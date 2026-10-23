using System.ComponentModel;
using BuildTools.Commands;
using BuildTools.Mcp.Resultados;
using BuildTools.Models;
using BuildTools.Resumos;
using BuildTools.Services;
using BuildTools.Validation;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace BuildTools.Mcp.Tools;

/// <summary>
/// Tool <c>deploy</c>: envia os Pacotes ao S3 e notifica o marketplace.
/// </summary>
/// <param name="executor">Executor das Tools.</param>
/// <param name="deployService">Serviço de deploy.</param>
/// <param name="opcoes">Opções do servidor MCP (Liberação de produção).</param>
[McpServerToolType]
public sealed class DeployTool(ExecutorTool executor, IDeployService deployService, OpcoesServidorMcp opcoes)
{
    private static readonly FormatoResposta<DeployResultado, DeployResultadoMcp> _formato = new
    (
        McpJsonContext.Default.RespostaToolDeployResultadoMcp,
        DeployResultadoMcp.De,
        static r => FormatadorMarkdownMcp.RenderizarResumo(c => new ResumoDeployMarkdown(c, r)),
        static r => r is { ArquivosFalharam.Count: 0, ArquivosEnviados.Count: > 0 }
    );

    /// <summary>
    /// Envia os Pacotes de uma pasta ao S3 e notifica o marketplace.
    /// </summary>
    /// <param name="pasta">Pasta com os Manifestos expandidos e os Pacotes.</param>
    /// <param name="ambiente">Ambiente do deploy.</param>
    /// <param name="mktUrl">URL do marketplace.</param>
    /// <param name="forcar">Envia mesmo quando o Pacote já existe no S3.</param>
    /// <param name="bucket">Bucket S3 de destino.</param>
    /// <param name="awsRegion">Região AWS.</param>
    /// <param name="cancellationToken">Token de cancelamento.</param>
    /// <returns>Resultado da Tool.</returns>
    [McpServerTool
    (
        Name = "deploy",
        ReadOnly = false,
        Destructive = true,
        Idempotent = false,
        OpenWorld = true,
        UseStructuredContent = true,
        OutputSchemaType = typeof(RespostaTool<DeployResultadoMcp>)
    )]
    [Description("Envia os Pacotes .cmpkg de uma pasta ao AWS S3 e notifica o marketplace. Ação externa: use planejar_deploy antes. O ambiente 'producao' exige que o servidor tenha sido iniciado com --permitir-producao. As credenciais AWS vêm das variáveis de ambiente do servidor.")]
    public Task<CallToolResult> DeployAsync
    (
        [Description("Caminho absoluto da pasta com os Manifestos expandidos (*.dat) e os Pacotes .cmpkg.")] string pasta,
        [Description("Ambiente: desenvolvimento, stage ou producao.")] string ambiente = "desenvolvimento",
        [Description("URL do marketplace. Sem valor, usa a URL padrão do ambiente (opcional).")] string? mktUrl = null,
        [Description("Envia mesmo quando o Pacote já existe no S3 (sobrescreve).")] bool forcar = false,
        [Description("Bucket S3 de destino. Sem valor, usa ncr-colibri-prod (opcional).")] string? bucket = null,
        [Description("Região AWS. Sem valor, usa AWS_REGION ou us-east-2 (opcional).")] string? awsRegion = null,
        CancellationToken cancellationToken = default
    )
        => executor.ExecutarAcaoAsync
        (
            () =>
            {
                ValidadorEntradaMcp.ExigirCaminhoAbsoluto(nameof(pasta), pasta);
                AmbienteValidator.ValidarAmbiente(ambiente);
                GuardaProducao.Verificar(ambiente, opcoes);
                var bucketFinal = string.IsNullOrWhiteSpace(bucket) ? DeployCommand.BUCKET_PADRAO : bucket;

                return Task.Run
                (
                    () => deployService.ExecutarDeployAsync
                    (
                        pasta,
                        ambiente,
                        bucketFinal,
                        mktUrl,
                        simulado: false,
                        forcar,
                        awsAccessKey: null,
                        awsSecretKey: null,
                        awsRegion
                    ),
                    cancellationToken
                );
            },
            _formato,
            cancellationToken
        );
}
