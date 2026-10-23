namespace BuildTools.Mcp;

/// <summary>
/// Servidor MCP do BuildTools com transporte stdio.
/// </summary>
public interface IServidorMcp
{
    /// <summary>
    /// Executa o servidor até o cliente fechar a entrada padrão ou o cancelamento.
    /// </summary>
    /// <param name="opcoes">Opções definidas por quem inicia o servidor.</param>
    /// <param name="cancellationToken">Token de cancelamento.</param>
    /// <returns>Tarefa que termina quando o servidor para.</returns>
    Task ExecutarAsync(OpcoesServidorMcp opcoes, CancellationToken cancellationToken);
}
