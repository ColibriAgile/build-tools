using BuildTools.Extensions;
using BuildTools.Models;
using Spectre.Console;

namespace BuildTools.Resumos;

/// <summary>
/// Classe responsável por exibir o resumo da geração de arquivos .perm no console.
/// </summary>
/// <param name="console">
/// A instância do console ANSI utilizada para exibir o resumo.
/// </param>
/// <param name="resultado">
/// Resultado da geração de arquivos .perm, incluindo arquivos processados.
/// </param>
public sealed class ResumoGerarPermConsole(IAnsiConsole console, GerarPermResultado resultado) : IResumo
{
    /// <inheritdoc/>
    public void ExibirRelatorio()
    {
        console.MarkupLine("[blue]Resumo da Geração de Arquivos .perm[/]");
        console.MarkupLineInterpolated($"[grey]Pasta de destino:[/] [blue]{resultado.pastaDestino.EscapeMarkup()}[/]");
        console.MarkupLineInterpolated($"[grey]Total de arquivos processados:[/] [green]{resultado.arquivosProcessados.Count}[/]");
        console.WriteLine();

        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Arquivo Original (.yml)")
            .AddColumn("Arquivo Gerado (.perm)")
            .AddColumn("Tamanho");

        foreach (var arquivo in resultado.arquivosProcessados)
        {
            var nomeOriginal = Path.GetFileName(arquivo.ArquivoOriginal);
            var nomePerm = Path.GetFileName(arquivo.ArquivoPerm);
            var tamanho = arquivo.TamanhoBytes.ParaTamanhoLegivel();

            table.AddRow(
                $"[grey]{nomeOriginal.EscapeMarkup()}[/]",
                $"[green]{nomePerm.EscapeMarkup()}[/]",
                $"[cyan]{tamanho}[/]"
            );
        }

        console.Write(table);
        console.WriteLine();
    }
}
