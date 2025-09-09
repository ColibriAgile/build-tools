using System.CommandLine;
using System.Diagnostics;
using BuildTools.Models;
using BuildTools.Resumos;
using BuildTools.Services;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace BuildTools.Commands;

/// <summary>
/// Comando para gerar o arquivo eventos.json dinamicamente a partir do source do Colibri.
/// </summary>
public sealed class GerarEventosCommand : Command
{
    private readonly IGerarEventosService _gerarEventosService;
    private readonly IAnsiConsole _console;

    private readonly Option<string[]> _sourceFoldersOption = new("--source-folders", "-sf")
    {
        Description = "Lista de pastas onde buscar arquivos *.eventos.pas (uma por linha ou separadas por vírgula)",
        Required = true,
        AllowMultipleArgumentsPerToken = true
    };

    private readonly Option<string> _targetFileOption = new("--target-file", "-tf")
    {
        Description = "Caminho completo ou nome da pasta para gravar o arquivo eventos.json",
        Required = true
    };

    /// <summary>
    /// Inicializa uma nova instância da classe <see cref="GerarEventosCommand"/>.
    /// </summary>
    /// <param name="silenciosoOption">
    /// Se deve executar o comando em modo silencioso, sem mensagens de log.
    /// </param>
    /// <param name="semCorOption">
    /// Se deve executar o comando sem cores.
    /// </param>
    /// <param name="resumoOption">
    /// Se deve imprimir o resumo em markdown ou console ao final do processo.
    /// </param>
    /// <param name="gerarEventosService">Serviço para geração do arquivo eventos.json.</param>
    /// <param name="console">Console para saída de informações.</param>
    public GerarEventosCommand
    (
        [FromKeyedServices("silencioso")]
        Option<bool> silenciosoOption,
        [FromKeyedServices("semCor")]
        Option<bool> semCorOption,
        [FromKeyedServices("resumo")]
        Option<string> resumoOption,
        IGerarEventosService gerarEventosService,
        IAnsiConsole console
    ) : base("gerar-eventos", "Gera o arquivo eventos.json dinamicamente a partir do source do Colibri")
    {
        Add(_sourceFoldersOption);
        Add(_targetFileOption);

        _gerarEventosService = gerarEventosService;
        _console = console;

        SetAction
        (
            parseResult =>
            {
                var sourceFolders = parseResult.GetValue(_sourceFoldersOption)!;
                var targetFile = parseResult.GetValue(_targetFileOption)!;
                var silencioso = parseResult.GetValue(silenciosoOption);
                var semCor = parseResult.GetValue(semCorOption);
                var resumo = parseResult.GetValue(resumoOption);
                Handle(sourceFolders, targetFile, silencioso, semCor, resumo);
            }
        );
    }

    /// <summary>
    /// Manipula a execução do comando de geração do arquivo eventos.json.
    /// </summary>
    /// <param name="sourceFolders">Lista de pastas onde buscar arquivos *.eventos.pas.</param>
    /// <param name="targetFile">Caminho para gravar o arquivo eventos.json.</param>
    /// <param name="silencioso">Indica se a saída deve ser silenciosa.</param>
    /// <param name="semCor">Indica se a saída deve ser sem cor.</param>
    /// <param name="resumo">Indica se deve exibir um resumo ao final.</param>
    private void Handle
    (
        string[] sourceFolders,
        string targetFile,
        bool silencioso,
        bool semCor,
        string? resumo
    )
    {
        if (semCor)
            _console.Profile.Capabilities.Ansi = false;

        var sw = Stopwatch.StartNew();

        try
        {
            if (!silencioso)
                _console.MarkupLine("[blue][[INFO]] Iniciando geração do arquivo eventos.json...[/]");

            // Processa as pastas de origem (pode vir separadas por vírgula ou quebra de linha)
            var pastasProcessadas = ProcessarPastasOrigem(sourceFolders);

            var resultado = _gerarEventosService.GerarEventosJson(pastasProcessadas, targetFile);
            sw.Stop();

            if (!silencioso)
            {
                _console.MarkupLineInterpolated($"[green][[SUCCESS]] Geração concluída em {sw.Elapsed.TotalSeconds:N1}s![/]");
                _console.MarkupLineInterpolated($"[blue]Arquivo eventos.json gerado em: {resultado.ArquivoGerado}[/]");
                _console.MarkupLineInterpolated($"[blue]Total de tipos de eventos encontrados: {resultado.EventosEncontrados.Count}[/]");
                _console.MarkupLineInterpolated($"[blue]Total de arquivos processados: {resultado.ArquivosProcessados.Count}[/]");
            }

            ExibirResumo(resultado, resumo);
        }
        catch (Exception ex)
        {
            _console.MarkupLineInterpolated($"[red][[ERROR]] {ex.Message}[/]");
            throw;
        }
    }

    /// <summary>
    /// Processa a lista de pastas de origem, separando por vírgula ou quebra de linha.
    /// </summary>
    /// <param name="sourceFolders">Array de pastas fornecidas pelo usuário.</param>
    /// <returns>Lista processada de pastas.</returns>
    private static List<string> ProcessarPastasOrigem(string[] sourceFolders)
    {
        var pastasProcessadas = new List<string>();

        foreach (var folder in sourceFolders)
        {
            // Divide por vírgula ou quebra de linha e remove espaços
            var pastas = folder.Split([',', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries)
                              .Select(p => p.Trim())
                              .Where(p => !string.IsNullOrWhiteSpace(p));
            
            pastasProcessadas.AddRange(pastas);
        }

        return pastasProcessadas;
    }

    /// <summary>
    /// Exibe o resumo da geração do arquivo eventos.json de acordo com a opção especificada.
    /// Se a opção for "nenhum", não exibe nada.
    /// </summary>
    /// <param name="resultado">
    /// Resultado da geração, incluindo eventos encontrados e arquivos processados.
    /// </param>
    /// <param name="resumo">
    /// Tipo de resumo a ser exibido. Pode ser "nenhum", "console" ou "markdown".
    /// </param>
    private void ExibirResumo(GerarEventosResultado resultado, string? resumo)
    {
        switch (resumo?.ToLowerInvariant())
        {
            case "console":
                new ResumoGerarEventosConsole(_console, resultado).ExibirRelatorio();
                break;
            case "markdown":
                new ResumoGerarEventosMarkdown(_console, resultado).ExibirRelatorio();
                break;
        }
    }
}
