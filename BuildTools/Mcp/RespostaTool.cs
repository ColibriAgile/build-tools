using System.Text.Json.Serialization.Metadata;

namespace BuildTools.Mcp;

/// <summary>
/// Envelope do resultado estruturado de uma Tool MCP.
/// </summary>
/// <typeparam name="T">Tipo dos dados do resultado.</typeparam>
/// <param name="Dados">Dados do resultado da Tool.</param>
/// <param name="Mensagens">Mensagens de console capturadas durante a execução.</param>
public sealed record RespostaTool<T>(T Dados, IReadOnlyList<MensagemTool> Mensagens);

/// <summary>
/// Define como o <see cref="ExecutorTool"/> transforma o resultado de domínio de uma Tool em resposta.
/// </summary>
/// <typeparam name="TDominio">Tipo do resultado devolvido pelos serviços.</typeparam>
/// <typeparam name="T">Tipo dos dados publicados no resultado estruturado.</typeparam>
/// <param name="TipoJson">Metadados JSON gerados para o envelope.</param>
/// <param name="Mapear">Função que converte o resultado de domínio nos dados publicados.</param>
/// <param name="Markdown">Função que gera o texto markdown a partir do resultado de domínio.</param>
/// <param name="Sucesso">
/// Função que indica se o resultado representa sucesso. Quando ausente, todo resultado sem exceção é sucesso.
/// </param>
public sealed record FormatoResposta<TDominio, T>
(
    JsonTypeInfo<RespostaTool<T>> TipoJson,
    Func<TDominio, T> Mapear,
    Func<TDominio, string> Markdown,
    Func<TDominio, bool>? Sucesso = null
);
