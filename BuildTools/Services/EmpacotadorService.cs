using BuildTools.Constants;
using BuildTools.Models;
using Spectre.Console;

namespace BuildTools.Services;

using System.IO.Abstractions;
using BuildTools.Extensions;

/// <inheritdoc cref="IEmpacotadorService"/>
public sealed class EmpacotadorService
(
    IZipService zipService,
    IManifestoService manifestoService,
    IManifestoGeradorService manifestoGeradorService,
    IArquivoService arquivoService,
    IAnsiConsole console,
    IFileSystem fileSystem,
    IEmpacotadorScriptsService empacotadorScriptsService
) : IEmpacotadorService
{
    /// <inheritdoc />
    public EmpacotamentoResultado Empacotar
    (
        string pasta,
        string pastaSaida,
        string senha = "",
        string? versao = null,
        bool develop = false,
        string? pastaScripts = null
    )
    {
        // Validação antecipada da pasta de scripts (antes de qualquer outra operação) para manter mensagem esperada pelos testes
        if (!string.IsNullOrWhiteSpace(pastaScripts) && !fileSystem.Directory.Exists(pastaScripts))
            throw new DirectoryNotFoundException($"A pasta de scripts não foi encontrada: {pastaScripts}");

        var manifestoOriginal = manifestoService.LerManifesto(pasta);

        if (!string.IsNullOrWhiteSpace(versao))
            manifestoOriginal.Versao = versao;

        manifestoOriginal.Extras ??= [];
        manifestoOriginal.Extras["develop"] = develop;

        // Processa scripts se a pasta foi especificada
        if (!string.IsNullOrWhiteSpace(pastaScripts))
        {
            // Se não houver zips de scripts na pasta, mas houver arquivos de script, gera os zips antes
            var zipsExistem = fileSystem.Directory.GetFiles(pastaScripts, EmpacotadorConstantes.PATTERN_SCRIPTS).Any();
            var handledByGenerator = false;

            if (!zipsExistem)
            {
                // Procura por arquivos .sql ou .migration — se encontrar, gera os zips no próprio diretório de scripts
                var possuiSql = fileSystem.Directory.EnumerateFiles(pastaScripts, "*.sql", SearchOption.AllDirectories).Any();
                var possuiMigration = fileSystem.Directory.EnumerateFiles(pastaScripts, "*.migration", SearchOption.AllDirectories).Any();
                var possuiConfig = fileSystem.File.Exists(Path.Combine(pastaScripts, "config.json"));

                if (possuiSql || possuiMigration || possuiConfig)
                {
                    // Gera os zips de scripts no diretório informado (silencioso e padronizar nomes)
                    var resultadoScripts = empacotadorScriptsService.Empacotar(pastaScripts, pastaScripts, padronizarNomes: true, silencioso: true);

                    // Copia os zips gerados para a pasta de destino (se necessário) e adiciona ao manifesto
                    var pastasIguais = fileSystem.Path.PathIsTheSame(pastaScripts, pasta);

                    foreach (var zipPath in resultadoScripts.ArquivosGerados)
                    {
                        var nomeArquivo = Path.GetFileName(zipPath);

                        if (!pastasIguais)
                        {
                            var destino = Path.Combine(pasta, nomeArquivo);

                            if (fileSystem.File.Exists(destino))
                                console.MarkupLineInterpolated($"[yellow][[WARN]] Arquivo de script será sobrescrito: {nomeArquivo}[/]");

                            fileSystem.File.Copy(zipPath, destino, true);
                        }

                        manifestoOriginal.Arquivos.Add(new ManifestoArquivo
                        {
                            Nome = nomeArquivo,
                            Destino = EmpacotadorConstantes.DESTINO_SCRIPTS
                        });
                    }

                    handledByGenerator = true;
                }
            }

            // Se não geramos zips agora (já existiam), delega ao ProcessarScripts para copiar/listar
            if (!handledByGenerator)
                ProcessarScripts(pastaScripts, manifestoOriginal, pasta);
        }

        // Gera o manifesto expandido e salva
        var manifestoExpandido = manifestoGeradorService.GerarManifestoExpandido(pasta, manifestoOriginal);
        manifestoService.SalvarManifesto(pasta, manifestoExpandido);
        manifestoService.SalvarManifesto(pastaSaida, manifestoExpandido);

        // Pega a lista de arquivos do manifesto, ignorando outros arquivos da pasta
        var arquivos = manifestoExpandido.Arquivos
            .Select(static a => a.Nome)
            .Where(static n => !string.IsNullOrWhiteSpace(n))
            .Select(static n => n!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var nomeCmpkg = ManifestoGeradorService.CriarNomeArquivoCmpkg
        (
            manifestoExpandido.SiglaEmpresa,
            manifestoExpandido.Versao,
            manifestoExpandido.Nome,
            out var prefixo
        );

        var caminhoSaida = Path.Combine(pastaSaida.TrimEnd('\\'), nomeCmpkg);
        arquivoService.ExcluirComPrefixo(pastaSaida, prefixo);
        zipService.CompactarZip(pasta, arquivos, caminhoSaida, senha);

        // Verifica arquivos não incluídos no pacote
        var todosArquivos = fileSystem.Directory.GetFiles(pasta)
            .Select(Path.GetFileName)
            .Where(static n => !string.IsNullOrWhiteSpace(n))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var arquivosIncluidos = arquivos.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var arquivosNaoIncluidos = todosArquivos.Except(["manifesto.server", .. arquivosIncluidos]).ToList();

        if (arquivosNaoIncluidos.Count > 0)
            console.MarkupLineInterpolated($"[yellow][[WARN]] Os seguintes arquivos não foram incluídos no pacote: {string.Join(", ", arquivosNaoIncluidos)}[/]");

        return new EmpacotamentoResultado(caminhoSaida, Path.Combine(pastaSaida, "manifesto.dat"), arquivos);
    }

    /// <summary>
    /// Processa arquivos de scripts da pasta especificada e os adiciona ao manifesto.
    /// </summary>
    /// <param name="pastaScripts">Pasta contendo os arquivos de scripts.</param>
    /// <param name="manifesto">Manifesto a ser atualizado.</param>
    /// <param name="pastaDestino">Pasta de destino onde os scripts serão copiados.</param>
    /// <exception cref="DirectoryNotFoundException">Quando a pasta de scripts não existe.</exception>
    /// <exception cref="InvalidOperationException">Quando nenhum arquivo de script é encontrado.</exception>
    private void ProcessarScripts(string pastaScripts, Manifesto manifesto, string pastaDestino)
    {
        if (!fileSystem.Directory.Exists(pastaScripts))
            throw new DirectoryNotFoundException($"A pasta de scripts não foi encontrada: {pastaScripts}");

        var arquivosScripts = fileSystem.Directory.GetFiles(pastaScripts, EmpacotadorConstantes.PATTERN_SCRIPTS)
            .Select(Path.GetFileName)
            .Where(static nome => !string.IsNullOrWhiteSpace(nome))
            .Select(static nome => nome!)
            .ToList();

        if (arquivosScripts.Count == 0)
            throw new InvalidOperationException($"Nenhum arquivo de script encontrado na pasta: {pastaScripts}");

        // Verifica se as pastas são iguais para evitar cópia desnecessária
        var pastasIguais = fileSystem.Path.PathIsTheSame(pastaScripts, pastaDestino);

        if (pastasIguais)
            console.MarkupLine("[blue][[INFO]] Pasta de scripts é igual à pasta de origem. Scripts já estão no local correto.[/]");

        // Copia os arquivos de script para a pasta de destino (somente se necessário)
        if (!pastasIguais)
        {
            foreach (var nomeArquivo in arquivosScripts)
            {
                var caminhoOrigem = Path.Combine(pastaScripts, nomeArquivo);
                var caminhoDestino = Path.Combine(pastaDestino, nomeArquivo);

                if (fileSystem.File.Exists(caminhoDestino))
                    console.MarkupLineInterpolated($"[yellow][[WARN]] Arquivo de script será sobrescrito: {nomeArquivo}[/]");

                fileSystem.File.Copy(caminhoOrigem, caminhoDestino, true);
            }
        }

        // Adiciona os arquivos de script ao manifesto
        foreach (var nomeArquivo in arquivosScripts)
        {
            manifesto.Arquivos.Add(new ManifestoArquivo
            {
                Nome = nomeArquivo,
                Destino = EmpacotadorConstantes.DESTINO_SCRIPTS
            });
        }
    }
}