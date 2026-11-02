namespace BuildTools.Services;

/// <summary>
/// Acesso às variáveis de ambiente do processo.
/// </summary>
public interface IVariaveisAmbiente
{
    /// <summary>
    /// Obtém o valor de uma variável de ambiente.
    /// </summary>
    /// <param name="nome">Nome da variável.</param>
    /// <returns>Valor da variável, ou <see langword="null"/> quando ela não existe.</returns>
    string? Obter(string nome);
}
