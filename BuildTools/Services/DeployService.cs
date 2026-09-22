using System.IO.Abstractions;
using System.Text.Json;
using Amazon.S3;
using BuildTools.Models;
using BuildTools.Serialization;
using BuildTools.Validation;
using Spectre.Console;

namespace BuildTools.Services;

/// <summary>
/// Implementação do serviço de deploy.
/// </summary>
/// <remarks>
/// Inicializa uma nova instância da classe <see cref="DeployService"/>.
/// </remarks>
/// <param name="fileSystem">Sistema de arquivos para operações de I/O.</param>
/// <param name="s3Service">Serviço AWS S3 para uploads.</param>
/// <param name="marketplaceService">Serviço de notificação do marketplace.</param>
/// <param name="console">Console para saída de informações.</param>
public sealed class DeployService
(
    IFileSystem fileSystem,
    IS3Service s3Service,
    IMarketplaceService marketplaceService,
    IAnsiConsole console
) : IDeployService
{
    private const string PREFIX_PRODUCAO = "packages";
    private const string PREFIX_DESENVOLVIMENTO = "packages-dev";
    private const string PREFIX_STAGE = "packages-stage";
    private const string REGIAO_PADRAO = "us-east-2";

    /// <summary>
    /// Executa o deploy de pacotes para AWS S3 e notifica o marketplace.
    /// </summary>
    /// <param name="pasta">Pasta contendo os arquivos .dat e .cmpkg.</param>
    /// <param name="ambiente">Ambiente de deploy (desenvolvimento, producao, stage).</param>
    /// <param name="bucketName">
    /// O nome do bucket S3 para upload.
    /// </param>
    /// <param name="urlMarketplace">URL do marketplace (opcional).</param>
    /// <param name="simulado">Indica se é uma execução simulada.</param>
    /// <param name="forcar">Força o upload mesmo se o arquivo já existir.</param>
    /// <param name="awsAccessKey">AWS Access Key (opcional, usa variável de ambiente se não informado).</param>
    /// <param name="awsSecretKey">AWS Secret Key (opcional, usa variável de ambiente se não informado).</param>
    /// <param name="awsRegion">AWS Region (opcional, usa variável de ambiente se não informado).</param>
    /// <returns>Resultado do deploy com detalhes dos arquivos processados.</returns>
    public async Task<DeployResultado> ExecutarDeployAsync
    (
        string pasta,
        string ambiente,
        string bucketName,
        string? urlMarketplace = null,
        bool simulado = false,
        bool forcar = false,
        string? awsAccessKey = null,
        string? awsSecretKey = null,
        string? awsRegion = null
    )
    {
        var inicioExecucao = DateTime.UtcNow;
        AmbienteValidator.ValidarAmbiente(ambiente);

        var credenciais = ObterCredenciaisAws(awsAccessKey, awsSecretKey, awsRegion);
        var urlMarketplaceFinal = marketplaceService.ObterUrlMarketplace(ambiente, urlMarketplace);

        if (!simulado)
        {
            s3Service.ConfigurarCredenciais(credenciais.AccessKey, credenciais.SecretKey, credenciais.Region);
        }

        var resultado = new DeployResultado
        {
            Ambiente = ambiente,
            Bucket = bucketName,
            Regiao = credenciais.Region,
            UrlMarketplace = urlMarketplaceFinal,
            Simulado = simulado
        };

        ExibirConfiguracaoDeploy(ambiente, bucketName, urlMarketplaceFinal, credenciais);

        var arquivos = await EncontrarArquivosParaDeployAsync(pasta).ConfigureAwait(false);

        foreach (var arquivo in arquivos)
        {
            await ProcessarArquivoAsync(arquivo, ambiente, bucketName, urlMarketplaceFinal, simulado, forcar, credenciais.Region, resultado)
                .ConfigureAwait(false);
        }

        resultado.TempoExecucao = DateTime.UtcNow - inicioExecucao;

        return resultado;
    }

    /// <summary>
    /// Obtém as credenciais AWS priorizando parâmetros sobre variáveis de ambiente.
    /// </summary>
    /// <param name="awsAccessKey">AWS Access Key fornecida como parâmetro.</param>
    /// <param name="awsSecretKey">AWS Secret Key fornecida como parâmetro.</param>
    /// <param name="awsRegion">AWS Region fornecida como parâmetro.</param>
    /// <returns>Credenciais AWS configuradas.</returns>
    private static CredenciaisAws ObterCredenciaisAws
    (
        string? awsAccessKey,
        string? awsSecretKey,
        string? awsRegion
    )
    {
        var (accessKey, origemAccessKey) = ObterValorComOrigem(awsAccessKey, "--aws-access-key", "AWS_ACCESS_KEY_ID");

        if (accessKey is null)
            throw new InvalidOperationException("AWS Access Key não informada. Configure via parâmetro --aws-access-key ou variável AWS_ACCESS_KEY_ID");

        var (secretKey, origemSecretKey) = ObterValorComOrigem(awsSecretKey, "--aws-secret-key", "AWS_SECRET_ACCESS_KEY");

        if (secretKey is null)
            throw new InvalidOperationException("AWS Secret Key não informada. Configure via parâmetro --aws-secret-key ou variável AWS_SECRET_ACCESS_KEY");

        var (region, origemRegion) = ObterValorComOrigem(awsRegion, "--aws-region", "AWS_REGION");

        return new CredenciaisAws
        (
            accessKey,
            origemAccessKey,
            secretKey,
            origemSecretKey,
            region ?? REGIAO_PADRAO,
            region is null ? "padrão" : origemRegion
        );
    }

    /// <summary>
    /// Obtém um valor priorizando o parâmetro sobre a variável de ambiente e informa de onde ele veio.
    /// </summary>
    private static (string? Valor, string Origem) ObterValorComOrigem(string? parametro, string nomeParametro, string variavelAmbiente)
    {
        if (parametro is not null)
            return (parametro, $"parâmetro {nomeParametro}");

        var valorAmbiente = Environment.GetEnvironmentVariable(variavelAmbiente);

        return valorAmbiente is null
            ? (null, string.Empty)
            : (valorAmbiente, $"variável {variavelAmbiente}");
    }

    /// <summary>
    /// Exibe os dados de destino do deploy para diagnóstico, sem expor segredos.
    /// </summary>
    private void ExibirConfiguracaoDeploy(string ambiente, string bucketName, string urlMarketplace, CredenciaisAws credenciais)
    {
        console.MarkupLineInterpolated($"[blue][[INFO]] Ambiente: {ambiente}[/]");
        console.MarkupLineInterpolated($"[blue][[INFO]] Bucket S3: {bucketName}[/]");
        console.MarkupLineInterpolated($"[blue][[INFO]] Região AWS: {credenciais.Region} (origem: {credenciais.OrigemRegion})[/]");
        console.MarkupLineInterpolated($"[blue][[INFO]] Endpoint S3: {S3Service.MontarUrlPublica(bucketName, credenciais.Region, string.Empty)}[/]");
        console.MarkupLineInterpolated($"[blue][[INFO]] AWS Access Key: {MascararSegredo(credenciais.AccessKey)} (origem: {credenciais.OrigemAccessKey})[/]");
        console.MarkupLineInterpolated($"[blue][[INFO]] AWS Secret Key: {MascararSegredo(credenciais.SecretKey, 0)} (origem: {credenciais.OrigemSecretKey})[/]");
        console.MarkupLineInterpolated($"[blue][[INFO]] URL Marketplace: {urlMarketplace}[/]");
    }

    /// <summary>
    /// Mascara um segredo mantendo visíveis apenas as pontas.
    /// </summary>
    /// <param name="valor">Valor a ser mascarado.</param>
    /// <param name="visiveis">Quantidade de caracteres visíveis em cada ponta.</param>
    /// <returns>Valor mascarado seguido do tamanho original.</returns>
    internal static string MascararSegredo(string valor, int visiveis = 4)
        => visiveis == 0 || valor.Length <= visiveis * 3
            ? $"**** ({valor.Length} caracteres)"
            : $"{valor[..visiveis]}****{valor[^visiveis..]} ({valor.Length} caracteres)";

    /// <summary>
    /// Monta uma mensagem de erro detalhada, incluindo os dados retornados pela AWS.
    /// </summary>
    /// <param name="ex">Exceção capturada.</param>
    /// <returns>Mensagem com os detalhes disponíveis.</returns>
    internal static string DescreverErro(Exception ex)
    {
        if (ex is not AmazonS3Exception s3Ex)
            return $"{ex.GetType().Name}: {ex.Message}";

        var mensagem = string.IsNullOrWhiteSpace(s3Ex.Message) ? "(sem mensagem)" : s3Ex.Message;

        return $"{mensagem} [HTTP {(int)s3Ex.StatusCode} {s3Ex.StatusCode} | ErrorCode: {s3Ex.ErrorCode ?? "-"} | "
            + $"ErrorType: {s3Ex.ErrorType} | RequestId: {s3Ex.RequestId ?? "-"} | AmazonId2: {s3Ex.AmazonId2 ?? "-"}]";
    }

    private sealed record CredenciaisAws
    (
        string AccessKey,
        string OrigemAccessKey,
        string SecretKey,
        string OrigemSecretKey,
        string Region,
        string OrigemRegion
    );

    /// <summary>
    /// Encontra todos os arquivos .dat e .cmpkg na pasta para deploy.
    /// </summary>
    /// <param name="pasta">Pasta para buscar os arquivos.</param>
    /// <returns>Lista de arquivos encontrados para deploy.</returns>
    private async Task<List<DeployArquivo>> EncontrarArquivosParaDeployAsync(string pasta)
    {
        var arquivos = new List<DeployArquivo>();

        if (!fileSystem.Directory.Exists(pasta))
            throw new DirectoryNotFoundException($"Pasta não encontrada: {pasta}");

        var arquivosManifesto = fileSystem.Directory.GetFiles(pasta, "*.dat");

        foreach (var manifestoPath in arquivosManifesto)
        {
            try
            {
                var manifesto = await LerManifestoAsync(manifestoPath).ConfigureAwait(false);
                var nomeArquivoCmpkg = CriarNomeArquivoCmpkg(manifesto);
                var caminhoArquivoCmpkg = Path.Combine(pasta, nomeArquivoCmpkg);
                console.MarkupLineInterpolated($"[blue][[INFO]] Procurando arquivo: {nomeArquivoCmpkg}[/]");

                if (!fileSystem.File.Exists(caminhoArquivoCmpkg))
                {
                    console.MarkupLineInterpolated($"[yellow][[WARN]] Arquivo .cmpkg não encontrado: \"{caminhoArquivoCmpkg}\"[/]");

                    // Procurar por qualquer arquivo .cmpkg na pasta
                    var arquivosCmpkg = fileSystem.Directory.GetFiles(pasta, "*.cmpkg");

                    if (arquivosCmpkg.Length == 0)
                    {
                        console.MarkupLineInterpolated($"[yellow][[WARN]] Arquivo .cmpkg não encontrado para manifesto {fileSystem.Path.GetFileName(manifestoPath)}[/]");

                        continue;
                    }

                    var nomeArquivoEncontrado = fileSystem.Path.GetFileName(arquivosCmpkg[0]);
                    console.MarkupLineInterpolated($"[blue][[INFO]] Renomeando arquivo {nomeArquivoEncontrado} para {nomeArquivoCmpkg}[/]");
                    fileSystem.File.Move(arquivosCmpkg[0], caminhoArquivoCmpkg, true);
                }

                var arquivo = new DeployArquivo
                {
                    CaminhoArquivo = caminhoArquivoCmpkg,
                    NomeArquivoS3 = nomeArquivoCmpkg,
                    Manifesto = manifesto
                };

                arquivos.Add(arquivo);
            }
            catch (Exception ex)
            {
                console.MarkupLineInterpolated($"[red][[ERROR]] Erro ao processar manifesto {fileSystem.Path.GetFileName(manifestoPath)}: {ex.Message}[/]");
            }
        }

        return arquivos;
    }

    /// <summary>
    /// Lê e deserializa um arquivo de manifesto.
    /// </summary>
    /// <param name="caminhoManifesto">Caminho para o arquivo de manifesto.</param>
    /// <returns>Dados do manifesto.</returns>
    private async Task<ManifestoDeploy> LerManifestoAsync(string caminhoManifesto)
    {
        var json = await fileSystem.File.ReadAllTextAsync(caminhoManifesto).ConfigureAwait(false);

        var dadosCompletos = JsonSerializer.Deserialize(json, BuildToolsJsonContext.Default.DictionaryStringObject)
            ?? throw new InvalidOperationException($"Não foi possível deserializar o manifesto: {caminhoManifesto}");

        var manifesto = new ManifestoDeploy
        {
            DadosCompletos = dadosCompletos
        };

        if (dadosCompletos.TryGetValue("nome", out var nomeObj) && nomeObj is JsonElement nomeElement)
            manifesto.Nome = nomeElement.GetString() ?? string.Empty;

        if (dadosCompletos.TryGetValue("versao", out var versaoObj) && versaoObj is JsonElement versaoElement)
            manifesto.Versao = versaoElement.GetString() ?? string.Empty;

        if (dadosCompletos.TryGetValue("develop", out var developObj) && developObj is JsonElement developElement)
            manifesto.Develop = developElement.GetBoolean();

        if (dadosCompletos.TryGetValue("sigla_empresa", out var empresaObj) && empresaObj is JsonElement empresaElement)
            manifesto.SiglaEmpresa = empresaElement.GetString();

        return manifesto;
    }

    /// <summary>
    /// Cria o nome do arquivo .cmpkg baseado no manifesto.
    /// </summary>
    /// <param name="manifesto">Dados do manifesto.</param>
    /// <returns>Nome do arquivo .cmpkg.</returns>
    private static string CriarNomeArquivoCmpkg(ManifestoDeploy manifesto)
        => ManifestoGeradorService.CriarNomeArquivoCmpkg(manifesto.SiglaEmpresa, manifesto.Versao, manifesto.Nome, out var _);

    /// <summary>
    /// Processa um arquivo individual para deploy.
    /// </summary>
    /// <param name="arquivo">Arquivo a ser processado.</param>
    /// <param name="ambiente">Ambiente de deploy.</param>
    /// <param name="bucketName">
    /// O nome do bucket S3 para upload.
    /// </param>
    /// <param name="urlMarketplace">URL do marketplace.</param>
    /// <param name="simulado">Indica se é uma execução simulada.</param>
    /// <param name="forcar">Força o upload mesmo se o arquivo já existir.</param>
    /// <param name="regiao">Região AWS do bucket.</param>
    /// <param name="resultado">Resultado do deploy para atualizar.</param>
    private async Task ProcessarArquivoAsync
    (
        DeployArquivo arquivo,
        string ambiente,
        string bucketName,
        string urlMarketplace,
        bool simulado,
        bool forcar,
        string regiao,
        DeployResultado resultado
    )
    {
        var etapa = "preparação";
        var chaveS3 = string.Empty;

        try
        {
            var prefixo = ObterPrefixoS3(ambiente, arquivo.Manifesto!.Develop);
            chaveS3 = $"{prefixo}/{arquivo.NomeArquivoS3}";

            console.MarkupLineInterpolated($"[blue][[INFO]] Pacote {arquivo.Manifesto.Nome} v{arquivo.Manifesto.Versao} (develop: {arquivo.Manifesto.Develop})[/]");
            console.MarkupLineInterpolated($"[blue][[INFO]]   Arquivo local: {arquivo.CaminhoArquivo}[/]");
            console.MarkupLineInterpolated($"[blue][[INFO]]   Destino: s3://{bucketName}/{chaveS3}[/]");
            console.MarkupLineInterpolated($"[blue][[INFO]]   URL: {S3Service.MontarUrlPublica(bucketName, regiao, chaveS3)}[/]");

            if (!simulado && !forcar)
            {
                etapa = "verificação de existência no S3";
                var arquivoExiste = await s3Service.ArquivoExisteAsync(bucketName, chaveS3).ConfigureAwait(false);

                if (arquivoExiste)
                {
                    arquivo.MensagemErro = "Arquivo já existe no S3";
                    console.MarkupLineInterpolated($"[yellow][[WARN]] Arquivo já existe em s3://{bucketName}/{chaveS3}. Use --forcar para sobrescrever.[/]");
                    resultado.ArquivosIgnorados.Add(arquivo);

                    return;
                }
            }

            if (!simulado)
            {
                etapa = "upload para o S3";
                arquivo.UrlS3 = await s3Service.FazerUploadAsync(bucketName, chaveS3, arquivo.CaminhoArquivo, arquivo.Manifesto!)
                    .ConfigureAwait(false);

                etapa = "notificação do marketplace";

                var notificacaoSucesso = await marketplaceService.NotificarPacoteAsync(urlMarketplace, arquivo.Manifesto!)
                    .ConfigureAwait(false);

                if (!notificacaoSucesso)
                {
                    arquivo.MensagemErro = "Falha ao notificar o marketplace";
                    console.MarkupLineInterpolated($"[yellow][[WARN]] Falha ao notificar o marketplace para {arquivo.NomeArquivoS3}[/]");
                    resultado.ArquivosFalharam.Add(arquivo);
                    return;
                }
            }
            else
            {
                arquivo.UrlS3 = S3Service.MontarUrlPublica(bucketName, regiao, chaveS3);
            }

            resultado.ArquivosEnviados.Add(arquivo);
        }
        catch (Exception ex)
        {
            var detalhes = DescreverErro(ex);
            arquivo.MensagemErro = $"Falha na etapa '{etapa}': {detalhes}";
            console.MarkupLineInterpolated($"[red][[ERROR]] Falha na etapa '{etapa}' de {arquivo.NomeArquivoS3}[/]");
            console.MarkupLineInterpolated($"[red][[ERROR]]   Bucket: {bucketName} | Região: {regiao} | Chave: {chaveS3}[/]");
            console.MarkupLineInterpolated($"[red][[ERROR]]   {detalhes}[/]");

            if (ex.InnerException is not null)
                console.MarkupLineInterpolated($"[red][[ERROR]]   Causa: {ex.InnerException.GetType().Name}: {ex.InnerException.Message}[/]");

            resultado.ArquivosFalharam.Add(arquivo);
        }
    }

    /// <summary>
    /// Obtém o prefixo S3 baseado no ambiente e flag de desenvolvimento.
    /// </summary>
    /// <param name="ambiente">Ambiente de deploy.</param>
    /// <param name="develop">Indica se é versão de desenvolvimento.</param>
    /// <returns>Prefixo para usar no S3.</returns>
    private static string ObterPrefixoS3(string ambiente, bool develop)
    {
        if (develop)
            return PREFIX_DESENVOLVIMENTO;

        var isStage = string.Equals(Environment.GetEnvironmentVariable("STAGE"), "true", StringComparison.OrdinalIgnoreCase);

        return isStage || string.Equals(ambiente, "stage", StringComparison.OrdinalIgnoreCase)
            ? PREFIX_STAGE
            : ambiente.ToLowerInvariant() switch
        {
            "producao" => PREFIX_PRODUCAO,
            var _ => PREFIX_DESENVOLVIMENTO
        };
    }
}
