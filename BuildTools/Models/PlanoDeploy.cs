namespace BuildTools.Models;

/// <summary>
/// Planejamento de deploy: o que um deploy faria numa pasta, sem alterar nada.
/// </summary>
/// <param name="Ambiente">Ambiente do deploy.</param>
/// <param name="Bucket">Bucket S3 de destino.</param>
/// <param name="Regiao">Região AWS.</param>
/// <param name="UrlMarketplace">URL do marketplace que seria notificado.</param>
/// <param name="CredenciaisAws">Indica se as credenciais AWS estão disponíveis no ambiente do processo.</param>
/// <param name="Pacotes">Pacotes que o deploy processaria.</param>
public sealed record PlanoDeploy
(
    string Ambiente,
    string Bucket,
    string Regiao,
    string UrlMarketplace,
    bool CredenciaisAws,
    IReadOnlyList<PacotePlanejado> Pacotes
);

/// <summary>
/// Pacote no Planejamento de deploy.
/// </summary>
/// <param name="Manifesto">Nome do arquivo do Manifesto expandido.</param>
/// <param name="Nome">Nome do Pacote.</param>
/// <param name="Versao">Versão do Pacote.</param>
/// <param name="Develop">Indica se é versão de desenvolvimento.</param>
/// <param name="NomeArquivoCmpkg">Nome esperado do Pacote.</param>
/// <param name="CmpkgEncontrado">Indica se o Pacote existe com o nome esperado.</param>
/// <param name="RenomearDe">Pacote que o deploy renomearia para o nome esperado.</param>
/// <param name="ChaveS3">Chave do objeto no S3.</param>
/// <param name="UrlS3">URL pública do objeto no S3.</param>
/// <param name="ExistenciaS3">Situação do objeto no S3.</param>
/// <param name="Detalhe">Erro de leitura do manifesto ou da consulta ao S3.</param>
public sealed record PacotePlanejado
(
    string Manifesto,
    string? Nome,
    string? Versao,
    bool Develop,
    string? NomeArquivoCmpkg,
    bool CmpkgEncontrado,
    string? RenomearDe,
    string? ChaveS3,
    string? UrlS3,
    ExistenciaS3 ExistenciaS3,
    string? Detalhe
);

/// <summary>
/// Situação de um Pacote no S3 segundo o Planejamento de deploy.
/// </summary>
public enum ExistenciaS3
{
    /// <summary>O objeto já existe; o deploy sem <c>forcar</c> o ignoraria.</summary>
    Existe,

    /// <summary>O objeto não existe; o deploy o enviaria.</summary>
    NaoExiste,

    /// <summary>Sem credenciais AWS ou sem manifesto legível; a consulta não foi feita.</summary>
    NaoVerificado,

    /// <summary>A consulta ao S3 falhou.</summary>
    Erro
}
