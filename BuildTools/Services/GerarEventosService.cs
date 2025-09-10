using BuildTools.Models;
using BuildTools.Serialization;
using System.IO.Abstractions;
using System.Text.Json;
using System.Text.RegularExpressions;
using Spectre.Console;

namespace BuildTools.Services;

/// <summary>
/// Serviço para geração do arquivo eventos.json a partir de arquivos *.eventos.pas.
/// </summary>
public sealed partial class GerarEventosService : IGerarEventosService
{
    private readonly IFileSystem _fileSystem;
    private readonly IAnsiConsole _console;
    private static readonly Regex RegexEventos = RegEventos();
    private const string PATTERN_ARQUIVO = "*.eventos.pas";

    /// <summary>
    /// Inicializa uma nova instância da classe <see cref="GerarEventosService"/>.
    /// </summary>
    /// <param name="fileSystem">Sistema de arquivos para operações de I/O.</param>
    /// <param name="console">Console para saída de informações.</param>
    public GerarEventosService(IFileSystem fileSystem, IAnsiConsole console)
    {
        _fileSystem = fileSystem;
        _console = console;
    }

    /// <inheritdoc/>
    public GerarEventosResultado GerarEventosJson(IReadOnlyList<string> sourceFolders, string targetFile)
    {
        ArgumentNullException.ThrowIfNull(sourceFolders);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetFile);

        if (sourceFolders.Count == 0)
            throw new ArgumentException("A lista de pastas de origem não pode estar vazia.", nameof(sourceFolders));

        var eventos = new Dictionary<string, List<string>>();
        var arquivosProcessados = new List<string>();
        var pastasVerificadas = new List<string>();

        // Determina o caminho final do arquivo
        var caminhoFinal = DeterminarCaminhoFinal(targetFile);

        foreach (var pasta in sourceFolders)
        {
            var caminhoAbsoluto = _fileSystem.Path.GetFullPath(pasta);
            pastasVerificadas.Add(caminhoAbsoluto);

            if (!_fileSystem.Directory.Exists(caminhoAbsoluto))
            {
                _console.MarkupLineInterpolated($"[yellow][[WARN]] Pasta não encontrada: {caminhoAbsoluto}[/]");
                continue;
            }

            ProcessarPasta(caminhoAbsoluto, eventos, arquivosProcessados);
        }

        // Ordena os eventos alfabeticamente
        var eventosOrdenados = eventos
            .OrderBy(kvp => kvp.Key)
            .ToDictionary(kvp => kvp.Key, kvp => kvp.Value.AsReadOnly() as IReadOnlyList<string>);

        // Cria a estrutura final do JSON
        var estruturaJson = new EstruturaEventos { Eventos = eventosOrdenados };

        // Garante que o diretório de destino existe
        var diretorioDestino = _fileSystem.Path.GetDirectoryName(caminhoFinal);
        if (!string.IsNullOrEmpty(diretorioDestino))
        {
            _fileSystem.Directory.CreateDirectory(diretorioDestino);
        }

        // Escreve o arquivo JSON usando o contexto AOT-compatível
        var options = new JsonSerializerOptions 
        { 
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            TypeInfoResolver = BuildToolsJsonContext.Default
        };
        
        var jsonString = JsonSerializer.Serialize(estruturaJson, options);
        _fileSystem.File.WriteAllText(caminhoFinal, jsonString);

        return new GerarEventosResultado(
            caminhoFinal,
            eventosOrdenados,
            arquivosProcessados,
            pastasVerificadas
        );
    }

    /// <summary>
    /// Determina o caminho final do arquivo eventos.json baseado no parâmetro targetFile.
    /// </summary>
    /// <param name="targetFile">Caminho fornecido pelo usuário.</param>
    /// <returns>Caminho completo para o arquivo eventos.json.</returns>
    private string DeterminarCaminhoFinal(string targetFile)
    {
        var caminhoCompleto = _fileSystem.Path.GetFullPath(targetFile);
        
        // Se o caminho termina com .json, usa como está
        if (_fileSystem.Path.GetExtension(caminhoCompleto).Equals(".json", StringComparison.OrdinalIgnoreCase))
        {
            return caminhoCompleto;
        }
        
        // Caso contrário, trata como diretório e adiciona eventos.json
        return _fileSystem.Path.Combine(caminhoCompleto, "eventos.json");
    }

    /// <summary>
    /// Processa uma pasta recursivamente procurando por arquivos *.eventos.pas.
    /// </summary>
    /// <param name="pasta">Caminho da pasta a ser processada.</param>
    /// <param name="eventos">Dicionário onde os eventos serão armazenados.</param>
    /// <param name="arquivosProcessados">Lista de arquivos processados.</param>
    private void ProcessarPasta(string pasta, Dictionary<string, List<string>> eventos, List<string> arquivosProcessados)
    {
        try
        {
            var arquivos = _fileSystem.Directory.GetFiles(pasta, PATTERN_ARQUIVO, SearchOption.AllDirectories);
            
            foreach (var arquivo in arquivos)
            {
                ProcessarArquivo(arquivo, eventos, arquivosProcessados);
            }
        }
        catch (Exception ex)
        {
            _console.MarkupLineInterpolated($"[red][[ERROR]] Erro ao processar pasta {pasta}: {ex.Message}[/]");
        }
    }

    /// <summary>
    /// Processa um arquivo *.eventos.pas extraindo os eventos definidos.
    /// </summary>
    /// <param name="arquivo">Caminho do arquivo a ser processado.</param>
    /// <param name="eventos">Dicionário onde os eventos serão armazenados.</param>
    /// <param name="arquivosProcessados">Lista de arquivos processados.</param>
    private void ProcessarArquivo(string arquivo, Dictionary<string, List<string>> eventos, List<string> arquivosProcessados)
    {
        try
        {
            // Lê o arquivo usando codificação UTF-8 padrão
            var conteudo = _fileSystem.File.ReadAllText(arquivo, System.Text.Encoding.UTF8);
            
            var matches = RegexEventos.Matches(conteudo);
            _console.MarkupLineInterpolated($"[dim]Regex encontrou {matches.Count} matches[/]");
            var eventosEncontradosNoArquivo = 0;

            foreach (Match match in matches)
            {
                var tipoEvento = match.Groups[1].Value;
                var listaEventos = match.Groups[2].Value;
                _console.MarkupLineInterpolated($"[dim]Match: TipoEvento='{tipoEvento}', ListaEventos='{listaEventos}'[/]");
                
                var eventosIndividuais = listaEventos
                    .Split(',')
                    .Select(e => e.Trim())
                    .Where(e => !string.IsNullOrWhiteSpace(e))
                    .OrderBy(e => e)
                    .ToList();

                if (eventosIndividuais.Count > 0)
                {
                    eventos[tipoEvento] = eventosIndividuais;
                    eventosEncontradosNoArquivo += eventosIndividuais.Count;
                }
            }

            if (eventosEncontradosNoArquivo > 0)
            {
                arquivosProcessados.Add(arquivo);
                _console.MarkupLineInterpolated($"[dim]Processado: {_fileSystem.Path.GetFileName(arquivo)} ({eventosEncontradosNoArquivo} eventos)[/]");
            }
        }
        catch (Exception ex)
        {
            _console.MarkupLineInterpolated($"[red][[ERROR]] Erro ao processar arquivo {arquivo}: {ex.Message}[/]");
        }
    }

    [GeneratedRegex(@"TipoDe(Evento\w*)\s*=\s*\(([^\)]+)\)", RegexOptions.IgnoreCase | RegexOptions.Multiline, "pt-BR")]
    private static partial Regex RegEventos();
}
