using System.ComponentModel;
using System.Text;
using System.Text.Json;
using BuildTools.Models;
using BuildTools.Services;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace BuildTools.Mcp.Tools;

/// <summary>
/// Tool <c>validar_scripts</c>: analisa uma pasta de scripts sem gerar arquivos.
/// </summary>
/// <param name="executor">Executor das Tools.</param>
/// <param name="analisadorScriptsService">Analisador de pastas de scripts.</param>
[McpServerToolType]
public sealed class ValidarScriptsTool(ExecutorTool executor, IAnalisadorScriptsService analisadorScriptsService)
{
    private static readonly FormatoResposta<AnaliseScripts, AnaliseScripts> _formato = new
    (
        McpJsonContext.Default.RespostaToolAnaliseScripts,
        static a => a,
        FormatarMarkdown
    );

    /// <summary>
    /// Analisa uma pasta de scripts.
    /// </summary>
    /// <param name="pasta">Pasta de scripts.</param>
    /// <returns>Resultado da Tool.</returns>
    [McpServerTool
    (
        Name = "validar_scripts",
        ReadOnly = true,
        Destructive = false,
        Idempotent = true,
        OpenWorld = false,
        UseStructuredContent = true,
        OutputSchemaType = typeof(RespostaTool<AnaliseScripts>)
    )]
    [Description("Analisa uma pasta de scripts antes de empacotar, sem gerar arquivos: modo (zip-pronto, bruto ou invalido), zips *scripts*.zip, config.json, subpastas numeradas com a contagem de .sql/.migration e os problemas encontrados.")]
    public Task<CallToolResult> ValidarScriptsAsync([Description("Caminho absoluto da pasta de scripts.")] string pasta)
        => executor.ExecutarLeituraAsync
        (
            () =>
            {
                ValidadorEntradaMcp.ExigirCaminhoAbsoluto(nameof(pasta), pasta);

                return Task.Run(() => analisadorScriptsService.Analisar(pasta));
            },
            _formato
        );

    private static string FormatarMarkdown(AnaliseScripts analise)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Scripts de {analise.Pasta}");
        sb.AppendLine();
        sb.AppendLine($"- **Modo**: {JsonSerializer.Serialize(analise.Modo, McpJsonContext.Default.ModoScripts).Trim('"')}");
        sb.AppendLine($"- **config.json na raiz**: {analise.ConfigJson}");

        if (analise.Zips.Count > 0)
            sb.AppendLine($"- **Zips**: {string.Join(", ", analise.Zips)}");

        foreach (var subpasta in analise.Subpastas)
            sb.AppendLine($"- Subpasta `{subpasta.Nome}`: {(subpasta.Valida ? "válida" : "ignorada")}, config.json {subpasta.ConfigJson}, {subpasta.Scripts} script(s)");

        if (analise.Problemas.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Problemas");
            sb.AppendLine();

            foreach (var problema in analise.Problemas)
                sb.AppendLine($"- {problema}");
        }

        return sb.ToString().TrimEnd();
    }
}
