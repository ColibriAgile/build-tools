using System.CommandLine;
using System.Diagnostics;
using BuildTools.Models;
using BuildTools.Resumos;
using BuildTools.Services;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace BuildTools.Commands;

/// <summary>
/// Comando para fazer deploy de pacotes para AWS S3 e notificar o marketplace.
/// </summary>
public sealed class DeployCommand : Command
{
    internal const string BUCKET_PADRAO = "ncr-colibri-prod";

    private readonly IDeployService _deployService;

    private readonly IAnsiConsole _console;

    private readonly Option<string> _bucketNameArgument = new("--bucket", "-bk")
    {
        Description = "Nome do bucket S3 para upload (opcional, usa padrão do ambiente)"
    };

    private readonly Argument<string> _pastaArgument = new("pasta")
    {
        Description = "Pasta contendo os arquivos manifesto.dat e .cmpkg"
    };

    private readonly Option<string> _marketplaceUrlOption = new("--mkt-url", "-m")
    {
        Description = "URL do marketplace (opcional, usa padrão do ambiente)"
    };

    private readonly Option<bool> _simuladoOption = new("--simulado", "-si")
    {
        Description = "Executa em modo simulado sem fazer upload real"
    };

    private readonly Option<bool> _forcarOption = new("--forcar", "-f")
    {
        Description = "Força o upload mesmo se o arquivo já existir no S3"
    };

    private readonly Option<string> _awsAccessKeyOption = new("--aws-access-key")
    {
        Description = "AWS Access Key (opcional, usa variável AWS_ACCESS_KEY_ID se não informado)",
    };

    private readonly Option<string> _awsSecretKeyOption = new("--aws-secret-key")
    {
        Description = "AWS Secret Key (opcional, usa variável AWS_SECRET_ACCESS_KEY se não informado)"
    };

    private readonly Option<string> _awsRegionOption = new("--aws-region")
    {
        Description = "AWS Region (opcional, usa variável AWS_REGION ou 'us-east-2' se não informado)"
    };

    /// <summary>
    /// Inicializa uma nova instância da classe <see cref="DeployCommand"/>.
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
    /// <param name="ambienteOption">
    /// Opção para seleção de ambiente de deploy.
    /// </param>
    /// <param name="deployService">Serviço para deploy de pacotes.</param>
    /// <param name="console">Console para saída de informações.</param>
    public DeployCommand
    (
        [FromKeyedServices("silencioso")]
        Option<bool> silenciosoOption,
        [FromKeyedServices("semCor")]
        Option<bool> semCorOption,
        [FromKeyedServices("resumo")]
        Option<string> resumoOption,
        [FromKeyedServices("ambiente")]
        Option<string> ambienteOption,
        IDeployService deployService,
        IAnsiConsole console)
        : base("deploy", "Faz deploy de pacotes .cmpkg para AWS S3 e notifica o marketplace")
    {
        _deployService = deployService;
        _console = console;

        Add(_pastaArgument);
        Add(ambienteOption);
        Add(_marketplaceUrlOption);
        Add(_simuladoOption);
        Add(_forcarOption);
        Add(_awsAccessKeyOption);
        Add(_awsSecretKeyOption);
        Add(_awsRegionOption);
        Add(_bucketNameArgument);

        SetAction
        (
            async (parseResult, _) =>
            {
                var pasta = parseResult.GetValue(_pastaArgument)!;
                var ambiente = parseResult.GetValue(ambienteOption) ?? "desenvolvimento";
                var marketplaceUrl = parseResult.GetValue(_marketplaceUrlOption);
                var simulado = parseResult.GetValue(_simuladoOption);
                var forcar = parseResult.GetValue(_forcarOption);
                var awsAccessKey = parseResult.GetValue(_awsAccessKeyOption);
                var awsSecretKey = parseResult.GetValue(_awsSecretKeyOption);
                var awsRegion = parseResult.GetValue(_awsRegionOption);
                var silencioso = parseResult.GetValue(silenciosoOption);
                var semCor = parseResult.GetValue(semCorOption);
                var resumo = parseResult.GetValue(resumoOption);
                var bucketName = parseResult.GetValue(_bucketNameArgument);

                if (bucketName is null)
                {
                    bucketName = BUCKET_PADRAO;

                    if (!silencioso)
                        _console.MarkupLineInterpolated($"[blue][[INFO]] Opção --bucket não informada; usando bucket padrão '{BUCKET_PADRAO}'.[/]");
                }

                var retorno = await HandleAsync(pasta, bucketName, ambiente, marketplaceUrl, simulado, forcar, awsAccessKey, awsSecretKey, awsRegion, silencioso, semCor, resumo).ConfigureAwait(false);

                return retorno;
            }
        );
    }

