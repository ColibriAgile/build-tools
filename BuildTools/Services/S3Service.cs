using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text;
using System.Text.Json;
using Amazon.S3;
using Amazon.S3.Model;
using BuildTools.Models;
using BuildTools.Serialization;

namespace BuildTools.Services;

/// <summary>
/// Implementação do serviço AWS S3.
/// </summary>
public sealed class S3Service : IS3Service, IDisposable
{
    private IAmazonS3? _s3Client;
    private Func<string, string, string, IAmazonS3>? _s3ClientFactory;

    /// <summary>
    /// Inicializa uma nova instância da classe <see cref="S3Service"/>.
    /// </summary>
    public S3Service()
        => _s3ClientFactory = null;

    /// <summary>
    /// Inicializa uma nova instância da classe <see cref="S3Service"/> para testes.
    /// </summary>
    /// <param name="s3ClientFactory">Factory para criar clientes S3.</param>
    internal S3Service(Func<string, string, string, IAmazonS3> s3ClientFactory)
        => _s3ClientFactory = s3ClientFactory;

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
            Console.WriteLine($"✅ Upload realizado com ACL público para: {chave}");
        }
        catch (AmazonS3Exception ex) when
        (
            ex.ErrorCode == "AccessDenied" ||
            ex.ErrorCode == "InvalidRequest" ||
            ex.Message.Contains("ACL") ||
            ex.Message.Contains("PublicAccessBlock")
        )
        {
            Console.WriteLine($"⚠️ ACL público rejeitado durante upload: {ex.ErrorCode} - {ex.Message}");
            aclFalhou = true;

            // Tentar upload sem ACL
            request.CannedACL = null;
            await _s3Client.PutObjectAsync(request).ConfigureAwait(false);
            Console.WriteLine($"📤 Upload realizado sem ACL para: {chave}");
        }

        // Verificar configurações do bucket que podem estar bloqueando acesso público
        await VerificarConfiguracoesBucketAsync(bucket);

        // Tentar múltiplas abordagens para configurar acesso público
        var sucessoAcesso = await TentarConfigurarAcessoPublicoAsync(bucket, chave, aclFalhou);

        if (!sucessoAcesso)
        {
            Console.WriteLine($"❌ AVISO: Arquivo enviado mas sem acesso público: {chave}");
            Console.WriteLine("💡 Verifique as configurações de 'Block Public Access' do bucket no AWS Console");
        }

        return $"https://{bucket}.s3.amazonaws.com/{chave}";
    }

    /// <summary>
    /// Verifica as configurações do bucket que podem estar bloqueando acesso público.
    /// </summary>
    /// <param name="bucket">Nome do bucket.</param>
    private async Task VerificarConfiguracoesBucketAsync(string bucket)
    {
        try
        {
            var request = new GetPublicAccessBlockRequest
            {
                BucketName = bucket
            };

            var response = await _s3Client!.GetPublicAccessBlockAsync(request).ConfigureAwait(false);
            var config = response.PublicAccessBlockConfiguration;

            if (config.BlockPublicAcls || config.IgnorePublicAcls ||
                config.BlockPublicPolicy || config.RestrictPublicBuckets)
            {
                Console.WriteLine($"⚠️ Bucket '{bucket}' tem configurações que bloqueiam acesso público:");

                if (config.BlockPublicAcls)
                    Console.WriteLine("   - BlockPublicAcls: true");

                if (config.IgnorePublicAcls)
                    Console.WriteLine("   - IgnorePublicAcls: true");

                if (config.BlockPublicPolicy)
                    Console.WriteLine("   - BlockPublicPolicy: true");

                if (config.RestrictPublicBuckets)
                    Console.WriteLine("   - RestrictPublicBuckets: true");
            }
        }
        catch (AmazonS3Exception ex)
        {
            Console.WriteLine($"ℹ️ Não foi possível verificar configurações do bucket: {ex.ErrorCode}");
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
    private async Task<bool> TentarConfigurarAclPublicoAsync(string bucket, string chave)
    {
        try
        {
            var aclRequest = new PutACLRequest
            {
                BucketName = bucket,
                Key = chave,
                CannedACL = S3CannedACL.PublicRead
            };

            await _s3Client!.PutACLAsync(aclRequest).ConfigureAwait(false);
            Console.WriteLine($"✅ ACL público configurado com sucesso para: {chave}");

            return true;
        }
        catch (AmazonS3Exception ex)
        {
            Console.WriteLine($"❌ Falha ao configurar ACL público: {ex.ErrorCode} - {ex.Message}");

            return false;
        }
    }

    /// <summary>
    /// Tenta configurar grants públicos específicos para um objeto.
    /// </summary>
    /// <param name="bucket">Nome do bucket.</param>
    /// <param name="chave">Chave do objeto.</param>
    /// <returns>True se conseguiu configurar grants públicos.</returns>
    private async Task<bool> TentarConfigurarGrantsPublicosAsync(string bucket, string chave)
    {
        try
        {
            // Primeiro obter ACL atual
            var getAclRequest = new GetACLRequest
            {
                BucketName = bucket,
                Key = chave
            };

            var currentAcl = await _s3Client!.GetACLAsync(getAclRequest).ConfigureAwait(false);

            // Adicionar grant para grupo público
            var publicGrant = new S3Grant
            {
                Grantee = new S3Grantee
                {
                    Type = GranteeType.Group,
                    URI = "http://acs.amazonaws.com/groups/global/AllUsers"
                },
                Permission = S3Permission.READ
            };

            // Verificar se o grant já existe
            var grantExists = currentAcl.Grants.Any(g =>
                g.Grantee?.Type == GranteeType.Group &&
                g.Grantee.URI == "http://acs.amazonaws.com/groups/global/AllUsers" &&
                g.Permission == S3Permission.READ);

            if (!grantExists)
            {
                currentAcl.Grants.Add(publicGrant);

                var putAclRequest = new PutACLRequest
                {
                    BucketName = bucket,
                    Key = chave,
                    AccessControlList = currentAcl
                };

                await _s3Client.PutACLAsync(putAclRequest).ConfigureAwait(false);
                Console.WriteLine($"✅ Grant público configurado com sucesso para: {chave}");

                return true;
            }
            else
            {
                Console.WriteLine($"ℹ️ Grant público já existe para: {chave}");

                return true;
            }
        }
        catch (AmazonS3Exception ex)
        {
            Console.WriteLine($"❌ Falha ao configurar grants públicos: {ex.ErrorCode} - {ex.Message}");

            return false;
        }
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
            httpClient.Timeout = TimeSpan.FromSeconds(10);

            var response = await httpClient.HeadAsync(url).ConfigureAwait(false);

            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine($"✅ Arquivo publicamente acessível: {url}");

                return true;
            }
            else
            {
                Console.WriteLine($"❌ Arquivo não está publicamente acessível: {url} (Status: {response.StatusCode})");

                return false;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Erro ao verificar acesso público para {chave}: {ex.Message}");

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

        metadata["info"] = base64Json;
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
