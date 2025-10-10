using System.Security.Cryptography;

namespace BuildTools.Services;

public sealed class AssinadorArquivo : IAssinadorArquivo
{
    private static readonly byte[] _complemento = "*(&*&¨%ASDFG"u8.ToArray();

    private static byte[] GerarHash(byte[] bytes)
    {
        var buffer = new byte[_complemento.Length + bytes.Length];
        Array.Copy(_complemento, 0, buffer, 0, _complemento.Length);
        Array.Copy(bytes, 0, buffer, _complemento.Length, bytes.Length);

        return MD5.HashData(buffer);
    }

    /// <inheritdoc />
    public bool AssinarArquivo(string caminhoArquivo, bool forcarReAssinatura = false)
    {
        var fileInfo = new FileInfo(caminhoArquivo);

        if (fileInfo.Length < 1024)
            return false;

        // Verifica se já está assinado
        if (ValidarArquivo(caminhoArquivo))
        {
            if (!forcarReAssinatura)
            {
                // Arquivo já está assinado e não foi solicitado forçar re-assinatura
                return false;
            }

            // Remove a assinatura existente
            RemoverAssinatura(caminhoArquivo);
        }

        using var arquivo = new FileStream(caminhoArquivo, FileMode.Open, FileAccess.ReadWrite);
        var buffer = new byte[1024];
        arquivo.ReadExactly(buffer, 0, 1024);
        arquivo.Seek(0, SeekOrigin.End);

        var hash = GerarHash(buffer);
        arquivo.Write(hash, 0, hash.Length);

        return true;
    }

    /// <inheritdoc />
    public bool ValidarArquivo(string caminhoArquivo)
    {
        try
        {
            using var arquivo = new FileStream(caminhoArquivo, FileMode.Open, FileAccess.Read);
            var buffer = new byte[1024];
            arquivo.ReadExactly(buffer, 0, 1024);
            arquivo.Seek(-16, SeekOrigin.End);
            var assinaturaExistente = new byte[16];
            arquivo.ReadExactly(assinaturaExistente, 0, 16);
            var hashCalculado = GerarHash(buffer);

            return CompararBytes(assinaturaExistente, hashCalculado);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Remove a assinatura de um arquivo (últimos 16 bytes)
    /// </summary>
    private static void RemoverAssinatura(string caminhoArquivo)
    {
        var fileInfo = new FileInfo(caminhoArquivo);

        using var arquivo = new FileStream(caminhoArquivo, FileMode.Open, FileAccess.Write);
        // Trunca o arquivo removendo os últimos 16 bytes (assinatura MD5)
        arquivo.SetLength(fileInfo.Length - 16);
    }

    private static bool CompararBytes(byte[] array1, byte[] array2)
    {
        if (array1.Length != array2.Length)
            return false;

        return !array1.Where((t, i) => t != array2[i]).Any();
    }
}