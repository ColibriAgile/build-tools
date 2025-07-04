using System.CommandLine;
using System.Diagnostics;
using BuildTools.Models;
using BuildTools.Resumos;
using BuildTools.Services;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace BuildTools.Commands;

/// <summary>
/// Comando para empacotar arquivos de uma pasta conforme manifesto.
/// </summary>
public sealed class EmpacotarCommand : Command
{
    private readonly IEmpacotadorService _empacotadorService;
    private readonly IAnsiConsole _console;

    private readonly Option<string> _pastaOption = new("--pasta", "-p")
    {
        Description = "Pasta de origem dos arquivos",
        Required = true
    };

    private readonly Option<string> _saidaOption = new("--saida", "-sa")
    {
        Description = "Pasta de saída",
        Required = true
    };

    private readonly Option<string> _senhaOption = new("--senha", "-se")
    {
        Description = "Senha do pacote zip (opcional)"
    };

    private readonly Option<string> _versaoOption = new("--versao", "-v")
    {
        Description = "Versão do pacote (opcional, sobrescreve a do manifesto)"
    };

    private readonly Option<bool> _developOption = new("--develop", "-d")
    {
        Description = "Marca o pacote como versão de desenvolvimento (opcional)"
    };

    private readonly Option<string> _scriptsOption = new("--scripts", "-sc")
    {
        Description = "Pasta contendo arquivos de scripts (opcional)"
    };

    /// <summary>
    /// Inicializa uma nova instância da classe <see cref="EmpacotarCommand"/>.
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
    /// <param name="empacotadorService">Serviço para empacotamento de arquivos.</param>
    /// <param name="console">Console para saída de informações.</param>
    public EmpacotarCommand
    (
        [FromKeyedServices("silencioso")]
        Option<bool> silenciosoOption,
        [FromKeyedServices("semCor")]
        Option<bool> semCorOption,
        [FromKeyedServices("resumo")]
        Option<string> resumoOption,
        IEmpacotadorService empacotadorService,
        IAnsiConsole console
    ) : base("empacotar", "Empacota arquivos de uma pasta para um pacote .cmpkg conforme regras do arquivo manifesto.server.")
    {
        Add(_pastaOption);
        Add(_saidaOption);
        Add(_senhaOption);
        Add(_versaoOption);
        Add(_developOption);
        Add(_scriptsOption);

        _empacotadorService = empacotadorService;
        _console = console;

        SetAction
        (
            parseResult =>
            {
                var pasta = parseResult.GetValue(_pastaOption)!;
                var saida = parseResult.GetValue(_saidaOption)!;
                var senha = parseResult.GetValue(_senhaOption) ?? string.Empty;
                var versao = parseResult.GetValue(_versaoOption);
                var develop = parseResult.GetValue(_developOption);
                var scripts = parseResult.GetValue(_scriptsOption);
                var silencioso = parseResult.GetValue(silenciosoOption);
                var semCor = parseResult.GetValue(semCorOption);
                var resumo = parseResult.GetValue(resumoOption);
                Handle(pasta, saida, senha, versao, develop, scripts, silencioso, semCor, resumo);
            }
        );
    }

    /// <summary>
    /// Manipula a execução do comando de empacotamento.
    /// </summary>
    /// <param name="pasta">Pasta de origem dos arquivos.</param>
    /// <param name="saida">Pasta de saída do pacote.</param>
    /// <param name="senha">Senha do pacote zip (opcional).</param>
    /// <param name="versao">Versão do pacote (opcional).</param>
    /// <param name="develop">Indica se o pacote é de desenvolvimento.</param>
    /// <param name="scripts">Pasta contendo arquivos de scripts (opcional).</param>
    /// <param name="silencioso">Indica se a saída deve ser silenciosa.</param>
    /// <param name="semCor">Indica se a saída deve ser sem cor.</param>
    /// <param name="resumo">Indica se deve exibir um resumo ao final.</param>
    private void Handle
    (
        string pasta,
        string saida,
        string senha,
        string? versao,
        bool develop,
        string? scripts,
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
                _console.MarkupLine("[blue][[INFO]] Iniciando empacotamento...[/]");

            var resultado = _empacotadorService.Empacotar(pasta, saida, senha, versao, develop, scripts);
            sw.Stop();

            if (!silencioso)
                _console.MarkupLineInterpolated($"[green][[SUCCESS]] Empacotamento concluído em {sw.Elapsed.TotalSeconds:N1}s! Pacote gerado em: [/] [blue]{resultado.CaminhoPacote}[/]");

            ExibirResumo(resultado, resumo);
        }
        catch (Exception ex)
        {
            _console.MarkupLineInterpolated($"[red][[ERROR]] {ex.Message}[/]");

            throw;
        }
    }

    /// <summary>
    /// Exibe o resumo do empacotamento de acordo com a opção especificada.
    /// Se a opção for "nenhum", não exibe nada.
    /// </summary>
    /// <param name="resultado">
    /// Resultado do empacotamento, incluindo caminho do pacote e arquivos incluídos.
    /// </param>
    /// <param name="resumo">
    /// Tipo de resumo a ser exibido. Pode ser "nenhum", "console" ou "markdown".
    /// </param>
    private void ExibirResumo(EmpacotamentoResultado resultado, string? resumo)
    {
        switch (resumo?.ToLowerInvariant())
        {
            case "console":
                new ResumoCmpkgConsole(_console, resultado).ExibirRelatorio();

                break;
            case "markdown":
                new ResumoCmpkgMarkdown(_console, resultado).ExibirRelatorio();

                break;
        }
    }
}
