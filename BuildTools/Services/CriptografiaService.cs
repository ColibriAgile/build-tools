using System.Security.Cryptography;
using System.Text;

namespace BuildTools.Services;

/// <summary>
/// Implementação de serviços de criptografia usando AES.
/// </summary>
public sealed class CriptografiaService : ICriptografiaService
{
    private const int KeySize = 32; // 256 bits
    private const int IvSize = 16;  // 128 bits
    private const int Iterations = 1000;
    private static readonly byte[] Salt = "salt"u8.ToArray();

    /// <inheritdoc />
    public string? CriptografarAes(string? textoPlano, string chave)
    {
        if (textoPlano is null)
            return null;

        var (key, iv) = GerarChaveEIv(chave);
        var bytesTextoPlano = Encoding.UTF8.GetBytes(textoPlano);

        using var aes = Aes.Create();
        aes.Key = key;
        aes.IV = iv;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        using var encryptor = aes.CreateEncryptor();
        var bytesCriptografados = encryptor.TransformFinalBlock(bytesTextoPlano, 0, bytesTextoPlano.Length);

        return Convert.ToBase64String(bytesCriptografados);
    }

    /// <summary>
    /// Gera chave e IV usando PBKDF2 com SHA1, compatível com a implementação Python.
    /// </summary>
    /// <param name="senha">Senha para derivar a chave.</param>
    /// <returns>Tupla contendo a chave (32 bytes) e IV (16 bytes).</returns>
    private static (byte[] key, byte[] iv) GerarChaveEIv(string senha)
    {
        var senhaBytes = Encoding.UTF8.GetBytes(senha);
        
        using var pbkdf2 = new Rfc2898DeriveBytes(senhaBytes, Salt, Iterations, HashAlgorithmName.SHA1);
        var keyMaterial = pbkdf2.GetBytes(KeySize + IvSize); // 48 bytes total
        
        var key = new byte[KeySize];
        var iv = new byte[IvSize];
        
        Array.Copy(keyMaterial, 0, key, 0, KeySize);
        Array.Copy(keyMaterial, KeySize, iv, 0, IvSize);
        
        return (key, iv);
    }
}
