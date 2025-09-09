using BuildTools.Extensions;
using BuildTools.Models;
using Spectre.Console;

namespace BuildTools.Resumos;

/// <summary>
/// Classe responsável por exibir o resumo da geração de arquivos .perm em formato Markdown.
/// </summary>
/// <param name="console">
/// A instância do console ANSI utilizada para exibir o resumo.
/// </param>
/// <param name="resultado">
/// Resultado da geração de arquivos .perm, incluindo arquivos processados.
/// </param>
public sealed class ResumoGerarPermMarkdown(IAnsiConsole console, GerarPermResultado resultado) : IResumo
{
    /// <inheritdoc/>
    public void ExibirRelatorio()
    {
        console.WriteLine("## Resumo da Geração de Arquivos .perm");
        console.WriteLine();
        console.WriteLine($"**Pasta de destino:** `{resultado.pastaDestino}`");
        console.WriteLine($"**Total de arquivos processados:** {resultado.arquivosProcessados.Count}");
        console.WriteLine();
        console.WriteLine("### Arquivos Processados");
        console.WriteLine();
        console.WriteLine("| Arquivo Original (.yml) | Arquivo Gerado (.perm) | Tamanho |");
        console.WriteLine("|---------------------------|-------------------------|---------|");

        foreach (var arquivo in resultado.arquivosProcessados)
        {
            var nomeOriginal = Path.GetFileName(arquivo.ArquivoOriginal);
            var nomePerm = Path.GetFileName(arquivo.ArquivoPerm);
            var tamanho = arquivo.TamanhoBytes.ParaTamanhoLegivel();

            console.WriteLine($"| `{nomeOriginal}` | `{nomePerm}` | {tamanho} |");
        }

        console.WriteLine();
    }
}
