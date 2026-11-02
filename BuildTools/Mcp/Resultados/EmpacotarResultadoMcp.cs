using BuildTools.Models;

namespace BuildTools.Mcp.Resultados;

/// <summary>
/// Resultado publicado pela Tool <c>empacotar</c>.
/// </summary>
/// <param name="CaminhoPacote">Caminho do Pacote gerado.</param>
/// <param name="CaminhoManifestoExpandido">Caminho do Manifesto expandido gravado na pasta de saída.</param>
/// <param name="ArquivosIncluidos">Arquivos incluídos no Pacote.</param>
public sealed record EmpacotarResultadoMcp
(
    string CaminhoPacote,
    string CaminhoManifestoExpandido,
    IReadOnlyList<ArquivoIncluidoMcp> ArquivosIncluidos
)
{
    /// <summary>
    /// Converte o resultado do serviço de empacotamento.
    /// </summary>
    /// <param name="resultado">Resultado do serviço.</param>
    /// <returns>Resultado publicado.</returns>
    public static EmpacotarResultadoMcp De(EmpacotamentoResultado resultado)
        => new
        (
            resultado.CaminhoPacote,
            resultado.CaminhoManifestoDat,
            [.. resultado.ArquivosIncluidos.Select(static a => new ArquivoIncluidoMcp(a.CaminhoRelativo, a.TamanhoBytes))]
        );
}

/// <summary>
/// Arquivo incluído num Pacote.
/// </summary>
/// <param name="CaminhoRelativo">Caminho do arquivo dentro do Pacote.</param>
/// <param name="TamanhoBytes">Tamanho do arquivo em bytes.</param>
public sealed record ArquivoIncluidoMcp(string CaminhoRelativo, long TamanhoBytes);
