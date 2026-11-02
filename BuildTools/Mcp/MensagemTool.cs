namespace BuildTools.Mcp;

/// <summary>
/// Mensagem de console capturada durante a execução de uma Tool MCP.
/// </summary>
/// <param name="Nivel">
/// Nível da mensagem: INFO, WARN, ERROR, SUCCESS, DEBUG ou TEXTO (linha sem marcador).
/// </param>
/// <param name="Texto">Texto da mensagem, sem o marcador de nível e sem marcação de cor.</param>
public sealed record MensagemTool(string Nivel, string Texto);
