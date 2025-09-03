using BuildTools.Constants;
using BuildTools.Models;
using BuildTools.Serialization;
using System.Text.Json;
using System.IO.Abstractions;

namespace BuildTools.Services;

/// <summary>
/// Implementação do serviço de manipulação de manifestos de empacotamento.
/// </summary>
/// <param name="fileSystem">
/// Abstração do sistema de arquivos.
/// </param>
/// <inheritdoc cref="IManifestoService"/>
public sealed class ManifestoService(IFileSystem fileSystem) : IManifestoService
{
    /// <summary>
    /// Nome do arquivo de manifesto server.
    /// </summary>
    private const string MANIFESTO_SERVER = "manifesto.server";

    /// <summary>
    /// Nome do arquivo de manifesto local.
    /// </summary>
    private const string MANIFESTO_LOCAL = "manifesto.local";

    /// <inheritdoc />
    public Manifesto LerManifesto(string pasta)
    {
        var caminhos = new[]
        {
            Path.Combine(pasta, MANIFESTO_SERVER),
            Path.Combine(pasta, MANIFESTO_LOCAL)
        };

        foreach (var caminho in caminhos)
        {
            if (!fileSystem.File.Exists(caminho))
                continue;

            var json = fileSystem.File.ReadAllText(caminho);

            try
            {
                return JsonSerializer.Deserialize(json, BuildToolsJsonContext.Default.Manifesto) ?? throw new InvalidOperationException($"Manifesto inválido: {caminho}");
            }
            catch (JsonException ex) when (ex.Message.Contains("required properties"))
            {
                throw new InvalidOperationException($"O arquivo de manifesto '{caminho}' está incompleto. Propriedades obrigatórias estão faltando: {ex.Message}", ex);
            }
        }

        throw new FileNotFoundException("Nenhum manifesto encontrado na pasta.", string.Join(", ", caminhos));
    }

    /// <inheritdoc />
    public void SalvarManifesto(string pasta, Manifesto manifesto)
    {
        var caminho = Path.Combine(pasta, EmpacotadorConstantes.MANIFESTO);
        var json = JsonSerializer.Serialize(manifesto, BuildToolsJsonContext.Default.Manifesto);
        fileSystem.Directory.CreateDirectory(pasta);
        fileSystem.File.WriteAllText(caminho, json);
    }

    /// <inheritdoc />
    public async Task<ManifestoDeploy> LerManifestoDeployAsync(string pasta)
    {
        var caminhoManifesto = fileSystem.Path.Combine(pasta, "manifesto.dat");

        if (!fileSystem.File.Exists(caminhoManifesto))
            throw new FileNotFoundException($"Arquivo manifesto.dat não encontrado na pasta: {pasta}");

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

        if (dadosCompletos.TryGetValue("siglaEmpresa", out var empresaObj) && empresaObj is JsonElement empresaElement)
            manifesto.SiglaEmpresa = empresaElement.GetString();

        return manifesto;
    }
}
