using System.ComponentModel;
using BuildTools.Models;

namespace BuildTools.Services;

/// <inheritdoc cref="IInstaladorMcpService"/>
/// <remarks>
/// Não edita os arquivos de configuração dos clientes e não passa variáveis de ambiente (<c>-e</c>/<c>--env</c>):
/// os segredos ficam no ambiente do processo do cliente (ADR 0002).
/// </remarks>
/// <param name="executor">Executor das CLIs dos clientes.</param>
/// <param name="localizador">Localizador dos executáveis no PATH.</param>
/// <param name="processoAtual">Processo do BuildTools em execução.</param>
public sealed class InstaladorMcpService
(
    IExecutorProcessos executor,
    ILocalizadorExecutavel localizador,
    IProcessoAtual processoAtual
) : IInstaladorMcpService
{
    /// <summary>
    /// Nome do servidor MCP nos clientes.
    /// </summary>
    public const string NOME_SERVIDOR = "buildtools";

    private const string MENSAGEM_NAO_REGISTRADO = "No MCP server named";

    private static readonly ClienteCli[] _clientes =
    [
        new("Claude Code", "claude", ClienteMcp.Claude, ["-s", "user"]),
        new("Codex", "codex", ClienteMcp.Codex, [])
    ];

    /// <inheritdoc />
    public async Task<IReadOnlyList<ResultadoClienteMcp>> InstalarAsync(ClienteMcp clientes, bool permitirProducao)
    {
        var servidor = ComandoServidorMcp.Montar(processoAtual.CaminhoProcesso, processoAtual.PastaBase, permitirProducao);
        var resultados = new List<ResultadoClienteMcp>();

        foreach (var cliente in Selecionar(clientes))
        {
            var executavel = localizador.Localizar(cliente.Executavel);

            if (executavel is null)
            {
                resultados.Add(new ResultadoClienteMcp(cliente.Nome, SituacaoClienteMcp.ClienteAusente, $"'{cliente.Executavel}' não encontrado no PATH."));

                continue;
            }

            // Remove o registro anterior para atualizar o caminho; a falha (registro ausente) é esperada.
            await ExecutarAsync(executavel, ArgumentosRemover(cliente)).ConfigureAwait(false);

            List<string> argumentos = ["mcp", "add", NOME_SERVIDOR, .. cliente.Escopo, "--", servidor.Comando, .. servidor.Argumentos];
            var resultado = await ExecutarAsync(executavel, argumentos).ConfigureAwait(false);

            resultados.Add
            (
                resultado.CodigoSaida == 0
                    ? new ResultadoClienteMcp(cliente.Nome, SituacaoClienteMcp.Registrado, null)
                    : new ResultadoClienteMcp(cliente.Nome, SituacaoClienteMcp.Falha, Detalhar(resultado))
            );
        }

        return resultados;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ResultadoClienteMcp>> RemoverAsync(ClienteMcp clientes)
    {
        var resultados = new List<ResultadoClienteMcp>();

        foreach (var cliente in Selecionar(clientes))
        {
            var executavel = localizador.Localizar(cliente.Executavel);

            if (executavel is null)
            {
                resultados.Add(new ResultadoClienteMcp(cliente.Nome, SituacaoClienteMcp.ClienteAusente, $"'{cliente.Executavel}' não encontrado no PATH."));

                continue;
            }

            var resultado = await ExecutarAsync(executavel, ArgumentosRemover(cliente)).ConfigureAwait(false);

            var situacao = SituacaoRemocao(resultado);

            resultados.Add(new ResultadoClienteMcp(cliente.Nome, situacao, situacao == SituacaoClienteMcp.Removido ? null : Detalhar(resultado)));
        }

        return resultados;
    }

    /// <summary>
    /// Classifica o resultado de <c>mcp remove</c>. O registro ausente vem pela mensagem, não pelo código de saída:
    /// o Claude Code sai com 1 (stderr) e o Codex sai com 0 (stdout).
    /// </summary>
    /// <param name="resultado">Resultado da CLI do cliente.</param>
    /// <returns><see cref="SituacaoClienteMcp.NaoRegistrado"/>, <see cref="SituacaoClienteMcp.Removido"/> ou <see cref="SituacaoClienteMcp.Falha"/>.</returns>
    private static SituacaoClienteMcp SituacaoRemocao(ResultadoProcesso resultado)
    {
        if (resultado.Saida.Contains(MENSAGEM_NAO_REGISTRADO, StringComparison.OrdinalIgnoreCase)
            || resultado.Erro.Contains(MENSAGEM_NAO_REGISTRADO, StringComparison.OrdinalIgnoreCase))
            return SituacaoClienteMcp.NaoRegistrado;

        return resultado.CodigoSaida == 0 ? SituacaoClienteMcp.Removido : SituacaoClienteMcp.Falha;
    }

    /// <summary>
    /// Executa a CLI de um cliente. Se o processo não inicia, devolve uma falha desse cliente
    /// para o próximo cliente continuar.
    /// </summary>
    /// <param name="executavel">Executável do cliente.</param>
    /// <param name="argumentos">Argumentos da CLI.</param>
    /// <returns>Resultado do processo, ou código -1 com a mensagem da exceção.</returns>
    private async Task<ResultadoProcesso> ExecutarAsync(string executavel, List<string> argumentos)
    {
        try
        {
            return await executor.ExecutarAsync(executavel, argumentos).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            return new ResultadoProcesso(-1, string.Empty, ex.Message);
        }
    }

    private static IEnumerable<ClienteCli> Selecionar(ClienteMcp clientes)
        => _clientes.Where(c => clientes == ClienteMcp.Todos || c.Tipo == clientes);

    private static List<string> ArgumentosRemover(ClienteCli cliente)
        => ["mcp", "remove", NOME_SERVIDOR, .. cliente.Escopo];

    private static string Detalhar(ResultadoProcesso resultado)
    {
        var detalhe = string.IsNullOrWhiteSpace(resultado.Erro) ? resultado.Saida : resultado.Erro;

        return string.IsNullOrWhiteSpace(detalhe) ? $"Código de saída {resultado.CodigoSaida}." : detalhe.Trim();
    }

    private sealed record ClienteCli(string Nome, string Executavel, ClienteMcp Tipo, string[] Escopo);
}
