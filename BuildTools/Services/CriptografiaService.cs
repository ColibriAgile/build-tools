using System.Security.Cryptography;
using System.Text;

namespace BuildTools.Services;

/// <summary>
/// Implementação de serviços de criptografia usando AES.
/// </summary>
public sealed class CriptografiaService : ICriptografiaService
{
    private const int KEY_SIZE = 16; // 128 bits - compatível com CoLib.Comum
    private const int IV_SIZE = 16;  // 128 bits
    private const int ITERATIONS = 1000;
    private static readonly byte[] _salt = "salt"u8.ToArray();

    /// <inheritdoc />
    public string? CriptografarAes(string? textoPlano, string chave)
    {
        if (textoPlano is null)
            return null;

        GerarChaveEIv(chave, out var key, out var iv);
        var bytesTextoPlano = Encoding.UTF8.GetBytes(textoPlano);

        using var aes = Aes.Create();
        aes.Key = key;
        aes.IV = iv;

        using var memoryStream = new MemoryStream();
        using var cryptoStream = new CryptoStream(memoryStream, aes.CreateEncryptor(), CryptoStreamMode.Write);

        cryptoStream.Write(bytesTextoPlano, 0, bytesTextoPlano.Length);
        cryptoStream.FlushFinalBlock();

        return Convert.ToBase64String(memoryStream.ToArray());
    }

    /// <summary>
    /// Gera chave e IV usando PBKDF2 com SHA1, compatível com CoLib.Comum.Criptografia.
    /// IMPORTANTE: Usa o mesmo algoritmo de CoLib.Comum para garantir compatibilidade.
    /// </summary>
    /// <param name="password">Senha para derivar a chave.</param>
    /// <param name="key">Chave de 128 bits derivada.</param>
    /// <param name="iv">IV de 128 bits derivado.</param>
    private static void GerarChaveEIv(string password, out byte[] key, out byte[] iv)
    {
        // Usa o mesmo algoritmo de CoLib.Comum.Criptografia.GenerateKeyAndIv
        #pragma warning disable SYSLIB0060
        using var pdb = new Rfc2898DeriveBytes(password, _salt, ITERATIONS, HashAlgorithmName.SHA1);
        #pragma warning restore SYSLIB0060

        key = pdb.GetBytes(KEY_SIZE); // 128 bits
        iv = pdb.GetBytes(IV_SIZE);   // 128 bits
    }
}
