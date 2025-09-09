using BuildTools.Models;
using System.Diagnostics.CodeAnalysis;

namespace BuildTools.Services;

/// <summary>
/// Interface para serviços de geração de arquivos .perm.
/// </summary>
public interface IGerarPermService
{
    /// <summary>
    /// Gera arquivos .perm criptografados a partir de arquivos .yml.
    /// </summary>
    /// <param name="origem">Caminho para arquivo ou máscara de arquivos .yml.</param>
    /// <param name="chave">Chave para criptografia.</param>
    /// <param name="destino">Pasta de destino opcional. Se não informada, usa o diretório atual.</param>
    /// <returns>Resultado da operação com informações dos arquivos processados.</returns>
    GerarPermResultado GerarArquivosPerm(string origem, string chave, string? destino = null);
}
