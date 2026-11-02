using BuildTools.Models;

namespace BuildTools.Services;

/// <summary>
/// Regras de assinatura e de validação de assinatura de arquivos .exe, comuns à CLI e ao servidor MCP.
/// </summary>
public interface IAssinaturaArquivoService
{
    /// <summary>
    /// Confere se o arquivo existe e tem extensão .exe.
    /// </summary>
    /// <param name="caminhoArquivo">Caminho do arquivo.</param>
    /// <exception cref="FileNotFoundException">O arquivo não existe.</exception>
    /// <exception cref="InvalidOperationException">O arquivo não tem extensão .exe.</exception>
    void ValidarEntrada(string caminhoArquivo);

    /// <summary>
    /// Assina o arquivo ou valida a assinatura existente.
    /// </summary>
    /// <param name="caminhoArquivo">Caminho do arquivo .exe.</param>
    /// <param name="validar">Valida a assinatura em vez de assinar.</param>
    /// <param name="forcar">Força a re-assinatura de arquivo já assinado.</param>
    /// <returns>Resultado da operação com a mensagem para o usuário.</returns>
    /// <exception cref="FileNotFoundException">O arquivo não existe.</exception>
    /// <exception cref="InvalidOperationException">O arquivo não tem extensão .exe.</exception>
    AssinaturaArquivoResultado Executar(string caminhoArquivo, bool validar, bool forcar);
}
