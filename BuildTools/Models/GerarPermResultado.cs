using System.Diagnostics.CodeAnalysis;

namespace BuildTools.Models;

/// <summary>
/// Representa o resultado da operação de geração de arquivos .perm.
/// </summary>
/// <param name="arquivosProcessados">Lista de arquivos processados com sucesso.</param>
/// <param name="pastaDestino">Pasta onde os arquivos .perm foram gerados.</param>
[ExcludeFromCodeCoverage]
public sealed record GerarPermResultado(
    IReadOnlyList<ArquivoPermProcessado> arquivosProcessados,
    string pastaDestino
);

/// <summary>
/// Representa um arquivo .yml processado e convertido para .perm.
/// </summary>
/// <param name="ArquivoOriginal">Caminho do arquivo .yml original.</param>
/// <param name="ArquivoPerm">Caminho do arquivo .perm gerado.</param>
/// <param name="TamanhoBytes">Tamanho do arquivo .perm em bytes.</param>
[ExcludeFromCodeCoverage]
public sealed record ArquivoPermProcessado(
    string ArquivoOriginal,
    string ArquivoPerm,
    long TamanhoBytes
);
