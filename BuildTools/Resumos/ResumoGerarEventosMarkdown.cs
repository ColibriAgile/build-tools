using BuildTools.Models;
using Spectre.Console;

namespace BuildTools.Resumos;

/// <summary>
/// Classe responsável por exibir o resumo da geração do arquivo eventos.json em formato Markdown.
/// </summary>
/// <param name="console">
/// A instância do console utilizada para exibir o resumo.
/// </param>
/// <param name="resultado">
/// Resultado da geração do arquivo eventos.json, incluindo eventos encontrados.
/// </param>
public sealed class ResumoGerarEventosMarkdown(IAnsiConsole console, GerarEventosResultado resultado) : IResumo
{
    /// <inheritdoc/>
    public void ExibirRelatorio()
    {
        console.WriteLine("# Resumo da Geração do Arquivo eventos.json");
        console.WriteLine();
        
        console.WriteLine($"- **Arquivo gerado:** `{resultado.ArquivoGerado}`");
        console.WriteLine($"- **Total de tipos de eventos:** {resultado.EventosEncontrados.Count}");
        console.WriteLine($"- **Total de arquivos processados:** {resultado.ArquivosProcessados.Count}");
        console.WriteLine($"- **Total de pastas verificadas:** {resultado.PastasVerificadas.Count}");
        console.WriteLine();

        if (resultado.EventosEncontrados.Count > 0)
        {
            console.WriteLine("## Eventos Encontrados");
            console.WriteLine();
            console.WriteLine("| Tipo de Evento | Quantidade | Eventos |");
            console.WriteLine("|----------------|------------|---------|");

            foreach (var evento in resultado.EventosEncontrados.OrderBy(e => e.Key))
            {
                var eventosTexto = string.Join(", ", evento.Value);
                if (eventosTexto.Length > 100)
                {
                    eventosTexto = eventosTexto[..97] + "...";
                }

                console.WriteLine($"| {evento.Key} | {evento.Value.Count} | {eventosTexto} |");
            }
            console.WriteLine();
        }

        console.WriteLine("## Pastas Verificadas");
        console.WriteLine();
        foreach (var pasta in resultado.PastasVerificadas)
        {
            console.WriteLine($"- `{pasta}`");
        }

        if (resultado.ArquivosProcessados.Count > 0)
        {
            console.WriteLine();
            console.WriteLine("## Arquivos Processados");
            console.WriteLine();
            foreach (var arquivo in resultado.ArquivosProcessados)
            {
                console.WriteLine($"- `{Path.GetFileName(arquivo)}`");
            }
        }
    }
}
