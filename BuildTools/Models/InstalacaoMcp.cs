namespace BuildTools.Models;

/// <summary>
/// Clientes MCP em que o servidor do BuildTools pode ser registrado.
/// </summary>
public enum ClienteMcp
{
    /// <summary>Claude Code e Codex.</summary>
    Todos,

    /// <summary>Claude Code.</summary>
    Claude,

    /// <summary>Codex.</summary>
    Codex
}

/// <summary>
/// Situação de um cliente MCP depois da instalação ou da remoção do registro.
/// </summary>
public enum SituacaoClienteMcp
{
    /// <summary>O servidor foi registrado no cliente.</summary>
    Registrado,

    /// <summary>O registro do servidor foi removido do cliente.</summary>
    Removido,

    /// <summary>O cliente não tinha o servidor registrado.</summary>
    NaoRegistrado,

    /// <summary>O executável do cliente não está no PATH.</summary>
    ClienteAusente,

    /// <summary>A CLI do cliente falhou.</summary>
    Falha
}

/// <summary>
/// Resultado da instalação ou da remoção do registro num cliente MCP.
/// </summary>
/// <param name="Cliente">Nome do cliente (ex.: Claude Code).</param>
/// <param name="Situacao">Situação final.</param>
/// <param name="Detalhe">Saída da CLI ou motivo, quando houver.</param>
public sealed record ResultadoClienteMcp(string Cliente, SituacaoClienteMcp Situacao, string? Detalhe);
