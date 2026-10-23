using System.IO.Abstractions;
using System.Text.Json;
using BuildTools.Constants;
using BuildTools.Models;

namespace BuildTools.Services;

/// <inheritdoc cref="IAnalisadorScriptsService"/>
/// <remarks>
/// Segue as regras de <see cref="EmpacotadorService"/> (zips prontos antes de scripts brutos) e de
/// <see cref="EmpacotadorScriptsService"/> (<c>config.json</c> na raiz gera um zip único; sem ele, cada subpasta
/// numerada com <c>config.json</c> gera um zip).
/// </remarks>
/// <param name="fileSystem">Sistema de arquivos.</param>
public sealed class AnalisadorScriptsService(IFileSystem fileSystem) : IAnalisadorScriptsService
{
    private const string CONFIG_JSON = "config.json";

    /// <inheritdoc />
    public AnaliseScripts Analisar(string pasta)
    {
        if (!fileSystem.Directory.Exists(pasta))
            throw new DirectoryNotFoundException($"A pasta de scripts não foi encontrada: {pasta}");

        var zips = fileSystem.Directory.GetFiles(pasta, EmpacotadorConstantes.PATTERN_SCRIPTS)
            .Select(fileSystem.Path.GetFileName)
            .OfType<string>()
            .ToList();

        var configJson = AvaliarConfigJson(pasta);

        if (zips.Count > 0)
            return new AnaliseScripts(pasta, ModoScripts.ZipPronto, zips, configJson, [], []);

        var scriptsRaiz = ContarScripts(pasta);

        if (scriptsRaiz == 0 && configJson == EstadoConfigJson.Ausente)
            return new AnaliseScripts(pasta, ModoScripts.Invalido, zips, configJson, [], ["A pasta não tem zips *scripts*.zip, scripts .sql/.migration nem config.json."]);

        var problemas = new List<string>();

        if (configJson == EstadoConfigJson.Invalido)
        {
            problemas.Add("O config.json da raiz não é JSON válido; o empacotamento falha.");

            return new AnaliseScripts(pasta, ModoScripts.Bruto, zips, configJson, [], problemas);
        }

        if (configJson == EstadoConfigJson.Valido)
        {
            if (scriptsRaiz == 0)
                problemas.Add("O config.json da raiz existe, mas a pasta não tem scripts .sql/.migration; nenhum zip é gerado.");

            return new AnaliseScripts(pasta, ModoScripts.Bruto, zips, configJson, [], problemas);
        }

        var subpastas = AnalisarSubpastas(pasta, problemas);

        if (!subpastas.Any(static s => s is { Valida: true, Scripts: > 0 }))
            problemas.Add("Nenhuma subpasta numerada (ex.: 01Base) com config.json válido e scripts; nenhum zip é gerado.");

        return new AnaliseScripts(pasta, ModoScripts.Bruto, zips, configJson, subpastas, problemas);
    }

    private List<SubpastaScripts> AnalisarSubpastas(string pasta, List<string> problemas)
    {
        var regex = EmpacotadorScriptsService.RegexPastasValidas();
        var subpastas = new List<SubpastaScripts>();

        foreach (var caminho in fileSystem.Directory.EnumerateDirectories(pasta).Order(StringComparer.OrdinalIgnoreCase))
        {
            var nome = fileSystem.Path.GetFileName(caminho);
            var configJson = AvaliarConfigJson(caminho);
            var scripts = ContarScripts(caminho);
            var nomeValido = regex.IsMatch(nome);
            var valida = nomeValido && configJson == EstadoConfigJson.Valido;

            if (!nomeValido && scripts > 0)
                problemas.Add($"A subpasta '{nome}' tem scripts, mas o nome não começa com 2 dígitos; ela é ignorada.");
            else if (nomeValido && configJson != EstadoConfigJson.Valido)
                problemas.Add($"A subpasta '{nome}' não tem config.json válido ({configJson}); ela é ignorada.");
            else if (valida && scripts == 0)
                problemas.Add($"A subpasta '{nome}' não tem scripts .sql/.migration; nenhum zip é gerado para ela.");

            subpastas.Add(new SubpastaScripts(nome, valida, configJson, scripts));
        }

        return subpastas;
    }

    private EstadoConfigJson AvaliarConfigJson(string pasta)
    {
        var caminho = fileSystem.Path.Combine(pasta, CONFIG_JSON);

        if (!fileSystem.File.Exists(caminho))
            return EstadoConfigJson.Ausente;

        try
        {
            using var _ = JsonDocument.Parse(fileSystem.File.ReadAllText(caminho));

            return EstadoConfigJson.Valido;
        }
        catch (JsonException)
        {
            return EstadoConfigJson.Invalido;
        }
    }

    private int ContarScripts(string pasta)
        => fileSystem.Directory.EnumerateFiles(pasta, "*.sql", SearchOption.AllDirectories).Count()
            + fileSystem.Directory.EnumerateFiles(pasta, "*.migration", SearchOption.AllDirectories).Count();
}
