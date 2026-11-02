using System.IO.Abstractions;
using System.Text.Json;
using System.Text.RegularExpressions;
using BuildTools.Constants;
using BuildTools.Models;
using Spectre.Console;

namespace BuildTools.Services;

/// <inheritdoc cref="ILeitorManifestoService"/>
/// <remarks>
/// Aplica as mesmas regras de seleção do empacotamento (nome exato ou <c>_pattern_nome</c>, sem distinção de maiúsculas,
/// nos arquivos do nível superior da pasta), mas informa a regra sem arquivo em vez de falhar.
/// </remarks>
/// <param name="fileSystem">Sistema de arquivos.</param>
/// <param name="manifestoService">Leitor dos manifestos.</param>
/// <param name="console">Console para avisos.</param>
public sealed class LeitorManifestoService(IFileSystem fileSystem, IManifestoService manifestoService, IAnsiConsole console) : ILeitorManifestoService
{
    private const string MANIFESTO_SERVER = "manifesto.server";
    private const string MANIFESTO_LOCAL = "manifesto.local";
    private const string CHAVE_DEPENDENCIAS = "dependencias";

    /// <inheritdoc />
    public async Task<LeituraManifesto> LerAsync(string pasta)
    {
        if (!fileSystem.Directory.Exists(pasta))
            throw new DirectoryNotFoundException($"Pasta não encontrada: {pasta}");

        var origem = LerOrigem(pasta);
        var expandido = fileSystem.File.Exists(fileSystem.Path.Combine(pasta, EmpacotadorConstantes.MANIFESTO))
            ? await LerExpandidoAsync(pasta).ConfigureAwait(false)
            : null;

        if (origem is null && expandido is null)
            throw new FileNotFoundException($"Nenhum manifesto (manifesto.server, manifesto.local ou manifesto.dat) encontrado na pasta: {pasta}");

        return new LeituraManifesto(pasta, origem, expandido);
    }

    private ManifestoOrigemLido? LerOrigem(string pasta)
    {
        var arquivo = new[] { MANIFESTO_SERVER, MANIFESTO_LOCAL }
            .FirstOrDefault(nome => fileSystem.File.Exists(fileSystem.Path.Combine(pasta, nome)));

        if (arquivo is null)
            return null;

        var manifesto = manifestoService.LerManifesto(pasta);
        var arquivosPasta = fileSystem.Directory.GetFiles(pasta)
            .Select(fileSystem.Path.GetFileName)
            .OfType<string>()
            .ToList();

        var regras = manifesto.Arquivos.ConvertAll(regra => new RegraManifestoLida
        (
            regra.Nome,
            regra.PatternNome,
            regra.Destino,
            SelecionarArquivos(regra, arquivosPasta)
        ));

        var dependencias = manifesto.Extras?.GetValueOrDefault(CHAVE_DEPENDENCIAS);

        return new ManifestoOrigemLido(arquivo, manifesto.Nome, manifesto.Versao, manifesto.SiglaEmpresa, regras, LerDependencias(dependencias, arquivo));
    }

    private async Task<ManifestoExpandidoLido> LerExpandidoAsync(string pasta)
    {
        var manifesto = await manifestoService.LerManifestoDeployAsync(pasta).ConfigureAwait(false);
        manifesto.DadosCompletos.TryGetValue("arquivos", out var arquivos);
        manifesto.DadosCompletos.TryGetValue(CHAVE_DEPENDENCIAS, out var dependencias);

        return new ManifestoExpandidoLido
        (
            EmpacotadorConstantes.MANIFESTO,
            manifesto.Nome,
            manifesto.Versao,
            manifesto.Develop,
            manifesto.SiglaEmpresa,
            LerNomesArquivos(arquivos),
            LerDependencias(dependencias, EmpacotadorConstantes.MANIFESTO)
        );
    }

    private static List<string> SelecionarArquivos(ManifestoArquivo regra, List<string> arquivosPasta)
    {
        if (!string.IsNullOrEmpty(regra.Nome))
            return [.. arquivosPasta.Where(arquivo => string.Equals(arquivo, regra.Nome, StringComparison.OrdinalIgnoreCase))];

        if (string.IsNullOrEmpty(regra.PatternNome))
            return [];

        var regex = new Regex(regra.PatternNome, RegexOptions.IgnoreCase);

        return [.. arquivosPasta.Where(arquivo => regex.IsMatch(arquivo))];
    }

    private static List<string> LerNomesArquivos(object? arquivos)
    {
        if (arquivos is not JsonElement { ValueKind: JsonValueKind.Array } lista)
            return [];

        return
        [
            .. lista.EnumerateArray()
                .Where(static item => item.ValueKind == JsonValueKind.Object && item.TryGetProperty("nome", out var nome) && nome.ValueKind == JsonValueKind.String)
                .Select(static item => item.GetProperty("nome").GetString()!)
        ];
    }

    private Dictionary<string, string> LerDependencias(object? dependencias, string arquivo)
    {
        var resultado = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (dependencias is not JsonElement { ValueKind: JsonValueKind.Object } objeto)
            return resultado;

        foreach (var dependencia in objeto.EnumerateObject())
        {
            if (dependencia.Value.ValueKind == JsonValueKind.String)
                resultado[dependencia.Name] = dependencia.Value.GetString()!;
            else
                console.MarkupLineInterpolated($"[yellow][[WARN]] Dependência '{dependencia.Name}' de {arquivo} ignorada: o padrão de versão não é texto.[/]");
        }

        return resultado;
    }
}
