using BuildTools.Models;

namespace BuildTools.Mcp.Resultados;

/// <summary>
/// Resultado publicado pela Tool <c>deploy</c>.
/// </summary>
/// <param name="Ambiente">Ambiente do deploy.</param>
/// <param name="Bucket">Bucket S3 de destino.</param>
/// <param name="Regiao">Região AWS.</param>
/// <param name="UrlMarketplace">URL do marketplace notificado.</param>
/// <param name="TempoExecucaoSegundos">Tempo total em segundos.</param>
/// <param name="Enviados">Pacotes enviados e notificados.</param>
/// <param name="Ignorados">Pacotes ignorados porque já existiam no S3.</param>
/// <param name="Falharam">Pacotes com falha no envio ou na notificação.</param>
public sealed record DeployResultadoMcp
(
    string Ambiente,
    string Bucket,
    string Regiao,
    string UrlMarketplace,
    double TempoExecucaoSegundos,
    IReadOnlyList<DeployArquivoMcp> Enviados,
    IReadOnlyList<DeployArquivoMcp> Ignorados,
    IReadOnlyList<DeployArquivoMcp> Falharam
)
{
    /// <summary>
    /// Converte o resultado do serviço de deploy.
    /// </summary>
    /// <param name="resultado">Resultado do serviço.</param>
    /// <returns>Resultado publicado.</returns>
    public static DeployResultadoMcp De(DeployResultado resultado)
        => new
        (
            resultado.Ambiente,
            resultado.Bucket,
            resultado.Regiao,
            resultado.UrlMarketplace,
            Math.Round(resultado.TempoExecucao.TotalSeconds, 1),
            [.. resultado.ArquivosEnviados.Select(DeployArquivoMcp.De)],
            [.. resultado.ArquivosIgnorados.Select(DeployArquivoMcp.De)],
            [.. resultado.ArquivosFalharam.Select(DeployArquivoMcp.De)]
        );
}

/// <summary>
/// Pacote processado no deploy.
/// </summary>
/// <param name="NomeArquivoS3">Nome do Pacote no S3.</param>
/// <param name="CaminhoArquivo">Caminho local do Pacote.</param>
/// <param name="Nome">Nome do Pacote no manifesto.</param>
/// <param name="Versao">Versão do Pacote.</param>
/// <param name="Develop">Indica se é versão de desenvolvimento.</param>
/// <param name="UrlS3">URL do Pacote no S3.</param>
/// <param name="MensagemErro">Motivo da falha ou do descarte.</param>
public sealed record DeployArquivoMcp
(
    string NomeArquivoS3,
    string CaminhoArquivo,
    string? Nome,
    string? Versao,
    bool Develop,
    string? UrlS3,
    string? MensagemErro
)
{
    /// <summary>
    /// Converte um arquivo processado pelo serviço de deploy.
    /// </summary>
    /// <param name="arquivo">Arquivo do serviço.</param>
    /// <returns>Arquivo publicado.</returns>
    public static DeployArquivoMcp De(DeployArquivo arquivo)
        => new
        (
            arquivo.NomeArquivoS3,
            arquivo.CaminhoArquivo,
            arquivo.Manifesto?.Nome,
            arquivo.Manifesto?.Versao,
            arquivo.Manifesto?.Develop ?? false,
            arquivo.UrlS3,
            arquivo.MensagemErro
        );
}
