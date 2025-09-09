using System.Diagnostics.CodeAnalysis;

namespace BuildTools.Models;

/// <summary>
/// Representa o resultado da operação de geração do arquivo eventos.json.
/// </summary>
/// <param name="ArquivoGerado">Caminho do arquivo eventos.json gerado.</param>
/// <param name="EventosEncontrados">Dicionário com os eventos encontrados organizados por tipo.</param>
/// <param name="ArquivosProcessados">Lista de arquivos *.eventos.pas processados.</param>
/// <param name="PastasVerificadas">Lista de pastas verificadas durante o processo.</param>
[ExcludeFromCodeCoverage]
public sealed record GerarEventosResultado
(
    string ArquivoGerado,
    IReadOnlyDictionary<string, IReadOnlyList<string>> EventosEncontrados,
    IReadOnlyList<string> ArquivosProcessados,
    IReadOnlyList<string> PastasVerificadas
);
