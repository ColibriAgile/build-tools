using System.CommandLine;
using BuildTools.Mcp;

namespace BuildTools.Commands;

/// <summary>
/// Comando que inicia o servidor MCP (stdio) para agentes de IA.
/// </summary>
public sealed class McpCommand : Command
{
    private readonly Option<bool> _permitirProducaoOption = new("--permitir-producao", "-pp")
    {
        Description = "Libera as Tools para publicar no ambiente 'producao' (opcional)"
    };

    /// <summary>
    /// Inicializa uma nova instância da classe <see cref="McpCommand"/>.
    /// </summary>
    /// <param name="servidorMcp">Servidor MCP a executar.</param>
    public McpCommand(IServidorMcp servidorMcp)
        : base("mcp", "Inicia o servidor MCP (stdio) para que um agente de IA use as funcionalidades do BuildTools.")
    {
        Add(_permitirProducaoOption);

        SetAction
        (
            async (parseResult, cancellationToken) =>
            {
                var permitirProducao = parseResult.GetValue(_permitirProducaoOption);

                await servidorMcp.ExecutarAsync(new OpcoesServidorMcp(permitirProducao), cancellationToken).ConfigureAwait(false);

                return 0;
            }
        );
    }
}
