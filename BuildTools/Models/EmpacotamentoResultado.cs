namespace BuildTools.Models;

/// <summary>
/// Informações sobre um arquivo incluído no empacotamento.
/// </summary>
/// <param name="CaminhoRelativo">
/// O caminho relativo do arquivo incluído no pacote.
/// </param>
/// <param name="TamanhoBytes">
/// O tamanho do arquivo em bytes.
/// </param>
public sealed record ArquivoIncluido(string CaminhoRelativo, long TamanhoBytes);

/// <summary>
/// Resultado do empacotamento, incluindo caminho do pacote e arquivos incluídos.
/// </summary>
/// <param name="CaminhoPacote">
/// O caminho completo do pacote gerado.
/// </param>
/// <param name="CaminhoManifestoDat">
/// O caminho completo do manifesto.dat utilizado no empacotamento.
/// </param>
/// <param name="ArquivosIncluidos">
/// A lista de arquivos incluídos no pacote, com caminhos relativos e tamanhos.
/// </param>
public sealed record EmpacotamentoResultado(string CaminhoPacote, string CaminhoManifestoDat, List<ArquivoIncluido> ArquivosIncluidos);
