using System.Text;
using BuildTools.Resumos;
using Spectre.Console;

namespace BuildTools.Mcp;

/// <summary>
/// Monta os textos markdown devolvidos pelas Tools MCP.
/// </summary>
public static class FormatadorMarkdownMcp
{
    /// <summary>
    /// Renderiza um resumo existente da CLI num texto, sem passar pelo console do processo.
    /// </summary>
    /// <param name="criarResumo">Função que cria o resumo sobre o console de captura.</param>
    /// <returns>Texto escrito pelo resumo.</returns>
    public static string RenderizarResumo(Func<IAnsiConsole, IResumo> criarResumo)
    {
        var captura = new CapturaConsole();
        criarResumo(captura.Console).ExibirRelatorio();

        return captura.Texto.Trim();
    }

    /// <summary>
    /// Acrescenta ao markdown as mensagens de aviso e de erro capturadas.
    /// </summary>
    /// <param name="markdown">Texto markdown principal.</param>
    /// <param name="mensagens">Mensagens capturadas na execução.</param>
    /// <returns>Texto com a seção de mensagens, quando houver aviso ou erro.</returns>
    public static string AnexarAvisos(string markdown, IReadOnlyList<MensagemTool> mensagens)
    {
        var avisos = mensagens
            .Where(static m => m.Nivel is "WARN" or "ERROR")
            .ToList();

        if (avisos.Count == 0)
            return markdown;

        var sb = new StringBuilder(markdown.TrimEnd());
        sb.AppendLine();
        sb.AppendLine();
        sb.AppendLine("## Avisos e erros");
        sb.AppendLine();

        foreach (var aviso in avisos)
            sb.AppendLine($"- **{aviso.Nivel}**: {aviso.Texto}");

        return sb.ToString().TrimEnd();
    }

    /// <summary>
    /// Monta o texto de uma falha de Tool com a causa e as mensagens capturadas.
    /// </summary>
    /// <param name="mensagemErro">Mensagem da falha.</param>
    /// <param name="mensagens">Mensagens capturadas até a falha.</param>
    /// <returns>Texto markdown da falha.</returns>
    public static string FormatarErro(string mensagemErro, IReadOnlyList<MensagemTool> mensagens)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Falha");
        sb.AppendLine();
        sb.AppendLine(mensagemErro);

        if (mensagens.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Mensagens");
            sb.AppendLine();

            foreach (var mensagem in mensagens)
                sb.AppendLine($"- **{mensagem.Nivel}**: {mensagem.Texto}");
        }

        return sb.ToString().TrimEnd();
    }
}
