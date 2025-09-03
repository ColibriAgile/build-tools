using BuildTools.Models;
using Spectre.Console;

namespace BuildTools.Resumos;

/// <summary>
/// Exibe relatório de assinatura de arquivo no console.
/// </summary>
public sealed class ResumoAssinaturaArquivoConsole : IResumo
{
    private readonly IAnsiConsole _console;
    private readonly AssinaturaArquivoResultado _resultado;

    /// <summary>
    /// Inicializa uma nova instância da classe <see cref="ResumoAssinaturaArquivoConsole"/>.
    /// </summary>
    /// <param name="console">Console para saída de informações.</param>
    /// <param name="resultado">Resultado da assinatura de arquivo.</param>
    public ResumoAssinaturaArquivoConsole(IAnsiConsole console, AssinaturaArquivoResultado resultado)
    {
        _console = console;
        _resultado = resultado;
    }

    /// <inheritdoc />
    public void ExibirRelatorio()
    {
        var table = new Table();
        table.AddColumn("Propriedade");
        table.AddColumn("Valor");

        table.AddRow("Arquivo", _resultado.CaminhoArquivo);
        table.AddRow("Operação", _resultado.OperacaoValidacao ? "Validação" : "Assinatura");
        table.AddRow("Status", _resultado.Sucesso ? "[green]Sucesso[/]" : "[red]Falha[/]");
        table.AddRow("Mensagem", _resultado.Mensagem);
        table.AddRow("Tempo de Execução", $"{_resultado.TempoExecucao.TotalMilliseconds:F0}ms");
        table.AddRow("Tamanho do Arquivo", FormatarTamanhoArquivo(_resultado.TamanhoArquivo));

        if (!_resultado.OperacaoValidacao)
        {
            table.AddRow("Forçar Re-assinatura", _resultado.ForcarReAssinatura ? "Sim" : "Não");
        }

        _console.Write(table);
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
