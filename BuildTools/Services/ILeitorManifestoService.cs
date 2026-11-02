using BuildTools.Models;

namespace BuildTools.Services;

/// <summary>
/// Lê os manifestos de uma pasta sem gerar nem alterar arquivos.
/// </summary>
public interface ILeitorManifestoService
{
    /// <summary>
    /// Lê o Manifesto de origem, o Manifesto expandido e as Dependências de uma pasta.
    /// </summary>
    /// <param name="pasta">Pasta de origem ou de saída.</param>
    /// <returns>Leitura dos manifestos encontrados.</returns>
    /// <exception cref="DirectoryNotFoundException">A pasta não existe.</exception>
    /// <exception cref="FileNotFoundException">A pasta não tem nenhum manifesto.</exception>
    Task<LeituraManifesto> LerAsync(string pasta);
}