    /// <summary>
    /// Manipula a execução do comando de deploy.
    /// </summary>
    /// <param name="pasta">Pasta contendo os arquivos para deploy.</param>
    /// <param name="bucketName">Nome do bucket no s3.</param>
    /// <param name="ambiente">Ambiente de deploy.</param>
    /// <param name="marketplaceUrl">URL do marketplace.</param>
    /// <param name="simulado">Indica se é uma execução simulada.</param>
    /// <param name="forcar">Força o upload mesmo se o arquivo já existir.</param>
    /// <param name="awsAccessKey">AWS Access Key.</param>
    /// <param name="awsSecretKey">AWS Secret Key.</param>
    /// <param name="awsRegion">AWS Region.</param>
    /// <param name="silencioso">Indica se a saída deve ser silenciosa.</param>
    /// <param name="semCor">Indica se a saída deve ser sem cor.</param>
    /// <param name="resumo">Indica se deve exibir um resumo ao final.</param>
    public async Task<int> HandleAsync
    (
        string pasta,
        string bucketName,
        string ambiente,
        string? marketplaceUrl,
        bool simulado,
        bool forcar,
        string? awsAccessKey,
        string? awsSecretKey,
        string? awsRegion,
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
            {
                var modoTexto = simulado ? " (SIMULADO)" : string.Empty;
                _console.MarkupLineInterpolated($"[blue][[INFO]] Iniciando deploy para ambiente '{ambiente}'{modoTexto}...[/]");
            }

            var resultado = await _deployService.ExecutarDeployAsync
            (
                pasta,
                ambiente,
                bucketName,
                marketplaceUrl,
                simulado,
                forcar,
                awsAccessKey,
                awsSecretKey,
                awsRegion
            ).ConfigureAwait(false);

            sw.Stop();

            var totalArquivos = resultado.ArquivosEnviados.Count + resultado.ArquivosIgnorados.Count + resultado.ArquivosFalharam.Count;
            var tempoExecucao = sw.Elapsed.TotalSeconds;

            if (resultado is { ArquivosFalharam.Count: 0, ArquivosEnviados.Count: > 0 })
            {
                if (silencioso)
                    return 0;

                _console.MarkupLineInterpolated($"[green][[SUCCESS]] Deploy concluído em {tempoExecucao:N1}s![/]");
                _console.MarkupLineInterpolated($"[green] Arquivos processados: {totalArquivos} | Enviados: {resultado.ArquivosEnviados.Count} | Ignorados: {resultado.ArquivosIgnorados.Count} | Falhas: {resultado.ArquivosFalharam.Count}[/]");
                ExibirResumo(resultado, resumo);

                return 0;
            }

            if (silencioso)
                return 1;

            if (resultado.ArquivosFalharam.Count > 0)
                _console.MarkupLineInterpolated($"[red][[ERROR]] Deploy falhou para {resultado.ArquivosFalharam.Count} arquivo(s).[/]");

            if (resultado.ArquivosEnviados.Count == 0)
                _console.MarkupLine("[red][[ERROR]] Nenhum arquivo foi enviado. Verifique se os arquivos .cmpkg e manifesto.dat existem na pasta especificada.[/]");

            _console.MarkupLine("[yellow][[WARN]] Alguns arquivos falharam no deploy. Verifique o resumo para detalhes.[/]");
            _console.MarkupLineInterpolated($"[green] Arquivos processados: {totalArquivos} | Enviados: {resultado.ArquivosEnviados.Count} | Ignorados: {resultado.ArquivosIgnorados.Count} | Falhas: {resultado.ArquivosFalharam.Count}[/]");
            ExibirResumo(resultado, resumo);

            return 1;
        }
        catch (Exception ex)
        {
            _console.MarkupLineInterpolated($"[red][[ERROR]] {ex.Message}[/]");

            throw;
        }
    }

    /// <summary>
    /// Exibe o resumo do deploy de acordo com a opção especificada.
    /// Se a opção for "nenhum", não exibe nada.
    /// </summary>
    /// <param name="resultado">
    /// Resultado do deploy, incluindo arquivos processados e estatísticas.
    /// </param>
    /// <param name="resumo">
    /// Tipo de resumo a ser exibido. Pode ser "nenhum", "console" ou "markdown".
    /// </param>
    private void ExibirResumo(DeployResultado resultado, string? resumo)
    {
        switch (resumo?.ToLowerInvariant())
        {
            case "console":
                new ResumoDeployConsole(_console, resultado).ExibirRelatorio();

                break;
            case "markdown":
                new ResumoDeployMarkdown(_console, resultado).ExibirRelatorio();

                break;
        }
    }
}
