using BuildTools.Models;

namespace BuildTools.Services;

/// <summary>
/// Registra e remove o servidor MCP do BuildTools no Claude Code e no Codex, pelas CLIs oficiais dos clientes.
/// </summary>
public interface IInstaladorMcpService
{
    /// <summary>
    /// Registra o servidor nos clientes escolhidos, substituindo um registro existente.
    /// </summary>
    /// <param name="clientes">Clientes a registrar.</param>
    /// <param name="permitirProducao">Registra o servidor com <c>--permitir-producao</c>.</param>
    /// <returns>Resultado por cliente.</returns>
    Task<IReadOnlyList<ResultadoClienteMcp>> InstalarAsync(ClienteMcp clientes, bool permitirProducao);

    /// <summary>
    /// Remove o registro do servidor dos clientes escolhidos.
    /// </summary>
    /// <param name="clientes">Clientes de onde remover.</param>
    /// <returns>Resultado por cliente.</returns>
    Task<IReadOnlyList<ResultadoClienteMcp>> RemoverAsync(ClienteMcp clientes);
}
