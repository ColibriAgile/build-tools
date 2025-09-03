using System.Security.Cryptography;
using System.Text;

namespace BuildTools.Services;

public class AssinadorArquivo : IAssinadorArquivo
{
    private static readonly byte[] Complemento = Encoding.UTF8.GetBytes("*(&*&¨%ASDFG");

    private static byte[] GerarHash(byte[] bytes)
    {
        var buffer = new byte[Complemento.Length + bytes.Length];
        Array.Copy(Complemento, 0, buffer, 0, Complemento.Length);
        Array.Copy(bytes, 0, buffer, Complemento.Length, bytes.Length);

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

        for (int i = 0; i < array1.Length; i++)
        {
            if (array1[i] != array2[i])
                return false;
        }

        return true;
    }
}