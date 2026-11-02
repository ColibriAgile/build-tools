using System.IO.Abstractions;
using BuildTools.Models;
using BuildTools.Validation;

namespace BuildTools.Services;

/// <inheritdoc cref="IPlanejadorDeployService"/>
/// <remarks>
/// Usa as mesmas regras de localização, prefixo S3 e URL do <see cref="DeployService"/>. Recebe a própria instância de
/// <see cref="IS3Service"/> (registro transient), para não trocar o cliente S3 de um deploy em andamento.
/// </remarks>
/// <param name="fileSystem">Sistema de arquivos.</param>
/// <param name="s3Service">Serviço S3 usado só para consultar a existência de objetos.</param>
/// <param name="marketplaceService">Serviço do marketplace usado só para resolver a URL.</param>
/// <param name="variaveisAmbiente">Acesso às variáveis de ambiente.</param>
public sealed class PlanejadorDeployService
(
    IFileSystem fileSystem,
    IS3Service s3Service,
    IMarketplaceService marketplaceService,
    IVariaveisAmbiente variaveisAmbiente
) : IPlanejadorDeployService
{
    private readonly SemaphoreSlim _semaforoS3 = new(1, 1);

    /// <inheritdoc />
    public async Task<PlanoDeploy> PlanejarAsync(string pasta, string ambiente, string bucket, string? urlMarketplace = null, string? awsRegion = null)
    {
        AmbienteValidator.ValidarAmbiente(ambiente);

        var regiao = ObterPrimeiroPreenchido(awsRegion, variaveisAmbiente.Obter("AWS_REGION")) ?? DeployService.REGIAO_PADRAO;
        var urlMarketplaceFinal = marketplaceService.ObterUrlMarketplace(ambiente, urlMarketplace);
        var accessKey = variaveisAmbiente.Obter("AWS_ACCESS_KEY_ID");
        var secretKey = variaveisAmbiente.Obter("AWS_SECRET_ACCESS_KEY");
        var credenciais = !string.IsNullOrEmpty(accessKey) && !string.IsNullOrEmpty(secretKey);

        // Chamadas paralelas do planejador compartilham o cliente S3: a reserva impede que uma descarte o cliente da outra.
        using var reservaS3 = credenciais
            ? await ReservarS3Async(accessKey!, secretKey!, regiao).ConfigureAwait(false)
            : null;

        var pacotes = new List<PacotePlanejado>();

        foreach (var caminhoManifesto in LocalizadorPacotesDeploy.ListarManifestos(fileSystem, pasta))
        {
            var nomeManifesto = fileSystem.Path.GetFileName(caminhoManifesto);
            PacoteLocalizado pacote;

            try
            {
                pacote = await LocalizadorPacotesDeploy.LocalizarPacoteAsync(fileSystem, pasta, caminhoManifesto).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                pacotes.Add(new PacotePlanejado(nomeManifesto, null, null, false, null, false, null, null, null, ExistenciaS3.NaoVerificado, $"Erro ao processar manifesto: {ex.Message}"));

                continue;
            }

            var chaveS3 = $"{DeployService.ObterPrefixoS3(ambiente, pacote.Manifesto.Develop)}/{pacote.NomeArquivoCmpkg}";
            var (existencia, detalhe) = credenciais
                ? await ConsultarS3Async(bucket, chaveS3).ConfigureAwait(false)
                : (ExistenciaS3.NaoVerificado, (string?)null);

            pacotes.Add
            (
                new PacotePlanejado
                (
                    nomeManifesto,
                    pacote.Manifesto.Nome,
                    pacote.Manifesto.Versao,
                    pacote.Manifesto.Develop,
                    pacote.NomeArquivoCmpkg,
                    pacote.CmpkgEncontrado,
                    pacote.CmpkgEncontrado ? null : pacote.RenomearDe,
                    chaveS3,
                    S3Service.MontarUrlPublica(bucket, regiao, chaveS3),
                    existencia,
                    detalhe
                )
            );
        }

        return new PlanoDeploy(ambiente, bucket, regiao, urlMarketplaceFinal, credenciais, pacotes);
    }

    private async Task<IDisposable> ReservarS3Async(string accessKey, string secretKey, string regiao)
    {
        await _semaforoS3.WaitAsync().ConfigureAwait(false);

        try
        {
            s3Service.ConfigurarCredenciais(accessKey, secretKey, regiao);

            return new ReservaS3(_semaforoS3);
        }
        catch
        {
            _semaforoS3.Release();

            throw;
        }
    }

    private static string? ObterPrimeiroPreenchido(string? parametro, string? variavel)
        => !string.IsNullOrEmpty(parametro) ? parametro : string.IsNullOrEmpty(variavel) ? null : variavel;

    private async Task<(ExistenciaS3 Existencia, string? Detalhe)> ConsultarS3Async(string bucket, string chaveS3)
    {
        try
        {
            var existe = await s3Service.ArquivoExisteAsync(bucket, chaveS3).ConfigureAwait(false);

            return (existe ? ExistenciaS3.Existe : ExistenciaS3.NaoExiste, null);
        }
        catch (Exception ex)
        {
            return (ExistenciaS3.Erro, DeployService.DescreverErro(ex));
        }
    }

    private sealed class ReservaS3(SemaphoreSlim semaforo) : IDisposable
    {
        public void Dispose() => semaforo.Release();
    }
}
