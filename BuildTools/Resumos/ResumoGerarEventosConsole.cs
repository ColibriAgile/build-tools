using BuildTools.Extensions;
using BuildTools.Models;
using Spectre.Console;

namespace BuildTools.Resumos;

/// <summary>
/// Classe responsável por exibir o resumo da geração do arquivo eventos.json no console.
/// </summary>
/// <param name="console">
/// A instância do console ANSI utilizada para exibir o resumo.
/// </param>
/// <param name="resultado">
/// Resultado da geração do arquivo eventos.json, incluindo eventos encontrados.
/// </param>
public sealed class ResumoGerarEventosConsole(IAnsiConsole console, GerarEventosResultado resultado) : IResumo
{
    /// <inheritdoc/>
    public void ExibirRelatorio()
    {
        console.MarkupLine("[blue]Resumo da Geração do Arquivo eventos.json[/]");
        console.MarkupLineInterpolated($"[grey]Arquivo gerado:[/] [blue]{resultado.ArquivoGerado.EscapeMarkup()}[/]");
        console.MarkupLineInterpolated($"[grey]Total de tipos de eventos:[/] [green]{resultado.EventosEncontrados.Count}[/]");
        console.MarkupLineInterpolated($"[grey]Total de arquivos processados:[/] [green]{resultado.ArquivosProcessados.Count}[/]");
        console.MarkupLineInterpolated($"[grey]Total de pastas verificadas:[/] [green]{resultado.PastasVerificadas.Count}[/]");
        console.WriteLine();

        if (resultado.EventosEncontrados.Count > 0)
        {
            var table = new Table()
                .Border(TableBorder.Rounded)
                .AddColumn("Tipo de Evento")
                .AddColumn("Quantidade")
                .AddColumn("Eventos");

            foreach (var evento in resultado.EventosEncontrados.OrderBy(e => e.Key))
            {
                var eventosTexto = string.Join(", ", evento.Value);

                if (eventosTexto.Length > 80)
                {
                    eventosTexto = eventosTexto[..77] + "...";
                }

                table.AddRow
                (
                    evento.Key.EscapeMarkup(),
                    evento.Value.Count.ToString(),
                    eventosTexto.EscapeMarkup()
                );
            }

            console.Write(table);
        }

        console.WriteLine();
        console.MarkupLine("[grey]Pastas verificadas:[/]");
        foreach (var pasta in resultado.PastasVerificadas)
        {
            console.MarkupLineInterpolated($"  [dim]• {pasta.EscapeMarkup()}[/]");
        }

        if (resultado.ArquivosProcessados.Count > 0)
        {
            console.WriteLine();
            console.MarkupLine("[grey]Arquivos processados:[/]");

            foreach (var arquivo in resultado.ArquivosProcessados)
            {
                console.MarkupLineInterpolated($"  [dim]• {Path.GetFileName(arquivo).EscapeMarkup()}[/]");
            }
        }
    }
}
