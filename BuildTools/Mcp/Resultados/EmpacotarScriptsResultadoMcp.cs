using BuildTools.Models;

namespace BuildTools.Mcp.Resultados;

/// <summary>
/// Resultado publicado pela Tool <c>empacotar_scripts</c>.
/// </summary>
/// <param name="ArquivosGerados">Caminhos dos zips de scripts gerados.</param>
/// <param name="ArquivosRenomeados">Zips renomeados pela padronização de nomes.</param>
public sealed record EmpacotarScriptsResultadoMcp
(
    IReadOnlyList<string> ArquivosGerados,
    IReadOnlyList<ArquivoRenomeadoMcp> ArquivosRenomeados
)
{
    /// <summary>
    /// Converte o resultado do serviço de empacotamento de scripts.
    /// </summary>
    /// <param name="resultado">Resultado do serviço.</param>
    /// <returns>Resultado publicado.</returns>
    public static EmpacotarScriptsResultadoMcp De(EmpacotamentoScriptResultado resultado)
        => new
        (
            [.. resultado.ArquivosGerados],
            [.. resultado.ArquivosRenomeados.Select(static r => new ArquivoRenomeadoMcp(r.Antigo, r.Novo))]
        );
}

/// <summary>
/// Arquivo renomeado.
/// </summary>
/// <param name="Antigo">Nome ou caminho anterior.</param>
/// <param name="Novo">Nome ou caminho novo.</param>
public sealed record ArquivoRenomeadoMcp(string Antigo, string Novo);
