using BuildTools.Models;

namespace BuildTools.Services;

/// <summary>
/// Analisa uma pasta de scripts sem gerar arquivos.
/// </summary>
public interface IAnalisadorScriptsService
{
    /// <summary>
    /// Analisa a pasta de scripts conforme as regras do empacotamento.
    /// </summary>
    /// <param name="pasta">Pasta de scripts.</param>
    /// <returns>Análise da pasta.</returns>
    /// <exception cref="DirectoryNotFoundException">A pasta não existe.</exception>
    AnaliseScripts Analisar(string pasta);
}
