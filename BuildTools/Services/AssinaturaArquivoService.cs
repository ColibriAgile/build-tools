using System.Diagnostics;
using BuildTools.Models;

namespace BuildTools.Services;

/// <inheritdoc cref="IAssinaturaArquivoService"/>
/// <param name="assinadorArquivo">Assinador de arquivos.</param>
public sealed class AssinaturaArquivoService(IAssinadorArquivo assinadorArquivo) : IAssinaturaArquivoService
{
    private const int TAMANHO_MINIMO = 1024;

    /// <inheritdoc />
    public void ValidarEntrada(string caminhoArquivo)
    {
        if (!File.Exists(caminhoArquivo))
            throw new FileNotFoundException($"Arquivo não encontrado: {caminhoArquivo}", caminhoArquivo);

        if (!string.Equals(Path.GetExtension(caminhoArquivo), ".exe", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Arquivo deve ter extensão .exe. Arquivo: {caminhoArquivo}");
    }

    /// <inheritdoc />
    public AssinaturaArquivoResultado Executar(string caminhoArquivo, bool validar, bool forcar)
    {
        ValidarEntrada(caminhoArquivo);

        var sw = Stopwatch.StartNew();
        var tamanho = new FileInfo(caminhoArquivo).Length;
        var (sucesso, mensagem) = validar
            ? Validar(caminhoArquivo)
            : Assinar(caminhoArquivo, forcar, tamanho);

        sw.Stop();

        return new AssinaturaArquivoResultado
        {
            CaminhoArquivo = caminhoArquivo,
            OperacaoValidacao = validar,
            TamanhoArquivo = tamanho,
            ForcarReAssinatura = forcar,
            Sucesso = sucesso,
            Mensagem = mensagem,
            TempoExecucao = sw.Elapsed
        };
    }

    private (bool Sucesso, string Mensagem) Validar(string caminhoArquivo)
        => assinadorArquivo.ValidarArquivo(caminhoArquivo)
            ? (true, "Arquivo possui assinatura válida")
            : (false, "Arquivo não possui assinatura válida ou está corrompido");

    private (bool Sucesso, string Mensagem) Assinar(string caminhoArquivo, bool forcar, long tamanho)
    {
        if (assinadorArquivo.AssinarArquivo(caminhoArquivo, forcar))
            return (true, forcar ? "Arquivo re-assinado com sucesso" : "Arquivo assinado com sucesso");

        var jaAssinado = assinadorArquivo.ValidarArquivo(caminhoArquivo);

        if (jaAssinado && !forcar)
            return (false, "Arquivo já está assinado. Use --forcar para re-assinar");

        return tamanho < TAMANHO_MINIMO
            ? (false, "Arquivo muito pequeno para ser assinado (mínimo 1024 bytes)")
            : (false, "Falha ao assinar o arquivo");
    }
}
