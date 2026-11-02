using BuildTools.Models;

namespace BuildTools.Mcp.Resultados;

/// <summary>
/// Resultado publicado pela Tool <c>gerar_eventos</c>.
/// </summary>
/// <param name="ArquivoGerado">Caminho do eventos.json gerado.</param>
/// <param name="Eventos">Eventos encontrados por tipo.</param>
/// <param name="ArquivosProcessados">Arquivos *.eventos.pas processados.</param>
/// <param name="PastasVerificadas">Pastas verificadas.</param>
public sealed record GerarEventosResultadoMcp
(
    string ArquivoGerado,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Eventos,
    IReadOnlyList<string> ArquivosProcessados,
    IReadOnlyList<string> PastasVerificadas
)
{
    /// <summary>
    /// Converte o resultado do serviço de geração de eventos.
    /// </summary>
    /// <param name="resultado">Resultado do serviço.</param>
    /// <returns>Resultado publicado.</returns>
    public static GerarEventosResultadoMcp De(GerarEventosResultado resultado)
        => new
        (
            resultado.ArquivoGerado,
            resultado.EventosEncontrados.ToDictionary(static e => e.Key, static e => e.Value),
            [.. resultado.ArquivosProcessados],
            [.. resultado.PastasVerificadas]
        );
}
