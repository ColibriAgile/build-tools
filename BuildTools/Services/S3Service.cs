using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text;
using System.Text.Json;
using Amazon.S3;
using Amazon.S3.Model;
using BuildTools.Models;
using BuildTools.Serialization;
using Spectre.Console;

namespace BuildTools.Services;

/// <summary>
/// Implementação do serviço AWS S3.
/// </summary>
public sealed class S3Service : IS3Service, IDisposable
{
    private IAmazonS3? _s3Client;
    private Func<string, string, string, IAmazonS3>? _s3ClientFactory;
    private readonly IAnsiConsole _console;

    /// <summary>
    /// Inicializa uma nova instância da classe <see cref="S3Service"/>.
    /// </summary>
    /// <param name="console">Console para saída de informações.</param>
    public S3Service(IAnsiConsole console)
    {
        _console = console;
        _s3ClientFactory = null;
    }

    /// <summary>
    /// Inicializa uma nova instância da classe <see cref="S3Service"/> para testes.
    /// </summary>
    /// <param name="console">Console para saída de informações.</param>
    /// <param name="s3ClientFactory">Factory para criar clientes S3.</param>
    internal S3Service(IAnsiConsole console, Func<string, string, string, IAmazonS3> s3ClientFactory)
    {
        _console = console;
        _s3ClientFactory = s3ClientFactory;
    }

    /// <summary>
    /// Configura as credenciais AWS.
    /// </summary>
    /// <param name="accessKey">AWS Access Key.</param>
    /// <param name="secretKey">AWS Secret Key.</param>
    /// <param name="region">AWS Region.</param>
    public void ConfigurarCredenciais(string accessKey, string secretKey, string region)
    {
        _s3Client?.Dispose();
        _s3ClientFactory ??= CreateS3;
        _s3Client = _s3ClientFactory(accessKey, secretKey, region);
    }

    [ExcludeFromCodeCoverage]
    private static AmazonS3Client CreateS3(string accessKey, string secretKey, string region)
    {
        var config = new AmazonS3Config
        {
            RegionEndpoint = Amazon.RegionEndpoint.GetBySystemName(region)
        };

        return new AmazonS3Client(accessKey, secretKey, config);
    }

