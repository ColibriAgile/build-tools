using BuildTools.Models;

namespace BuildTools.Mcp.Resultados;

/// <summary>
/// Resultado publicado pela Tool <c>gerar_perm</c>.
/// </summary>
/// <param name="PastaDestino">Pasta onde os arquivos .perm foram gerados.</param>
/// <param name="Arquivos">Arquivos .yml convertidos em .perm.</param>
public sealed record GerarPermResultadoMcp(string PastaDestino, IReadOnlyList<ArquivoPermMcp> Arquivos)
{
    /// <summary>
    /// Converte o resultado do serviço de geração de .perm.
    /// </summary>
    /// <param name="resultado">Resultado do serviço.</param>
    /// <returns>Resultado publicado.</returns>
    public static GerarPermResultadoMcp De(GerarPermResultado resultado)
        => new
        (
            resultado.pastaDestino,
            [.. resultado.arquivosProcessados.Select(static a => new ArquivoPermMcp(a.ArquivoOriginal, a.ArquivoPerm, a.TamanhoBytes))]
        );
}

/// <summary>
/// Arquivo .yml convertido em .perm.
/// </summary>
/// <param name="ArquivoOriginal">Caminho do arquivo .yml.</param>
/// <param name="ArquivoPerm">Caminho do arquivo .perm gerado.</param>
/// <param name="TamanhoBytes">Tamanho do arquivo .perm em bytes.</param>
public sealed record ArquivoPermMcp(string ArquivoOriginal, string ArquivoPerm, long TamanhoBytes);
