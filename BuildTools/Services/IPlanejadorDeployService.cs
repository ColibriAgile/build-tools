using BuildTools.Models;

namespace BuildTools.Services;

/// <summary>
/// Monta o Planejamento de deploy de uma pasta, sem alterar arquivos nem serviços externos.
/// </summary>
public interface IPlanejadorDeployService
{
    /// <summary>
    /// Monta o Planejamento de deploy.
    /// </summary>
    /// <param name="pasta">Pasta com os Manifestos expandidos (*.dat) e os Pacotes.</param>
    /// <param name="ambiente">Ambiente do deploy.</param>
    /// <param name="bucket">Bucket S3 de destino.</param>
    /// <param name="urlMarketplace">URL do marketplace (opcional).</param>
    /// <param name="awsRegion">Região AWS (opcional; usa AWS_REGION ou a região padrão).</param>
    /// <returns>Planejamento de deploy.</returns>
    Task<PlanoDeploy> PlanejarAsync(string pasta, string ambiente, string bucket, string? urlMarketplace = null, string? awsRegion = null);
}
