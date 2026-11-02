using System.CommandLine;
using BuildTools.Services;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace BuildTools.Commands;

/// <summary>
/// Comando que remove o registro do servidor MCP do BuildTools do Claude Code e do Codex.
/// </summary>
public sealed class McpRemoverCommand : Command
{
    private readonly IInstaladorMcpService _instaladorMcpService;
    private readonly IAnsiConsole _console;

    private readonly Option<string> _clienteOption = SaidaClienteMcp.CriarOpcaoCliente();

    /// <summary>
    /// Inicializa uma nova instância da classe <see cref="McpRemoverCommand"/>.
    /// </summary>
    /// <param name="silenciosoOption">Opção para execução silenciosa.</param>
    /// <param name="semCorOption">Opção para execução sem cores.</param>
    /// <param name="instaladorMcpService">Serviço que remove o registro dos clientes.</param>
    /// <param name="console">Console para saída de informações.</param>
    public McpRemoverCommand
    (
        [FromKeyedServices("silencioso")] Option<bool> silenciosoOption,
        [FromKeyedServices("semCor")] Option<bool> semCorOption,
        IInstaladorMcpService instaladorMcpService,
        IAnsiConsole console
    )
        : base("mcp-remover", "Remove o registro do servidor MCP 'buildtools' do Claude Code e do Codex.")
    {
        _instaladorMcpService = instaladorMcpService;
        _console = console;

        Add(_clienteOption);

        SetAction
        (
            async (parseResult, _) =>
            {
                var cliente = parseResult.GetValue(_clienteOption)!;
                var silencioso = parseResult.GetValue(silenciosoOption);
                var semCor = parseResult.GetValue(semCorOption);

                return await HandleAsync(cliente, silencioso, semCor).ConfigureAwait(false);
            }
        );
    }

    /// <summary>
    /// Manipula a execução do comando de remoção do servidor MCP.
    /// </summary>
    /// <param name="cliente">Valor da opção <c>--cliente</c>.</param>
    /// <param name="silencioso">Indica se a saída deve ser silenciosa.</param>
    /// <param name="semCor">Indica se a saída deve ser sem cor.</param>
    /// <returns>1 se algum cliente falhou; senão 0.</returns>
    private async Task<int> HandleAsync(string cliente, bool silencioso, bool semCor)
    {
        if (semCor)
            _console.Profile.Capabilities.Ansi = false;

        try
        {
            if (!silencioso)
                _console.MarkupLineInterpolated($"[blue][[INFO]] Removendo o servidor MCP '{InstaladorMcpService.NOME_SERVIDOR}'...[/]");

            var resultados = await _instaladorMcpService.RemoverAsync(SaidaClienteMcp.Converter(cliente)).ConfigureAwait(false);

            return SaidaClienteMcp.Exibir(_console, resultados, silencioso);
        }
        catch (Exception ex)
        {
            _console.MarkupLineInterpolated($"[red][[ERROR]] {ex.Message}[/]");

            return 1;
        }
    }
}
