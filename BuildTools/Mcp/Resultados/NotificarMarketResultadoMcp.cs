namespace BuildTools.Mcp.Resultados;

/// <summary>
/// Resultado publicado pela Tool <c>notificar_market</c>.
/// </summary>
/// <param name="UrlMarketplace">URL do marketplace notificado.</param>
/// <param name="Nome">Nome do Pacote.</param>
/// <param name="Versao">Versão do Pacote.</param>
/// <param name="Develop">Indica se é versão de desenvolvimento.</param>
/// <param name="Sucesso">Indica se o marketplace aceitou a notificação.</param>
public sealed record NotificarMarketResultadoMcp(string UrlMarketplace, string Nome, string Versao, bool Develop, bool Sucesso);
