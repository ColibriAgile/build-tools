namespace BuildTools.Services;

/// <summary>
/// Localiza executáveis no PATH do processo.
/// </summary>
public interface ILocalizadorExecutavel
{
    /// <summary>
    /// Localiza um executável pelo nome, nas pastas do PATH e com as extensões do PATHEXT.
    /// </summary>
    /// <param name="nome">Nome sem extensão (ex.: <c>claude</c>).</param>
    /// <returns>Caminho completo do primeiro arquivo encontrado, ou <see langword="null"/>.</returns>
    string? Localizar(string nome);
}
