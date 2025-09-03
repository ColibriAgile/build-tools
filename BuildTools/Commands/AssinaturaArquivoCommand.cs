using System.CommandLine;
using System.Diagnostics;
using BuildTools.Models;
using BuildTools.Resumos;
using BuildTools.Services;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace BuildTools.Commands;

/// <summary>
/// Comando para assinar ou validar assinatura de arquivos .exe.
/// </summary>
public sealed class AssinaturaArquivoCommand : Command
{
    private readonly IAssinadorArquivo _assinadorArquivo;
    private readonly IAnsiConsole _console;

    private readonly Argument<string> _arquivoArgument = new("arquivo")
    {
        Description = "Caminho completo do arquivo .exe para assinar ou validar"
    };

    private readonly Option<bool> _validarOption = new("--validar", "-v")
    {
        Description = "Valida a assinatura do arquivo ao invés de assinar"
    };

    private readonly Option<bool> _forcarOption = new("--forcar", "-f")
    {
        Description = "Força a re-assinatura mesmo se o arquivo já estiver assinado"
    };

    /// <summary>
    /// Inicializa uma nova instância da classe <see cref="AssinaturaArquivoCommand"/>.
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
    /// <param name="assinadorArquivo">Serviço para assinatura de arquivos.</param>
    /// <param name="console">Console para saída de informações.</param>
    public AssinaturaArquivoCommand
    (
        [FromKeyedServices("silencioso")]
        Option<bool> silenciosoOption,
        [FromKeyedServices("semCor")]
        Option<bool> semCorOption,
        [FromKeyedServices("resumo")]
        Option<string> resumoOption,
        IAssinadorArquivo assinadorArquivo,
        IAnsiConsole console
    ) : base("assinar", "Assina ou valida assinatura de arquivos .exe")
    {
        _assinadorArquivo = assinadorArquivo;
        _console = console;

        Add(_arquivoArgument);
        Add(_validarOption);
        Add(_forcarOption);

        SetAction
        (
            parseResult =>
            {
                var arquivo = parseResult.GetValue(_arquivoArgument)!;
                var validar = parseResult.GetValue(_validarOption);
                var forcar = parseResult.GetValue(_forcarOption);
                var silencioso = parseResult.GetValue(silenciosoOption);
                var semCor = parseResult.GetValue(semCorOption);
                var resumo = parseResult.GetValue(resumoOption);

                return Handle(arquivo, validar, forcar, silencioso, semCor, resumo);
            }
        );
    }

    /// <summary>
    /// Manipula a execução do comando de assinatura.
    /// </summary>
    /// <param name="caminhoArquivo">Caminho completo do arquivo .exe.</param>
    /// <param name="validar">Indica se deve validar ao invés de assinar.</param>
    /// <param name="forcar">Força a re-assinatura mesmo se já estiver assinado.</param>
    /// <param name="silencioso">Indica se a saída deve ser silenciosa.</param>
    /// <param name="semCor">Indica se a saída deve ser sem cor.</param>
    /// <param name="resumo">Indica se deve exibir um resumo ao final.</param>
    /// <returns>Código de retorno da operação.</returns>
    public int Handle
    (
        string caminhoArquivo,
        bool validar,
        bool forcar,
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
            // Validações iniciais
            if (!File.Exists(caminhoArquivo))
            {
                if (!silencioso)
                    _console.MarkupLineInterpolated($"[red][[ERROR]] Arquivo não encontrado: {caminhoArquivo}[/]");

                return 1;
            }

            var extensao = Path.GetExtension(caminhoArquivo).ToLowerInvariant();

            if (extensao != ".exe")
            {
                if (!silencioso)
                    _console.MarkupLineInterpolated($"[red][[ERROR]] Arquivo deve ter extensão .exe. Arquivo: {caminhoArquivo}[/]");

                return 1;
            }

            var fileInfo = new FileInfo(caminhoArquivo);

            if (!silencioso)
            {
                var operacao = validar ? "validação" : "assinatura";
                _console.MarkupLineInterpolated($"[blue][[INFO]] Iniciando {operacao} do arquivo '{caminhoArquivo}'...[/]");
            }

            var resultado = new AssinaturaArquivoResultado
            {
                CaminhoArquivo = caminhoArquivo,
                OperacaoValidacao = validar,
                TamanhoArquivo = fileInfo.Length,
                ForcarReAssinatura = forcar
            };

            bool sucesso;
            string mensagem;

            if (validar)
            {
                sucesso = _assinadorArquivo.ValidarArquivo(caminhoArquivo);
                mensagem = sucesso
                    ? "Arquivo possui assinatura válida"
                    : "Arquivo não possui assinatura válida ou está corrompido";
            }
            else
            {
                sucesso = _assinadorArquivo.AssinarArquivo(caminhoArquivo, forcar);

                if (sucesso)
                {
                    mensagem = forcar
                        ? "Arquivo re-assinado com sucesso"
                        : "Arquivo assinado com sucesso";
                }
                else
                {
                    var jaAssinado = _assinadorArquivo.ValidarArquivo(caminhoArquivo);

                    if (jaAssinado && !forcar)
                    {
                        mensagem = "Arquivo já está assinado. Use --forcar para re-assinar";
                    }
                    else if (fileInfo.Length < 1024)
                    {
                        mensagem = "Arquivo muito pequeno para ser assinado (mínimo 1024 bytes)";
                    }
                    else
                    {
                        mensagem = "Falha ao assinar o arquivo";
                    }
                }
            }

            sw.Stop();

            resultado.Sucesso = sucesso;
            resultado.Mensagem = mensagem;
            resultado.TempoExecucao = sw.Elapsed;

            if (!silencioso)
            {
                var statusColor = sucesso ? "green" : "red";
                var statusText = sucesso ? "SUCCESS" : "ERROR";
                var operacao = validar ? "Validação" : "Assinatura";

                _console.MarkupLineInterpolated($"[{statusColor}][[{statusText}]] {operacao} concluída em {sw.Elapsed.TotalMilliseconds:F0}ms![/]");
                _console.MarkupLineInterpolated($"[{statusColor}] {mensagem}[/]");

                ExibirResumo(resultado, resumo);
            }

            return sucesso ? 0 : 1;
        }
        catch (Exception ex)
        {
            sw.Stop();

            if (!silencioso)
                _console.MarkupLineInterpolated($"[red][[ERROR]] {ex.Message}[/]");

            return 1;
        }
    }

    /// <summary>
    /// Exibe o resumo da assinatura de acordo com a opção especificada.
    /// Se a opção for "nenhum", não exibe nada.
    /// </summary>
    /// <param name="resultado">
    /// Resultado da assinatura, incluindo informações do arquivo e operação.
    /// </param>
    /// <param name="resumo">
    /// Tipo de resumo a ser exibido. Pode ser "nenhum", "console" ou "markdown".
    /// </param>
    private void ExibirResumo(AssinaturaArquivoResultado resultado, string? resumo)
    {
        switch (resumo?.ToLowerInvariant())
        {
            case "console":
                new ResumoAssinaturaArquivoConsole(_console, resultado).ExibirRelatorio();

                break;
            case "markdown":
                new ResumoAssinaturaArquivoMarkdown(_console, resultado).ExibirRelatorio();

                break;
        }
    }
}
