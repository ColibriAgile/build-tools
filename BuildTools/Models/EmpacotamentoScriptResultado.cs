namespace BuildTools.Models;

/// <summary>
/// Representa o resultado do empacotamento de scripts SQL.
/// </summary>
/// <param name="ArquivosGerados">
/// A lista de arquivos ZIP gerados durante o empacotamento.
/// </param>
/// <param name="ArquivosRenomeados">
/// A lista de arquivos renomeados, onde cada tupla contém o nome antigo e o novo.
/// </param>
/// <param name="CaminhoPacote">
/// O caminho completo do pacote .cmpkg gerado (opcional).
/// </param>
/// <param name="CaminhoManifestoDat">
/// O caminho completo do manifesto.dat gerado (opcional).
/// </param>
public record EmpacotamentoScriptResultado
(
    List<string> ArquivosGerados,
    List<(string Antigo, string Novo)> ArquivosRenomeados,
    string? CaminhoPacote = null,
    string? CaminhoManifestoDat = null
);
