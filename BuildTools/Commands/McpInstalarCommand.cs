using System.CommandLine;
using BuildTools.Services;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

namespace BuildTools.Commands;

/// <summary>
/// Comando que registra o servidor MCP do BuildTools no Claude Code e no Codex.
/// </summary>
public sealed class McpInstalarCommand : Command
{
    private readonly IInstaladorMcpService _instaladorMcpService;
    private readonly IAnsiConsole _console;

    private readonly Option<string> _clienteOption = SaidaClienteMcp.CriarOpcaoCliente();

    private readonly Option<bool> _permitirProducaoOption = new("--permitir-producao", "-pp")
    {
        Description = "Registra o servidor com as Tools liberadas para publicar no ambiente 'producao' (opcional)"
    };

    /// <summary>
    /// Inicializa uma nova instância da classe <see cref="McpInstalarCommand"/>.
    /// </summary>
    /// <param name="silenciosoOption">Opção para execução silenciosa.</param>
    /// <param name="semCorOption">Opção para execução sem cores.</param>
    /// <param name="instaladorMcpService">Serviço que registra o servidor nos clientes.</param>
    /// <param name="console">Console para saída de informações.</param>
    public McpInstalarCommand
    (
        [FromKeyedServices("silencioso")] Option<bool> silenciosoOption,
        [FromKeyedServices("semCor")] Option<bool> semCorOption,
        IInstaladorMcpService instaladorMcpService,
        IAnsiConsole console
    )
        : base("mcp-instalar", "Registra o servidor MCP 'buildtools' no Claude Code (escopo user) e no Codex.")
    {
        _instaladorMcpService = instaladorMcpService;
        _console = console;

        Add(_clienteOption);
        Add(_permitirProducaoOption);

        SetAction
        (
            async (parseResult, _) =>
            {
                var cliente = parseResult.GetValue(_clienteOption)!;
                var permitirProducao = parseResult.GetValue(_permitirProducaoOption);
                var silencioso = parseResult.GetValue(silenciosoOption);
                var semCor = parseResult.GetValue(semCorOption);

                return await HandleAsync(cliente, permitirProducao, silencioso, semCor).ConfigureAwait(false);
            }
        );
    }

    /// <summary>
    /// Manipula a execução do comando de registro do servidor MCP.
    /// </summary>
    /// <param name="cliente">Valor da opção <c>--cliente</c>.</param>
    /// <param name="permitirProducao">Indica se o registro inclui <c>--permitir-producao</c>.</param>
    /// <param name="silencioso">Indica se a saída deve ser silenciosa.</param>
    /// <param name="semCor">Indica se a saída deve ser sem cor.</param>
    /// <returns>1 se algum cliente falhou; senão 0.</returns>
    private async Task<int> HandleAsync(string cliente, bool permitirProducao, bool silencioso, bool semCor)
    {
        if (semCor)
            _console.Profile.Capabilities.Ansi = false;

        try
        {
            if (!silencioso)
                _console.MarkupLineInterpolated($"[blue][[INFO]] Registrando o servidor MCP '{InstaladorMcpService.NOME_SERVIDOR}'...[/]");

            var resultados = await _instaladorMcpService.InstalarAsync(SaidaClienteMcp.Converter(cliente), permitirProducao).ConfigureAwait(false);

            return SaidaClienteMcp.Exibir(_console, resultados, silencioso);
        }
        catch (Exception ex)
        {
            _console.MarkupLineInterpolated($"[red][[ERROR]] {ex.Message}[/]");

            return 1;
        }
    }
}
