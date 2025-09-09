using BuildTools.Models;
using System.IO.Abstractions;

namespace BuildTools.Services;

/// <summary>
/// Implementação do serviço de geração de arquivos .perm.
/// </summary>
public sealed class GerarPermService(
    ICriptografiaService criptografiaService,
    IFileSystem fileSystem
) : IGerarPermService
{
    /// <inheritdoc />
    public GerarPermResultado GerarArquivosPerm(string origem, string chave, string? destino = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(origem);
        ArgumentException.ThrowIfNullOrWhiteSpace(chave);

        var pastaDestino = destino ?? fileSystem.Directory.GetCurrentDirectory();
        
        // Garantir que a pasta de destino existe
        if (!fileSystem.Directory.Exists(pastaDestino))
            fileSystem.Directory.CreateDirectory(pastaDestino);

        var arquivosYml = ObterArquivosYml(origem);
        
        if (arquivosYml.Count == 0)
            throw new FileNotFoundException("Nenhum arquivo .yml válido foi encontrado na origem especificada.");

        var arquivosProcessados = new List<ArquivoPermProcessado>();

        foreach (var arquivoYml in arquivosYml)
        {
            var conteudo = fileSystem.File.ReadAllText(arquivoYml);
            var conteudoCriptografado = criptografiaService.CriptografarAes(conteudo, chave) ?? throw new InvalidOperationException($"Falha ao criptografar o arquivo: {arquivoYml}");
            var nomeArquivoPerm = fileSystem.Path.GetFileNameWithoutExtension(arquivoYml) + ".perm";
            var caminhoArquivoPerm = fileSystem.Path.Combine(pastaDestino, nomeArquivoPerm);
            
            fileSystem.File.WriteAllText(caminhoArquivoPerm, conteudoCriptografado);
            
            var tamanhoBytes = fileSystem.FileInfo.New(caminhoArquivoPerm).Length;
            
            arquivosProcessados.Add
            (
                new ArquivoPermProcessado
                (
                    arquivoYml,
                    caminhoArquivoPerm,
                    tamanhoBytes
                )
            );
        }

        return new GerarPermResultado(arquivosProcessados, pastaDestino);
    }

    /// <summary>
    /// Obtém a lista de arquivos .yml baseado na origem especificada.
    /// </summary>
    /// <param name="origem">Caminho para arquivo ou máscara de arquivos.</param>
    /// <returns>Lista de caminhos de arquivos .yml encontrados.</returns>
    private IReadOnlyList<string> ObterArquivosYml(string origem)
    {
        // Se é um arquivo específico
        if (fileSystem.File.Exists(origem))
        {
            if (!origem.EndsWith(".yml", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("O arquivo especificado deve ter extensão .yml");
            
            return [origem];
        }

        // Se contém caracteres de máscara (* ou ?)
        if (origem.Contains('*') || origem.Contains('?'))
        {
            var diretorio = fileSystem.Path.GetDirectoryName(origem) ?? fileSystem.Directory.GetCurrentDirectory();
            var padrao = fileSystem.Path.GetFileName(origem);
            
            if (!fileSystem.Directory.Exists(diretorio))
                throw new DirectoryNotFoundException($"Diretório não encontrado: {diretorio}");

            var arquivos = fileSystem.Directory
                .GetFiles(diretorio, padrao, SearchOption.TopDirectoryOnly)
                .Where(f => f.EndsWith(".yml", StringComparison.OrdinalIgnoreCase))
                .ToList();

            return arquivos;
        }

        // Se é um diretório, busca todos os .yml
        if (fileSystem.Directory.Exists(origem))
        {
            var arquivos = fileSystem.Directory
                .GetFiles(origem, "*.yml", SearchOption.TopDirectoryOnly)
                .ToList();

            return arquivos;
        }

        throw new FileNotFoundException($"Origem não encontrada: {origem}");
    }
}
