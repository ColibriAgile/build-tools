using BuildTools.Models;
using BuildTools.Serialization;
using System.IO.Abstractions;
using System.Text.Json;

namespace BuildTools.Services;

/// <summary>
/// Implementação do serviço de processamento de versões base de schemas de banco de dados.
/// </summary>
/// <param name="fileSystem">Abstração do sistema de arquivos.</param>
/// <inheritdoc cref="IVersaoBaseService"/>
public sealed class VersaoBaseService(IFileSystem fileSystem) : IVersaoBaseService
{
    /// <inheritdoc />
    public VersaoBaseConfig? ObterVersaoDbScripts(string arquivoJson)
    {
        if (!fileSystem.File.Exists(arquivoJson))
            throw new FileNotFoundException($"Arquivo JSON não encontrado: {arquivoJson}");

        var json = fileSystem.File.ReadAllText(arquivoJson);

        VersaoBaseConfig config;
        try
        {
            config = JsonSerializer.Deserialize(json, BuildToolsJsonContext.Default.VersaoBaseConfig) ?? throw new InvalidOperationException($"Não foi possível deserializar o arquivo: {arquivoJson}");

            if (config.Pastas is null || config.PastaScripts is null)
                return null;
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"Não foi possível deserializar o arquivo: {arquivoJson}", ex);
        }

        var schema = config.Schema;

        // Processa as pastas em ordem reversa (versão maior primeiro)
        var pastasValidas = config.Pastas
            .Select(pasta => new { Nome = pasta, Valida = ValidarFormatoPasta(pasta, out var major, out var minor), Major = major, Minor = minor })
            .Where(p => p.Valida)
            .OrderByDescending(p => p.Major)
            .ThenByDescending(p => p.Minor);

        foreach (var pastaInfo in pastasValidas)
        {
            var pastaCompleta = fileSystem.Path.Combine(config.PastaScripts, pastaInfo.Nome);

            if (!fileSystem.Directory.Exists(pastaCompleta))
                continue;

            var arquivosSql = ObterArquivosSqlValidos(pastaCompleta);

            if (arquivosSql.Length == 0)
                continue;

            var arquivo = arquivosSql[0];
            var versao = $"{pastaInfo.Major:D2}.{pastaInfo.Minor:D2}.{arquivo[..2]}.{arquivo[2..4]}";

            return new VersaoBaseConfig
            {
                Schema = schema,
                Versao = versao
            };
        }

        return null;
    }

    /// <inheritdoc />
    public List<VersaoBaseConfig> ProcessarVersoesBaseManifesto(Manifesto manifesto, string pastaBase)
    {
        var resultados = new List<VersaoBaseConfig>();

        if (manifesto.VersoesBase == null)
            return resultados;

        foreach (var config in manifesto.VersoesBase)
        {
            try
            {
                // Cria um arquivo JSON temporário com a configuração
                var arquivoTemp = fileSystem.Path.Combine(pastaBase, $"temp_{config.Schema}.json");
                var jsonConfig = JsonSerializer.Serialize(config, BuildToolsJsonContext.Default.VersaoBaseConfig);
                fileSystem.File.WriteAllText(arquivoTemp, jsonConfig);

                try
                {
                    var resultado = ObterVersaoDbScripts(arquivoTemp);

                    if (resultado != null)
                        resultados.Add(resultado);
                }
                finally
                {
                    if (fileSystem.File.Exists(arquivoTemp))
                        fileSystem.File.Delete(arquivoTemp);
                }
            }
            catch (Exception)
            {
                // Ignora configurações inválidas e continua processando as outras
                continue;
            }
        }

        return resultados;
    }

    /// <summary>
    /// Valida se uma pasta está no formato N.N e extrai os valores major e minor.
    /// </summary>
    /// <param name="pasta">Nome da pasta.</param>
    /// <param name="major">Valor major extraído.</param>
    /// <param name="minor">Valor minor extraído.</param>
    /// <returns>True se a pasta é válida, false caso contrário.</returns>
    private static bool ValidarFormatoPasta(string pasta, out int major, out int minor)
    {
        major = 0;
        minor = 0;

        try
        {
            var segmentos = pasta.Split('.');

            if (segmentos.Length > 2)
                return false;

            if (!segmentos.All(s => s.All(char.IsDigit)))
                return false;

            major = int.Parse(segmentos[0]);
            minor = segmentos.Length == 1 ? 0 : int.Parse(segmentos[1]);

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Obtém arquivos SQL válidos de uma pasta, ordenados em ordem decrescente.
    /// </summary>
    /// <param name="pastaCompleta">Caminho completo da pasta.</param>
    /// <returns>Array de nomes de arquivos válidos.</returns>
    private string[] ObterArquivosSqlValidos(string pastaCompleta)
    {
        return fileSystem.Directory.GetFiles(pastaCompleta, "*.sql")
            .Select(fileSystem.Path.GetFileName)
            .Where(arquivo => arquivo != null && ValidarNomeArquivo(arquivo))
            .OrderByDescending(arquivo => arquivo)
            .ToArray()!;
    }

    /// <summary>
    /// Valida se um nome de arquivo SQL segue o padrão de exatamente 4 dígitos iniciais mais nome e terminando com .sql.
    /// </summary>
    /// <param name="nomeArquivo">Nome do arquivo.</param>
    /// <returns>True se o arquivo é válido, false caso contrário.</returns>
    private static bool ValidarNomeArquivo(string nomeArquivo)
    {
        if (!nomeArquivo.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
            return false;

        var nomeBase = nomeArquivo[..4]; // Remove ".sql"

        return nomeBase.All(char.IsDigit);
    }
}