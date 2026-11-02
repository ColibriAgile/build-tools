using System.IO.Abstractions;
using System.Text.Json;
using BuildTools.Models;
using BuildTools.Serialization;

namespace BuildTools.Services;

/// <summary>
/// Localiza os Pacotes de uma pasta de deploy a partir dos Manifestos expandidos (*.dat), sem alterar arquivos.
/// </summary>
public static class LocalizadorPacotesDeploy
{
    /// <summary>
    /// Lista os Manifestos expandidos (*.dat) de uma pasta de deploy.
    /// </summary>
    /// <param name="fileSystem">Sistema de arquivos.</param>
    /// <param name="pasta">Pasta de deploy.</param>
    /// <returns>Caminhos dos manifestos.</returns>
    /// <exception cref="DirectoryNotFoundException">A pasta não existe.</exception>
    public static string[] ListarManifestos(IFileSystem fileSystem, string pasta)
    {
        if (!fileSystem.Directory.Exists(pasta))
            throw new DirectoryNotFoundException($"Pasta não encontrada: {pasta}");

        return fileSystem.Directory.GetFiles(pasta, "*.dat");
    }

    /// <summary>
    /// Lê um Manifesto expandido e localiza o Pacote correspondente na pasta.
    /// </summary>
    /// <remarks>
    /// Quando o Pacote com o nome esperado não existe, o primeiro .cmpkg da pasta é indicado para renomeação.
    /// O localizador não renomeia; quem faz o deploy decide.
    /// </remarks>
    /// <param name="fileSystem">Sistema de arquivos.</param>
    /// <param name="pasta">Pasta de deploy.</param>
    /// <param name="caminhoManifesto">Caminho do Manifesto expandido.</param>
    /// <returns>Pacote localizado.</returns>
    /// <exception cref="InvalidOperationException">O manifesto não pôde ser lido.</exception>
    public static async Task<PacoteLocalizado> LocalizarPacoteAsync(IFileSystem fileSystem, string pasta, string caminhoManifesto)
    {
        var manifesto = await LerManifestoAsync(fileSystem, caminhoManifesto).ConfigureAwait(false);
        var nomeArquivoCmpkg = ManifestoGeradorService.CriarNomeArquivoCmpkg(manifesto.SiglaEmpresa, manifesto.Versao, manifesto.Nome, out var _);
        var caminhoCmpkg = Path.Combine(pasta, nomeArquivoCmpkg);

        if (fileSystem.File.Exists(caminhoCmpkg))
            return new PacoteLocalizado(caminhoManifesto, manifesto, nomeArquivoCmpkg, caminhoCmpkg, true, null);

        var outrosCmpkg = fileSystem.Directory.GetFiles(pasta, "*.cmpkg");

        return new PacoteLocalizado(caminhoManifesto, manifesto, nomeArquivoCmpkg, caminhoCmpkg, false, outrosCmpkg.FirstOrDefault());
    }

    private static async Task<ManifestoDeploy> LerManifestoAsync(IFileSystem fileSystem, string caminhoManifesto)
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
}

/// <summary>
/// Pacote localizado a partir de um Manifesto expandido.
/// </summary>
/// <param name="CaminhoManifesto">Caminho do Manifesto expandido.</param>
/// <param name="Manifesto">Dados do manifesto.</param>
/// <param name="NomeArquivoCmpkg">Nome esperado do Pacote.</param>
/// <param name="CaminhoCmpkg">Caminho esperado do Pacote.</param>
/// <param name="CmpkgEncontrado">Indica se o Pacote existe com o nome esperado.</param>
/// <param name="RenomearDe">
/// Pacote da pasta que o deploy renomeia para o nome esperado, quando o esperado não existe; <see langword="null"/> quando não há nenhum .cmpkg.
/// </param>
public sealed record PacoteLocalizado
(
    string CaminhoManifesto,
    ManifestoDeploy Manifesto,
    string NomeArquivoCmpkg,
    string CaminhoCmpkg,
    bool CmpkgEncontrado,
    string? RenomearDe
);
