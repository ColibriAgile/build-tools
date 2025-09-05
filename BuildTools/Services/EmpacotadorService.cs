using BuildTools.Constants;
using BuildTools.Extensions;
using BuildTools.Models;
using Spectre.Console;
using System.IO.Abstractions;

namespace BuildTools.Services;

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
            // Se precisamos gerar zips (não existem ainda) fazemos isso primeiro.
            if (DeveGerarZipsScripts(pastaScripts))
                GerarZipsScripts(pastaScripts);

            // Em ambos os casos (gerados agora ou já existentes) processamos os zips para adicionar ao manifesto.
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

        // Coleta informações de tamanho dos arquivos incluídos
        var arquivosComTamanho = arquivos
            .Select(arquivo =>
            {
                var caminhoCompleto = Path.Combine(pasta, arquivo);
                var tamanho = fileSystem.File.Exists(caminhoCompleto) 
                    ? fileSystem.FileInfo.New(caminhoCompleto).Length 
                    : 0L;
                
                return new ArquivoIncluido(arquivo, tamanho);
            })
            .ToList();

        return new EmpacotamentoResultado(caminhoSaida, Path.Combine(pastaSaida, "manifesto.dat"), arquivosComTamanho);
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

    /// <summary>
    /// Determina se é necessário gerar zips de scripts a partir de arquivos fonte (.sql / .migration / config.json) na pasta informada.
    /// </summary>
    /// <param name="pastaScripts">Pasta de scripts fornecida pelo usuário.</param>
    /// <returns>True se deve gerar zips; caso contrário, false.</returns>
    private bool DeveGerarZipsScripts(string pastaScripts)
    {
        var zipsExistem = fileSystem.Directory.GetFiles(pastaScripts, EmpacotadorConstantes.PATTERN_SCRIPTS).Any();

        if (zipsExistem)
            return false;

        var possuiSql = fileSystem.Directory.EnumerateFiles(pastaScripts, "*.sql", SearchOption.AllDirectories).Any();
        var possuiMigration = fileSystem.Directory.EnumerateFiles(pastaScripts, "*.migration", SearchOption.AllDirectories).Any();
        var possuiConfig = fileSystem.File.Exists(Path.Combine(pastaScripts, "config.json"));

        return possuiSql || possuiMigration || possuiConfig;
    }

    /// <summary>
    /// Gera os zips de scripts (silenciosamente e com padronização de nomes) e adiciona-os ao manifesto, copiando para a pasta de origem quando necessário.
    /// </summary>
    /// <param name="pastaScripts">Pasta contendo os scripts fonte.</param>
    /// <param name="pastaDestino">Pasta de origem do pacote (.cmpkg) onde os zips finais devem residir.</param>
    /// <param name="manifesto">Manifesto sendo construído.</param>
    /// Gera os zips de scripts (silenciosamente e com padronização de nomes) na própria pasta de scripts.
    /// Responsável apenas por delegar ao serviço especializado; inclusão posterior em manifesto ocorre em ProcessarScripts.
    /// </summary>
    /// <param name="pastaScripts">Pasta contendo os scripts fonte.</param>
    private void GerarZipsScripts(string pastaScripts)
    {
        empacotadorScriptsService.Empacotar(pastaScripts, pastaScripts, padronizarNomes: true, silencioso: true);
    }
}