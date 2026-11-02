using BuildTools.Models;

namespace BuildTools.Mcp.Resultados;

/// <summary>
/// Resultado publicado pelas Tools <c>assinar</c> e <c>validar_assinatura</c>.
/// </summary>
/// <param name="CaminhoArquivo">Caminho do arquivo .exe.</param>
/// <param name="Operacao">Operação executada: <c>assinatura</c> ou <c>validacao</c>.</param>
/// <param name="Sucesso">
/// Na assinatura, indica se o arquivo foi assinado. Na validação, indica se a assinatura é válida.
/// </param>
/// <param name="Mensagem">Mensagem do resultado.</param>
/// <param name="TamanhoBytes">Tamanho do arquivo em bytes.</param>
/// <param name="Forcar">Indica se a re-assinatura foi forçada.</param>
public sealed record AssinaturaResultadoMcp
(
    string CaminhoArquivo,
    string Operacao,
    bool Sucesso,
    string Mensagem,
    long TamanhoBytes,
    bool Forcar
)
{
    /// <summary>
    /// Converte o resultado do serviço de assinatura.
    /// </summary>
    /// <param name="resultado">Resultado do serviço.</param>
    /// <returns>Resultado publicado.</returns>
    public static AssinaturaResultadoMcp De(AssinaturaArquivoResultado resultado)
        => new
        (
            resultado.CaminhoArquivo,
            resultado.OperacaoValidacao ? "validacao" : "assinatura",
            resultado.Sucesso,
            resultado.Mensagem,
            resultado.TamanhoArquivo,
            resultado.ForcarReAssinatura
        );
}
