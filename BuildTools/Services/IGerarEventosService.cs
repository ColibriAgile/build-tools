using BuildTools.Models;

namespace BuildTools.Services;

/// <summary>
/// Interface para serviços de geração do arquivo eventos.json.
/// </summary>
public interface IGerarEventosService
{
    /// <summary>
    /// Gera o arquivo eventos.json dinamicamente a partir do source do Colibri.
    /// </summary>
    /// <param name="sourceFolders">Lista de pastas onde buscar arquivos *.eventos.pas.</param>
    /// <param name="targetFile">Caminho completo ou nome da pasta para gravar o arquivo eventos.json.</param>
    /// <returns>Resultado da operação com informações do arquivo gerado.</returns>
    GerarEventosResultado GerarEventosJson(IReadOnlyList<string> sourceFolders, string targetFile);
}
