namespace BuildTools.Extensions;

/// <summary>
/// Extensões para formatação de tamanhos de arquivo.
/// </summary>
public static class TamanhoArquivoExtensions
{
    private static readonly string[] UNIDADES = ["B", "KB", "MB", "GB", "TB"];

    /// <summary>
    /// Converte um tamanho em bytes para uma representação legível.
    /// </summary>
    /// <param name="bytes">O tamanho em bytes.</param>
    /// <returns>Uma string formatada como "1,2 KB" ou "512 B".</returns>
    public static string ParaTamanhoLegivel(this long bytes)
    {
        if (bytes == 0)
            return "0 B";

        var unidadeIndex = 0;
        var tamanho = (double)bytes;

        while (tamanho >= 1024 && unidadeIndex < UNIDADES.Length - 1)
        {
            tamanho /= 1024;
            unidadeIndex++;
        }

        return tamanho < 10 && unidadeIndex > 0 && tamanho % 1 != 0
            ? $"{tamanho:F1} {UNIDADES[unidadeIndex]}"
            : $"{tamanho:F0} {UNIDADES[unidadeIndex]}";
    }
}
