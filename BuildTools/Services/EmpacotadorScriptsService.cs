using System.Diagnostics;
using System.IO.Abstractions;
using System.Text.Json;
using BuildTools.Models;
using Spectre.Console;

namespace BuildTools.Services;

/// <inheritdoc/>
/// <summary>
/// Inicializa uma nova instância da classe <see cref="EmpacotadorScriptsService"/>.
/// </summary>
/// <param name="fileSystem">Abstração do sistema de arquivos.</param>
/// <param name="console">
/// AnsiConsole para exibir mensagens no console.
/// </param>
/// <param name="zipService">
/// Abstração do serviço de compactação de arquivos zip.
/// </param>
/// <param name="manifestoService">Serviço para manipulação de manifestos.</param>
/// <param name="manifestoGeradorService">Serviço para geração de manifestos expandidos.</param>
public sealed partial class EmpacotadorScriptsService(
    IFileSystem fileSystem,
    IAnsiConsole console,
    IZipService zipService,
    IManifestoService manifestoService,
    IManifestoGeradorService manifestoGeradorService
) : IEmpacotadorScriptsService
{
    /// <summary>
    /// Verifica se a pasta contém um arquivo config.json válido.
    /// </summary>
    /// <param name="pasta">
    /// Pasta a ser verificada.
    /// </param>
    /// <returns>
    /// Verdadeiro se o arquivo config.json é válido; caso contrário, falso.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// Lançada quando o arquivo config.json é inválido.
    /// </exception>
    internal bool TemConfigJson(string pasta)
    {
        var arq = Path.Combine(pasta, "config.json");

        if (!fileSystem.File.Exists(arq))
            return false;

        try
        {
            var jsonText = fileSystem.File.ReadAllText(arq);
            using var doc = JsonDocument.Parse(jsonText);

            return true;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Arquivo config.json inválido em {pasta}: {ex.Message}");
        }
    }

    /// <inheritdoc />
    public EmpacotamentoScriptResultado Empacotar(string pasta, string pastaManifesto, string pastaSaida, bool padronizarNomes, bool silencioso, string? versao = null)
    {
        try
        {
            if (!fileSystem.Directory.Exists(pasta))
            {
                console.MarkupLineInterpolated($"[red][[ERROR]] A pasta de origem não existe: {pasta}[/]");

                throw new DirectoryNotFoundException($"A pasta de origem não existe: {pasta}");
            }

            // Cria as pastas se não existirem
            fileSystem.Directory.CreateDirectory(pastaManifesto);
            fileSystem.Directory.CreateDirectory(pastaSaida);

            if (!silencioso)
            {
                console.MarkupLineInterpolated($"[yellow][[INFO]] Pasta do manifesto criada: {pastaManifesto}[/]");
                console.MarkupLineInterpolated($"[yellow][[INFO]] Pasta de saída criada: {pastaSaida}[/]");
            }

            var arquivosGerados = new List<string>();
            var arquivosRenomeados = new List<(string Antigo, string Novo)>();

            var sw = Stopwatch.StartNew();

            if (!silencioso)
                console.MarkupLine("[blue][[INFO]] Iniciando empacotamento...[/]");

            // Primeira etapa: gerar os ZIPs na pasta do manifesto
            ProcessarEmpacotamento(pasta, pastaManifesto, silencioso, arquivosGerados);

            if (padronizarNomes)
                arquivosRenomeados = PadronizarNomesArquivos(arquivosGerados, silencioso);

            // Segunda etapa: gerar o manifesto.server e pacote .cmpkg
            var (caminhoPacote, caminhoManifestoDat) = GerarPacoteCmpkg(pastaManifesto, pastaSaida, arquivosGerados, arquivosRenomeados, silencioso, versao);

            sw.Stop();

            if (!silencioso)
                console.MarkupLineInterpolated($"[green][[SUCCESS]] Empacotamento concluído em {sw.Elapsed.TotalSeconds:N1}s! Pacote gerado em: [/] [blue]{caminhoPacote}[/]");

            return new EmpacotamentoScriptResultado(arquivosGerados, arquivosRenomeados, caminhoPacote, caminhoManifestoDat);
        }
        catch (Exception ex)
        {
            console.MarkupLineInterpolated($"{ex.Message}\n{ex.StackTrace}");

            throw;
        }
    }

    /// <summary>
    /// Processa o empacotamento dos scripts.
    /// Cria pacotes zip para cada subpasta válida dentro da pasta especificada.
    /// </summary>
    /// <param name="pasta">Pasta de origem dos scripts.</param>
    /// <param name="saida">Pasta de saída dos pacotes gerados.</param>
    /// <param name="silencioso">Indica se o modo silencioso está ativado.</param>
    /// <param name="arquivosGerados">Lista de arquivos gerados durante o empacotamento.</param>
    private void ProcessarEmpacotamento(string pasta, string saida, bool silencioso, List<string> arquivosGerados)
    {
        if (TemConfigJson(pasta))
        {
            var destinoZip = Path.Combine(saida, "_scripts.zip");
            EmpacotarScriptsDireto(pasta, destinoZip, silencioso);
            arquivosGerados.Add(destinoZip);

            return;
        }

        foreach (var subpasta in ListarSubpastasValidas(pasta))
        {
            var nome = Path.GetFileName(subpasta);
            var destinoZip = Path.Combine(saida, $"_scripts{nome}.zip");
            EmpacotarScriptsDireto(subpasta, destinoZip, silencioso);
            arquivosGerados.Add(destinoZip);
        }
    }

    /// <summary>
    /// Renomeia os arquivos de acordo com o padrão definido.
    /// </summary>
    /// <param name="arquivos">
    /// Lista de arquivos a serem renomeados.
    /// </param>
    /// <param name="silencioso">
    /// Indica se o modo silencioso está ativado.
    /// </param>
    /// <returns>
    /// Lista de tuplas contendo o nome antigo e o novo nome dos arquivos renomeados.
    /// </returns>
    private List<(string Antigo, string Novo)> PadronizarNomesArquivos(IEnumerable<string> arquivos, bool silencioso)
    {
        var regex = RegexPadronizaNomes();
        var renomeados = new List<(string, string)>();

        foreach (var (arquivo, nome, pasta, match) in arquivos
            .Select(arq => (arq, Path.GetFileName(arq), Path.GetDirectoryName(arq), regex.Match(Path.GetFileName(arq))))
            .Where(static res => res.Item4.Success))
        {
            var parte2 = match.Groups[2].Value;
            var parte3 = match.Groups[3].Value;
            var novoNome = $"scripts{parte2}{parte3}.zip";
            var novoCaminho = Path.Combine(pasta!, novoNome);

            try
            {
                fileSystem.File.Move(arquivo, novoCaminho, overwrite: true);
            }
            catch (Exception ex)
            {
                console.MarkupLineInterpolated($"[red][[ERROR]] Erro ao renomear arquivo {arquivo} para {novoCaminho}: {ex.Message}[/]");

                throw;
            }

            renomeados.Add((arquivo, novoCaminho));

            if (!silencioso)
                console.MarkupLineInterpolated($"[blue][[INFO]] Arquivo renomeado: {nome} » {novoNome}[/]");
        }

        return renomeados;
    }

    /// <summary>
    /// Empacota os scripts diretamente em um arquivo zip.
    /// Cria um pacote zip contendo todos os arquivos de script encontrados na pasta de origem.
    /// </summary>
    /// <param name="pastaOrigem">Pasta de origem dos scripts.</param>
    /// <param name="destinoZip">Caminho do arquivo zip de destino.</param>
    /// <param name="silencioso">Indica se o modo silencioso está ativado.</param>
    private void EmpacotarScriptsDireto(string pastaOrigem, string destinoZip, bool silencioso)
    {
        var arquivos = ListarArquivosComRelativo(pastaOrigem).ToList();

        if (arquivos.Count <= 1) // Só tem o config.json
        {
            if (!silencioso)
                console.MarkupLineInterpolated($"[yellow][[WARN]] Nenhum arquivo de script encontrado em: {pastaOrigem}[/]");

            return;
        }

        if (fileSystem.File.Exists(destinoZip))
            fileSystem.File.Delete(destinoZip);

        zipService.CompactarZip(pastaOrigem, arquivos, destinoZip);

        if (!silencioso)
            console.MarkupLineInterpolated($"[green][[SUCCESS]] Pacote gerado: {destinoZip}[/]");
    }

    /// <summary>
    /// Lista as subpastas válidas dentro de uma pasta.
    /// Uma subpasta é considerada válida se seu nome corresponde ao padrão definido e contém um arquivo config.json.
    /// </summary>
    /// <param name="pasta">Pasta a ser verificada.</param>
    /// <returns>Lista de subpastas válidas.</returns>
    internal IEnumerable<string> ListarSubpastasValidas(string pasta)
    {
        var regex = RegexPastasValidas();

        return fileSystem.Directory
            .EnumerateDirectories(pasta)
            .Where(subpasta => regex.IsMatch(fileSystem.Path.GetFileName(subpasta))
                && TemConfigJson(subpasta));
    }

    /// <summary>
    /// Lista os arquivos dentro de uma pasta, retornando o caminho completo e o caminho relativo.
    /// Inclui todos os arquivos .sql e .migration recursivamente, mantendo a estrutura relativa.
    /// </summary>
    /// <param name="pasta">Pasta a ser verificada.</param>
    /// <returns>Lista de arquivos com seus caminhos completos e relativos.</returns>
    internal IEnumerable<(string CaminhoCompleto, string CaminhoNoZip)> ListarArquivosComRelativo(string pasta)
    {
        // Inclui todos os arquivos .sql e .migration recursivamente, mantendo estrutura relativa
        var arquivos = fileSystem.Directory
            .EnumerateFiles(pasta, "*.sql", SearchOption.AllDirectories)
            .Concat(fileSystem.Directory.EnumerateFiles(pasta, "*.migration", SearchOption.AllDirectories))
            .ToList();

        // Sempre inclui o config.json da raiz
        var config = Path.Combine(pasta, "config.json");

        if (fileSystem.File.Exists(config))
            arquivos.Add(config);

        foreach (var arquivo in arquivos)
        {
            var relativo = Path.GetFullPath(arquivo) == Path.GetFullPath(config)
                ? "config.json"
                : Path.GetRelativePath(pasta, arquivo);

            yield return (arquivo, relativo);
        }
    }

    /// <summary>
    /// Gera o manifesto.dat e o pacote .cmpkg com os arquivos ZIP gerados.
    /// </summary>
    /// <param name="pastaManifesto">Pasta onde estão os arquivos ZIP e onde será gerado o manifesto.dat.</param>
    /// <param name="pastaSaida">Pasta onde será gerado o pacote .cmpkg final.</param>
    /// <param name="arquivosGerados">Lista de arquivos ZIP gerados.</param>
    /// <param name="arquivosRenomeados">Lista de arquivos renomeados.</param>
    /// <param name="silencioso">Indica se deve suprimir mensagens de log.</param>
    /// <param name="versao">Versão do pacote (opcional, sobrescreve a versão do manifesto.server).</param>
    /// <param name="senha">Senha para o pacote ZIP (opcional).</param>
    /// <returns>Tupla com o caminho do pacote .cmpkg e o caminho do manifesto.dat.</returns>
    private (string CaminhoPacote, string CaminhoManifestoDat) GerarPacoteCmpkg
    (
        string pastaManifesto,
        string pastaSaida,
        List<string> arquivosGerados,
        List<(string Antigo, string Novo)> arquivosRenomeados,
        bool silencioso,
        string? versao = null,
        string? senha = null
    )
    {
        if (!silencioso)
            console.MarkupLine("[blue][[INFO]] Gerando manifesto.dat e pacote .cmpkg...[/]");

        // Obter lista de arquivos ZIP finais (considerando renomeação)
        var arquivosZipFinais = ObterArquivosZipFinais(arquivosGerados, arquivosRenomeados);

        // Tentar ler manifesto.server existente, senão criar um básico
        var manifesto = ObterManifestoServer(pastaManifesto, arquivosZipFinais, versao);

        // Gerar manifesto expandido
        var manifestoExpandido = manifestoGeradorService.GerarManifestoExpandido(pastaManifesto, manifesto);

        // Salvar manifesto.server na pasta do manifesto
        manifestoService.SalvarManifesto(pastaManifesto, manifestoExpandido);

        // Gerar nome do pacote .cmpkg
        var nomeCmpkg = ManifestoGeradorService.CriarNomeArquivoCmpkg
        (
            manifestoExpandido.SiglaEmpresa,
            manifestoExpandido.Versao,
            manifestoExpandido.Nome,
            out var _
        );

        var caminhoPacote = Path.Combine(pastaSaida, nomeCmpkg);
        var caminhoManifestoDat = Path.Combine(pastaManifesto, "manifesto.dat");

        // Listar arquivos a serem incluídos no pacote (ZIPs + manifesto.dat)
        var arquivosParaPacote = manifestoExpandido.Arquivos
            .Where(static a => !string.IsNullOrWhiteSpace(a.Nome))
            .Select(static a => a.Nome!)
            .ToList();

        // Gerar pacote .cmpkg
        zipService.CompactarZip(pastaManifesto, arquivosParaPacote, caminhoPacote, senha);

        if (!silencioso)
            console.MarkupLineInterpolated($"[green][[SUCCESS]] Pacote .cmpkg gerado: {caminhoPacote}[/]");

        return (caminhoPacote, caminhoManifestoDat);
    }

    /// <summary>
    /// Obtém a lista final de arquivos ZIP considerando renomeações.
    /// </summary>
    /// <param name="arquivosGerados">Lista de arquivos ZIP gerados.</param>
    /// <param name="arquivosRenomeados">Lista de arquivos renomeados.</param>
    /// <returns>Lista de caminhos finais dos arquivos ZIP.</returns>
    private static List<string> ObterArquivosZipFinais(List<string> arquivosGerados, List<(string Antigo, string Novo)> arquivosRenomeados)
    {
        var dicionarioRenomeacao = arquivosRenomeados.ToDictionary
        (
            static x => x.Antigo,
            static x => x.Novo,
            StringComparer.OrdinalIgnoreCase
        );

        return [.. arquivosGerados.Select(arquivo => dicionarioRenomeacao.GetValueOrDefault(arquivo, arquivo))];
    }

    /// <summary>
    /// Obtém o manifesto.server existente na pasta do manifesto.
    /// O arquivo manifesto.server é obrigatório e deve existir.
    /// NOTA: Para scripts, todos os campos do manifesto original são preservados
    /// (nome, versão, sigla_empresa, etc.), mas a lista de arquivos é sempre
    /// substituída pelos ZIPs de scripts gerados, ignorando _pattern_nome.
    /// </summary>
    /// <param name="pastaManifesto">Pasta onde deve estar o manifesto.server.</param>
    /// <param name="arquivosZipFinais">Lista de arquivos ZIP finais para atualizar no manifesto.</param>
    /// <param name="versao">Versão do pacote (opcional, sobrescreve a versão do manifesto.server).</param>
    /// <returns>Manifesto carregado do arquivo manifesto.server.</returns>
    /// <exception cref="FileNotFoundException">Lançada quando o arquivo manifesto.server não é encontrado.</exception>
    private Manifesto ObterManifestoServer(string pastaManifesto, List<string> arquivosZipFinais, string? versao = null)
    {
        try
        {
            // Tentar ler o manifesto.server existente (obrigatório)
            var manifesto = manifestoService.LerManifesto(pastaManifesto);

            // Sobrescrever a versão se fornecida como parâmetro
            if (!string.IsNullOrWhiteSpace(versao))
                manifesto.Versao = versao;

            // Atualizar a lista de arquivos com os ZIPs gerados
            AtualizarArquivosManifesto(manifesto, arquivosZipFinais);

            return manifesto;
        }
        catch (FileNotFoundException)
        {
            throw new FileNotFoundException($"O arquivo manifesto.server é obrigatório e não foi encontrado na pasta: {pastaManifesto}");
        }
    }

    /// <summary>
    /// Atualiza a lista de arquivos do manifesto com os arquivos ZIP gerados.
    /// NOTA: Diferente do EmpacotarCommand, este método sempre substitui completamente
    /// a lista de arquivos do manifesto pelos ZIPs gerados, ignorando qualquer padrão
    /// _pattern_nome que possa existir no manifesto.server original.
    /// </summary>
    /// <param name="manifesto">Manifesto a ser atualizado.</param>
    /// <param name="arquivosZipFinais">Lista de arquivos ZIP finais.</param>
    private static void AtualizarArquivosManifesto(Manifesto manifesto, List<string> arquivosZipFinais)
    {
        const string DESTINO_SCRIPTS = "scripts";

        var arquivosManifesto = arquivosZipFinais.ConvertAll
        (
            static zipPath => new ManifestoArquivo
            {
                Nome = Path.GetFileName(zipPath),
                Destino = DESTINO_SCRIPTS
            }
        );

        manifesto.Arquivos = arquivosManifesto;
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"^(\d{2})(\S+)?$")]
    private static partial System.Text.RegularExpressions.Regex RegexPastasValidas();

    [System.Text.RegularExpressions.GeneratedRegex(@"^_scripts(\d{0,2})(\S+)?\.zip$")]
    private static partial System.Text.RegularExpressions.Regex RegexPadronizaNomes();
}
