namespace BuildTools.Mcp;

/// <summary>
/// Opções definidas pela pessoa que inicia o servidor MCP.
/// </summary>
/// <param name="PermitirProducao">
/// Liberação de produção: quando verdadeiro, as Tools podem publicar no Ambiente <c>producao</c>.
/// </param>
public sealed record OpcoesServidorMcp(bool PermitirProducao);
