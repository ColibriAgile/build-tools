using System.CommandLine;
using BuildTools.Services;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace BuildTools.Commands;

/// <summary>
/// Comando para notificar o marketplace sobre um pacote específico.
/// </summary>
public sealed class NotificarMarketCommand : Command
{
    private readonly IMarketplaceService _marketplaceService;
    private readonly IManifestoService _manifestoService;
    private readonly IAnsiConsole _console;

    private readonly Argument<string> _pastaArgument = new("pasta")
    {
        Description = "Pasta contendo o arquivo manifesto.dat"
    };

    private readonly Option<string> _marketplaceUrlOption = new("--mkt-url", "-m")
    {
        Description = "URL do marketplace (opcional, usa padrão do ambiente)"
    };

    /// <summary>
    /// Inicializa uma nova instância da classe <see cref="NotificarMarketCommand"/>.
    /// </summary>
    /// <param name="silenciosoOption">Opção para execução silenciosa.</param>
    /// <param name="semCorOption">Opção para execução sem cores.</param>    /// <param name="ambienteOption">Opção para seleção de ambiente.</param>
    /// <param name="marketplaceService">Serviço de notificação do marketplace.</param>
    /// <param name="manifestoService">Serviço para leitura de manifestos.</param>
    /// <param name="console">Console para saída de informações.</param>
    public NotificarMarketCommand
    (
        [FromKeyedServices("silencioso")] Option<bool> silenciosoOption,
        [FromKeyedServices("semCor")] Option<bool> semCorOption,
        [FromKeyedServices("ambiente")] Option<string> ambienteOption,
        IMarketplaceService marketplaceService,
        IManifestoService manifestoService,
        IAnsiConsole console
    )
        : base("notificar-market", "Notifica o marketplace sobre um pacote específico")
    {
        _marketplaceService = marketplaceService;
        _manifestoService = manifestoService;
        _console = console;

        Add(_pastaArgument);
        Add(ambienteOption);
        Add(_marketplaceUrlOption);
        Add(semCorOption);
        Add(silenciosoOption);

        SetAction
        (
            async (parserResult, _) =>
            {
                var pasta = parserResult.GetValue(_pastaArgument)!;
                var ambiente = parserResult.GetValue(ambienteOption)!;
                var marketplaceUrl = parserResult.GetValue(_marketplaceUrlOption);
                var silencioso = parserResult.GetValue(silenciosoOption);
                var semCor = parserResult.GetValue(semCorOption);
                var retorno = await HandleAsync(pasta, ambiente, marketplaceUrl, silencioso, semCor).ConfigureAwait(false);

                return retorno;
            }
        );
    }

    /// <summary>
    /// Manipula a execução do comando de notificação do marketplace.
    /// </summary>
    /// <param name="pasta">Pasta contendo o arquivo manifesto.dat.</param>
    /// <param name="ambiente">Ambiente de deploy.</param>
    /// <param name="marketplaceUrl">URL do marketplace.</param>
    /// <param name="silencioso">Indica se a saída deve ser silenciosa.</param>
    /// <param name="semCor">Indica se a saída deve ser sem cor.</param>
    private async Task<int> HandleAsync
    (
        string pasta,
        string ambiente,
        string? marketplaceUrl,
        bool silencioso,
        bool semCor
    )
    {
        if (semCor)
            _console.Profile.Capabilities.Ansi = false;

        try
        {
            if (!silencioso)
                _console.MarkupLineInterpolated($"[blue][[INFO]] Notificando marketplace para ambiente '{ambiente}'...[/]");

            var manifesto = await _manifestoService.LerManifestoDeployAsync(pasta).ConfigureAwait(false);
            var urlMarketplaceFinal = _marketplaceService.ObterUrlMarketplace(ambiente, marketplaceUrl);

            var sucesso = await _marketplaceService.NotificarPacoteAsync(urlMarketplaceFinal, manifesto)
                .ConfigureAwait(false);

            if (!silencioso)
            {
                _console.MarkupLine
                (
                    sucesso
                    ? "[green][[SUCCESS]] Notificação concluída com sucesso![/]"
                    : "[red][[ERROR]] Falha na notificação do marketplace![/]"
                );
            }

            return sucesso ? 0 : 1;
        }
        catch (Exception ex)
        {
            _console.MarkupLineInterpolated($"[red][[ERROR]] {ex.Message}[/]");

            return 1;
        }
    }
}