    /// <summary>
    /// Verifica se um arquivo já existe no S3.
    /// </summary>
    /// <param name="bucket">Nome do bucket.</param>
    /// <param name="chave">Chave do objeto no S3.</param>
    /// <returns>True se o arquivo existir, false caso contrário.</returns>
    public async Task<bool> ArquivoExisteAsync(string bucket, string chave)
    {
        if (_s3Client == null)
            throw new InvalidOperationException("Credenciais AWS não configuradas. Chame ConfigurarCredenciais primeiro.");

        ArgumentNullException.ThrowIfNull(bucket);

        ArgumentNullException.ThrowIfNull(chave);

        if (string.IsNullOrEmpty(bucket))
            throw new ArgumentException("Bucket não pode ser vazio", nameof(bucket));

        if (string.IsNullOrEmpty(chave))
            throw new ArgumentException("Chave não pode ser vazia", nameof(chave));

        try
        {
            await _s3Client.GetObjectMetadataAsync(bucket, chave).ConfigureAwait(false);

            return true;
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    /// <summary>
    /// Faz upload de um arquivo para o S3.
    /// </summary>
    /// <param name="bucket">Nome do bucket.</param>
    /// <param name="chave">Chave do objeto no S3.</param>
    /// <param name="caminhoArquivo">Caminho local do arquivo.</param>
    /// <param name="manifesto">Dados do manifesto para metadados.</param>
    /// <returns>URL do arquivo no S3.</returns>
    public async Task<string> FazerUploadAsync(string bucket, string chave, string caminhoArquivo, ManifestoDeploy manifesto)
    {
        if (_s3Client == null)
            throw new InvalidOperationException("Credenciais AWS não configuradas. Chame ConfigurarCredenciais primeiro.");

        ArgumentNullException.ThrowIfNull(manifesto);

        if (string.IsNullOrEmpty(bucket))
            throw new ArgumentException("Bucket não pode ser vazio", nameof(bucket));

        if (string.IsNullOrEmpty(chave))
            throw new ArgumentException("Chave não pode ser vazia", nameof(chave));

        if (string.IsNullOrEmpty(caminhoArquivo))
            throw new ArgumentException("Caminho do arquivo não pode ser vazio", nameof(caminhoArquivo));

        var metadata = CriarMetadata(manifesto);

        // Primeiro tentar com ACL público
        var request = new PutObjectRequest
        {
            BucketName = bucket,
            Key = chave,
            FilePath = caminhoArquivo,
            ContentType = "application/zip",
            CannedACL = S3CannedACL.PublicRead
        };

        foreach (var kvp in metadata)
            request.Metadata.Add(kvp.Key, kvp.Value);

        bool aclFalhou = false;

        try
        {
            await _s3Client.PutObjectAsync(request).ConfigureAwait(false);
            _console.MarkupLineInterpolated($"[green]Upload realizado para: {chave}[/]");
        }
        catch (AmazonS3Exception ex) when
        (
            ex.ErrorCode == "AccessDenied" ||
            ex.ErrorCode == "InvalidRequest" ||
            ex.Message.Contains("ACL") ||
            ex.Message.Contains("PublicAccessBlock")
        )
        {
            aclFalhou = true;

            // Tentar upload sem ACL
            request.CannedACL = null;
            await _s3Client.PutObjectAsync(request).ConfigureAwait(false);
            _console.MarkupLineInterpolated($"[green]Upload realizado para: {bucket}/{chave}[/]");
        }

        // Tentar múltiplas abordagens para configurar acesso público
        var sucessoAcesso = await TentarConfigurarAcessoPublicoAsync(bucket, chave, aclFalhou);

        if (!sucessoAcesso)
        {
            _console.MarkupLine("[yellow] Arquivo enviado mas acesso público pode estar restrito[/]");
        }

        return $"https://{bucket}.s3.amazonaws.com/{chave}";
    }

    /// <summary>
    /// Verifica as configurações do bucket que podem estar bloqueando acesso público.
    /// </summary>
    /// <param name="bucket">Nome do bucket.</param>
    private async Task<bool> VerificarConfiguracoesBucketAsync(string bucket)
    {
        if (_s3Client == null)
            return false;

        try
        {
            var request = new GetPublicAccessBlockRequest
            {
                BucketName = bucket
            };

            var response = await _s3Client.GetPublicAccessBlockAsync(request).ConfigureAwait(false);
            
            if (response?.PublicAccessBlockConfiguration == null)
                return false;
            
            var config = response.PublicAccessBlockConfiguration;

            return config.BlockPublicAcls == true || config.IgnorePublicAcls == true ||
                   config.BlockPublicPolicy == true || config.RestrictPublicBuckets == true;
        }
        catch (AmazonS3Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Tenta configurar acesso público usando múltiplas abordagens.
    /// </summary>
    /// <param name="bucket">Nome do bucket.</param>
    /// <param name="chave">Chave do objeto.</param>
    /// <param name="aclJaFalhou">Se a tentativa de ACL durante upload já falhou.</param>
    /// <returns>True se conseguiu configurar acesso público.</returns>
    private async Task<bool> TentarConfigurarAcessoPublicoAsync(string bucket, string chave, bool aclJaFalhou)
    {
        // Se ACL já falhou no upload, não tentar novamente
        if (!aclJaFalhou)
        {
            var sucessoAcl = await TentarConfigurarAclPublicoAsync(bucket, chave);

            if (sucessoAcl)
                return true;
        }

        // Tentar com grants específicos
        var sucessoGrants = await TentarConfigurarGrantsPublicosAsync(bucket, chave);

        if (sucessoGrants)
            return true;

        // Verificar se o arquivo é acessível (talvez por política de bucket)
        var acessivel = await VerificarAcessoPublicoAsync(bucket, chave);

        return acessivel;
    }

    /// <summary>
    /// Tenta configurar ACL público para um objeto específico.
    /// </summary>
    /// <param name="bucket">Nome do bucket.</param>
    /// <param name="chave">Chave do objeto.</param>
    /// <returns>True se conseguiu configurar ACL público.</returns>
    private Task<bool> TentarConfigurarAclPublicoAsync(string bucket, string chave)
    {
        // Por questões de segurança do bucket, ACL público deve ser configurado manualmente
        return Task.FromResult(false);
    }

    /// <summary>
    /// Tenta configurar grants públicos específicos para um objeto.
    /// </summary>
    /// <param name="bucket">Nome do bucket.</param>
    /// <param name="chave">Chave do objeto.</param>
    /// <returns>True se conseguiu configurar grants públicos.</returns>
    private Task<bool> TentarConfigurarGrantsPublicosAsync(string bucket, string chave)
    {
        // Simplificado - delegar para verificação de acesso direto
        return Task.FromResult(false);
    }

    /// <summary>
    /// Verifica se o arquivo está acessível publicamente.
    /// </summary>
    /// <param name="bucket">Nome do bucket.</param>
    /// <param name="chave">Chave do objeto.</param>
    /// <returns>True se o arquivo está acessível publicamente.</returns>
    private async Task<bool> VerificarAcessoPublicoAsync(string bucket, string chave)
    {
        try
        {
            var url = $"https://{bucket}.s3.amazonaws.com/{chave}";

            using var httpClient = new HttpClient();
            httpClient.Timeout = TimeSpan.FromSeconds(5);

            using var request = new HttpRequestMessage(HttpMethod.Head, url);
            var response = await httpClient.SendAsync(request).ConfigureAwait(false);

            if (response.IsSuccessStatusCode)
            {
                _console.MarkupLineInterpolated($"[green]Arquivo publicamente acessível: {url}[/]");

                return true;
            }

            return false;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Cria os metadados do S3 baseados no manifesto.
    /// </summary>
    /// <param name="manifesto">Dados do manifesto.</param>
    /// <returns>Dicionário com metadados para o S3.</returns>
    private static Dictionary<string, string> CriarMetadata(ManifestoDeploy manifesto)
    {
        var metadata = new Dictionary<string, string>();

        // Criar objeto InfoPacote similar ao Java
        var infoPacote = new InfoPacote
        {
            Nome = manifesto.Nome,
            Versao = manifesto.Versao,
            Manifesto = manifesto.DadosCompletos
        };

        // Serializar para JSON
        var json = JsonSerializer.Serialize(infoPacote, BuildToolsJsonContext.Default.InfoPacote);

        // Converter para Base64
        var jsonBytes = Encoding.UTF8.GetBytes(json);
        var base64Json = Convert.ToBase64String(jsonBytes);

        // Limite de 2KB para metadados S3
        const int LIMITE_INFO = 2048;
        if (base64Json.Length <= LIMITE_INFO)
        {
            metadata["info"] = base64Json;
        }
        else
        {
            // Adiciona log de erro se exceder limite
            Console.WriteLine($"[WARN] Metadado 'info' excede o limite de {LIMITE_INFO} bytes e será omitido.");
        }
        metadata["nome"] = manifesto.Nome;
        metadata["versao"] = manifesto.Versao;

        if (!string.IsNullOrEmpty(manifesto.SiglaEmpresa))
            metadata["empresa"] = manifesto.SiglaEmpresa;

        return metadata;
    }

    /// <summary>
    /// Libera os recursos utilizados pelo cliente S3.
    /// </summary>
    public void Dispose()
    {
        _s3Client?.Dispose();
        _s3Client = null;
    }
}
