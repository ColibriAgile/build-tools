using System.CommandLine;
using System.Diagnostics;
using BuildTools.Models;
using BuildTools.Resumos;
using BuildTools.Services;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace BuildTools.Commands;

/// <summary>
/// Comando para gerar arquivos .perm criptografados a partir de arquivos .yml.
/// </summary>
public sealed class GerarPermCommand : Command
{
    private readonly IGerarPermService _gerarPermService;
    private readonly IAnsiConsole _console;

    private readonly Option<string> _origemOption = new("--origem", "-o")
    {
        Description = "Caminho para um arquivo .yml ou máscara tipo 'pasta/*.yml'",
        Required = true
    };

    private readonly Option<string> _chaveOption = new("--chave", "-c")
    {
        Description = "Chave string para criptografia dos arquivos",
        Required = true
    };

    private readonly Option<string> _destinoOption = new("--destino", "-d")
    {
        Description = "Pasta de destino para os arquivos .perm (opcional, padrão: diretório atual)"
    };

    /// <summary>
    /// Inicializa uma nova instância da classe <see cref="GerarPermCommand"/>.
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
    /// <param name="gerarPermService">Serviço para geração de arquivos .perm.</param>
    /// <param name="console">Console para saída de informações.</param>
    public GerarPermCommand
    (
        [FromKeyedServices("silencioso")]
        Option<bool> silenciosoOption,
        [FromKeyedServices("semCor")]
        Option<bool> semCorOption,
        [FromKeyedServices("resumo")]
        Option<string> resumoOption,
        IGerarPermService gerarPermService,
        IAnsiConsole console
    ) : base("gerar-perm", "Gera arquivos .perm para o pacote do Colibri")
    {
        Add(_origemOption);
        Add(_chaveOption);
        Add(_destinoOption);

        _gerarPermService = gerarPermService;
        _console = console;

        SetAction
        (
            parseResult =>
            {
                var origem = parseResult.GetValue(_origemOption)!;
                var chave = parseResult.GetValue(_chaveOption)!;
                var destino = parseResult.GetValue(_destinoOption);
                var silencioso = parseResult.GetValue(silenciosoOption);
                var semCor = parseResult.GetValue(semCorOption);
                var resumo = parseResult.GetValue(resumoOption);
                Handle(origem, chave, destino, silencioso, semCor, resumo);
            }
        );
    }

    /// <summary>
    /// Manipula a execução do comando de geração de arquivos .perm.
    /// </summary>
    /// <param name="origem">Caminho para arquivo ou máscara de arquivos .yml.</param>
    /// <param name="chave">Chave para criptografia.</param>
    /// <param name="destino">Pasta de destino opcional.</param>
    /// <param name="silencioso">Indica se a saída deve ser silenciosa.</param>
    /// <param name="semCor">Indica se a saída deve ser sem cor.</param>
    /// <param name="resumo">Indica se deve exibir um resumo ao final.</param>
    private void Handle
    (
        string origem,
        string chave,
        string? destino,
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
                _console.MarkupLine("[blue][[INFO]] Iniciando geração de arquivos .perm...[/]");

            var resultado = _gerarPermService.GerarArquivosPerm(origem, chave, destino);
            sw.Stop();

            if (!silencioso)
            {
                _console.MarkupLineInterpolated($"[green][[SUCCESS]] Geração concluída em {sw.Elapsed.TotalSeconds:N1}s![/]");
                _console.MarkupLineInterpolated($"[blue]Arquivos .perm gerados em: {resultado.pastaDestino}[/]");
                _console.MarkupLineInterpolated($"[blue]Total de arquivos processados: {resultado.arquivosProcessados.Count}[/]");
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
    /// Exibe o resumo da geração de arquivos .perm de acordo com a opção especificada.
    /// Se a opção for "nenhum", não exibe nada.
    /// </summary>
    /// <param name="resultado">
    /// Resultado da geração, incluindo arquivos processados.
    /// </param>
    /// <param name="resumo">
    /// Tipo de resumo a ser exibido. Pode ser "nenhum", "console" ou "markdown".
    /// </param>
    private void ExibirResumo(GerarPermResultado resultado, string? resumo)
    {
        switch (resumo?.ToLowerInvariant())
        {
            case "console":
                new ResumoGerarPermConsole(_console, resultado).ExibirRelatorio();
                break;
            case "markdown":
                new ResumoGerarPermMarkdown(_console, resultado).ExibirRelatorio();
                break;
        }
    }
}
