namespace BuildTools.Services;

/// <summary>
/// Interface para serviços de criptografia.
/// </summary>
public interface ICriptografiaService
{
    /// <summary>
    /// Criptografa um texto usando AES CBC com PKCS7 padding.
    /// </summary>
    /// <param name="textoPlano">Texto a ser criptografado.</param>
    /// <param name="chave">Chave para criptografia.</param>
    /// <returns>Texto criptografado em Base64 ou null se o texto de entrada for null.</returns>
    string? CriptografarAes(string? textoPlano, string chave);
}
