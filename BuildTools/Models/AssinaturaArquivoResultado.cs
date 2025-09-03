namespace BuildTools.Models;

/// <summary>
/// Representa o resultado do processo de assinatura ou validação de arquivo.
/// </summary>
public sealed class AssinaturaArquivoResultado
{
    /// <summary>
    /// Caminho do arquivo processado.
    /// </summary>
    public string CaminhoArquivo { get; set; } = string.Empty;

    /// <summary>
    /// Indica se a operação foi de validação ou assinatura.
    /// </summary>
    public bool OperacaoValidacao { get; set; }

    /// <summary>
    /// Indica se a operação foi executada com sucesso.
    /// </summary>
    public bool Sucesso { get; set; }

    /// <summary>
    /// Mensagem de resultado da operação.
    /// </summary>
    public string Mensagem { get; set; } = string.Empty;

    /// <summary>
    /// Tempo total de execução da operação.
    /// </summary>
    public TimeSpan TempoExecucao { get; set; }

    /// <summary>
    /// Tamanho do arquivo em bytes.
    /// </summary>
    public long TamanhoArquivo { get; set; }

    /// <summary>
    /// Indica se foi forçada a re-assinatura (apenas para operações de assinatura).
    /// </summary>
    public bool ForcarReAssinatura { get; set; }
}
