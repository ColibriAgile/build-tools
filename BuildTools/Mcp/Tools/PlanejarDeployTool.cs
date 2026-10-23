using System.ComponentModel;
using System.Text;
using BuildTools.Commands;
using BuildTools.Models;
using BuildTools.Services;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace BuildTools.Mcp.Tools;

/// <summary>
/// Tool <c>planejar_deploy</c>: mostra o que o deploy faria, sem alterar nada.
/// </summary>
/// <param name="executor">Executor das Tools.</param>
/// <param name="planejadorDeployService">Serviço de Planejamento de deploy.</param>
[McpServerToolType]
public sealed class PlanejarDeployTool(ExecutorTool executor, IPlanejadorDeployService planejadorDeployService)
{
    private static readonly FormatoResposta<PlanoDeploy, PlanoDeploy> _formato = new
    (
        McpJsonContext.Default.RespostaToolPlanoDeploy,
        static p => p,
        FormatarMarkdown
    );

    /// <summary>
    /// Monta o Planejamento de deploy de uma pasta.
    /// </summary>
    /// <param name="pasta">Pasta com os Manifestos expandidos e os Pacotes.</param>
    /// <param name="ambiente">Ambiente do deploy.</param>
    /// <param name="mktUrl">URL do marketplace.</param>
    /// <param name="bucket">Bucket S3 de destino.</param>
    /// <param name="awsRegion">Região AWS.</param>
    /// <returns>Resultado da Tool.</returns>
    [McpServerTool
    (
        Name = "planejar_deploy",
        ReadOnly = true,
        Destructive = false,
        Idempotent = true,
        OpenWorld = true,
        UseStructuredContent = true,
        OutputSchemaType = typeof(RespostaTool<PlanoDeploy>)
    )]
    [Description("Mostra o que o deploy faria numa pasta: Pacotes, renomeações, chaves e URLs no S3, URL do marketplace e se o Pacote já existe no S3. Não altera arquivos nem serviços. Sem credenciais AWS no servidor, a existência no S3 fica 'NaoVerificado'.")]
    public Task<CallToolResult> PlanejarDeployAsync
    (
        [Description("Caminho absoluto da pasta com os Manifestos expandidos (*.dat) e os Pacotes .cmpkg.")] string pasta,
        [Description("Ambiente: desenvolvimento, stage ou producao.")] string ambiente = "desenvolvimento",
        [Description("URL do marketplace. Sem valor, usa a URL padrão do ambiente (opcional).")] string? mktUrl = null,
        [Description("Bucket S3 de destino. Sem valor, usa ncr-colibri-prod (opcional).")] string? bucket = null,
        [Description("Região AWS. Sem valor, usa AWS_REGION ou us-east-2 (opcional).")] string? awsRegion = null
    )
        => executor.ExecutarLeituraAsync
        (
            () =>
            {
                ValidadorEntradaMcp.ExigirCaminhoAbsoluto(nameof(pasta), pasta);
                var bucketFinal = string.IsNullOrWhiteSpace(bucket) ? DeployCommand.BUCKET_PADRAO : bucket;

                return Task.Run(() => planejadorDeployService.PlanejarAsync(pasta, ambiente, bucketFinal, mktUrl, awsRegion));
            },
            _formato
        );

    private static string FormatarMarkdown(PlanoDeploy plano)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Planejamento de deploy");
        sb.AppendLine();
        sb.AppendLine($"- **Ambiente**: {plano.Ambiente}");
        sb.AppendLine($"- **Bucket S3**: {plano.Bucket} ({plano.Regiao})");
        sb.AppendLine($"- **URL Marketplace**: {plano.UrlMarketplace}");
        sb.AppendLine($"- **Credenciais AWS**: {(plano.CredenciaisAws ? "disponíveis" : "ausentes (existência no S3 não verificada)")}");
        sb.AppendLine($"- **Pacotes**: {plano.Pacotes.Count}");

        foreach (var pacote in plano.Pacotes)
        {
            sb.AppendLine();
            sb.AppendLine($"## {pacote.Manifesto}");
            sb.AppendLine();

            if (pacote.Nome is null)
            {
                sb.AppendLine($"- **Erro**: {pacote.Detalhe}");

                continue;
            }

            sb.AppendLine($"- **Pacote**: {pacote.Nome} v{pacote.Versao} (develop: {(pacote.Develop ? "sim" : "não")})");
            sb.AppendLine($"- **Arquivo**: {pacote.NomeArquivoCmpkg} ({(pacote.CmpkgEncontrado ? "encontrado" : pacote.RenomearDe is null ? "ausente; o deploy ignoraria este manifesto" : $"ausente; o deploy renomearia {Path.GetFileName(pacote.RenomearDe)}")})");
            sb.AppendLine($"- **Destino**: {pacote.UrlS3}");
            sb.AppendLine($"- **No S3**: {pacote.ExistenciaS3}{(pacote.Detalhe is null ? string.Empty : $" — {pacote.Detalhe}")}");
        }

        return sb.ToString().TrimEnd();
    }
}
