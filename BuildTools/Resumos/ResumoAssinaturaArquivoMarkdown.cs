using BuildTools.Models;
using Spectre.Console;
using System.Text;

namespace BuildTools.Resumos;

/// <summary>
/// Exibe relatório de assinatura de arquivo em formato Markdown.
/// </summary>
public sealed class ResumoAssinaturaArquivoMarkdown : IResumo
{
    private readonly IAnsiConsole _console;
    private readonly AssinaturaArquivoResultado _resultado;

    /// <summary>
    /// Inicializa uma nova instância da classe <see cref="ResumoAssinaturaArquivoMarkdown"/>.
    /// </summary>
    /// <param name="console">Console para saída de informações.</param>
    /// <param name="resultado">Resultado da assinatura de arquivo.</param>
    public ResumoAssinaturaArquivoMarkdown(IAnsiConsole console, AssinaturaArquivoResultado resultado)
    {
        _console = console;
        _resultado = resultado;
    }

    /// <inheritdoc />
    public void ExibirRelatorio()
    {
        var markdown = new StringBuilder();

        markdown.AppendLine("# Relatório de Assinatura de Arquivo");
        markdown.AppendLine();

        var statusIcon = _resultado.Sucesso ? "✅" : "❌";
        var operacao = _resultado.OperacaoValidacao ? "Validação" : "Assinatura";

        markdown.AppendLine($"## {statusIcon} {operacao} de Arquivo");
        markdown.AppendLine();

        markdown.AppendLine("| Propriedade | Valor |");
        markdown.AppendLine("|-------------|-------|");
        markdown.AppendLine($"| **Arquivo** | `{_resultado.CaminhoArquivo}` |");
        markdown.AppendLine($"| **Operação** | {operacao} |");
        markdown.AppendLine($"| **Status** | {(_resultado.Sucesso ? "✅ Sucesso" : "❌ Falha")} |");
        markdown.AppendLine($"| **Mensagem** | {_resultado.Mensagem} |");
        markdown.AppendLine($"| **Tempo de Execução** | {_resultado.TempoExecucao.TotalMilliseconds:F0}ms |");
        markdown.AppendLine($"| **Tamanho do Arquivo** | {FormatarTamanhoArquivo(_resultado.TamanhoArquivo)} |");

        if (!_resultado.OperacaoValidacao)
        {
            markdown.AppendLine($"| **Forçar Re-assinatura** | {(_resultado.ForcarReAssinatura ? "Sim" : "Não")} |");
        }

        _console.WriteLine(markdown.ToString());
    }

    private static string FormatarTamanhoArquivo(long bytes)
    {
        string[] sufixos = ["B", "KB", "MB", "GB"];
        int contador = 0;
        decimal tamanho = bytes;

        while (Math.Round(tamanho / 1024) >= 1)
        {
            tamanho /= 1024;
            contador++;
        }

        return $"{tamanho:N1} {sufixos[contador]}";
    }
}
