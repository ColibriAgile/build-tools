namespace BuildTools.Services;

/// <summary>
/// Interface para assinatura de arquivos.
/// </summary>
public interface IAssinadorArquivo
{
    /// <summary>
    /// Adiciona uma assinatura a um arquivo.
    /// </summary>
    /// <param name="caminhoArquivo">
    /// O caminho do arquivo a ser assinado.
    /// </param>
    /// <param name="forcarReAssinatura">
    /// Se true, remove a assinatura existente e assina novamente.
    /// </param>
    /// <returns>
    /// true se o arquivo foi assinado com sucesso, false caso contrário.
    /// </returns>
    bool AssinarArquivo(string caminhoArquivo, bool forcarReAssinatura = false);        

    /// <summary>
    /// Valida a assinatura de um arquivo.
    /// </summary>
    /// <param name="caminhoArquivo">
    /// O caminho do arquivo a ser validado.
    /// </param>
    /// <returns>
    /// true se a assinatura for válida, false caso contrário.
    /// </returns>
    bool ValidarArquivo(string caminhoArquivo);
}
