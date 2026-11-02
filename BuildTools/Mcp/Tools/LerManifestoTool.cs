using System.ComponentModel;
using System.Text;
using BuildTools.Models;
using BuildTools.Services;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace BuildTools.Mcp.Tools;

/// <summary>
/// Tool <c>ler_manifesto</c>: lê o Manifesto de origem, o Manifesto expandido e as Dependências de uma pasta.
/// </summary>
/// <param name="executor">Executor das Tools.</param>
/// <param name="leitorManifestoService">Leitor de manifestos.</param>
[McpServerToolType]
public sealed class LerManifestoTool(ExecutorTool executor, ILeitorManifestoService leitorManifestoService)
{
    private static readonly FormatoResposta<LeituraManifesto, LeituraManifesto> _formato = new
    (
        McpJsonContext.Default.RespostaToolLeituraManifesto,
        static l => l,
        FormatarMarkdown
    );

    /// <summary>
    /// Lê os manifestos de uma pasta.
    /// </summary>
    /// <param name="pasta">Pasta de origem ou de saída.</param>
    /// <returns>Resultado da Tool.</returns>
    [McpServerTool
    (
        Name = "ler_manifesto",
        ReadOnly = true,
        Destructive = false,
        Idempotent = true,
        OpenWorld = false,
        UseStructuredContent = true,
        OutputSchemaType = typeof(RespostaTool<LeituraManifesto>)
    )]
    [Description("Lê os manifestos de uma pasta sem alterar nada: o Manifesto de origem (manifesto.server ou manifesto.local) com os arquivos que cada regra seleciona, o Manifesto expandido (manifesto.dat) e as Dependências (nome do Pacote → padrão de versão) de cada um. Uma regra sem arquivo aparece com a lista vazia.")]
    public Task<CallToolResult> LerManifestoAsync([Description("Caminho absoluto da pasta de origem ou de saída.")] string pasta)
        => executor.ExecutarLeituraAsync
        (
            () =>
            {
                ValidadorEntradaMcp.ExigirCaminhoAbsoluto(nameof(pasta), pasta);

                return Task.Run(() => leitorManifestoService.LerAsync(pasta));
            },
            _formato
        );

    private static string FormatarMarkdown(LeituraManifesto leitura)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Manifestos de {leitura.Pasta}");

        if (leitura.Origem is { } origem)
        {
            sb.AppendLine();
            sb.AppendLine($"## Manifesto de origem ({origem.Arquivo})");
            sb.AppendLine();
            sb.AppendLine($"- **Pacote**: {origem.Nome} v{origem.Versao}");

            foreach (var regra in origem.Regras)
                sb.AppendLine($"- Regra `{regra.Nome ?? regra.Padrao}` → {(regra.Arquivos.Count == 0 ? "**nenhum arquivo**" : string.Join(", ", regra.Arquivos))}");

            AnexarDependencias(sb, origem.Dependencias);
        }

        if (leitura.Expandido is { } expandido)
        {
            sb.AppendLine();
            sb.AppendLine($"## Manifesto expandido ({expandido.Arquivo})");
            sb.AppendLine();
            sb.AppendLine($"- **Pacote**: {expandido.Nome} v{expandido.Versao} (develop: {(expandido.Develop ? "sim" : "não")})");
            sb.AppendLine($"- **Arquivos**: {expandido.Arquivos.Count}");
            AnexarDependencias(sb, expandido.Dependencias);
        }

        return sb.ToString().TrimEnd();
    }

    private static void AnexarDependencias(StringBuilder sb, IReadOnlyDictionary<string, string> dependencias)
    {
        if (dependencias.Count == 0)
            return;

        sb.AppendLine($"- **Dependências**: {string.Join(", ", dependencias.Select(static d => $"{d.Key} {d.Value}"))}");
    }
}
