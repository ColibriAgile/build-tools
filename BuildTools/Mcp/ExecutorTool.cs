using System.Text.Json;
using ModelContextProtocol.Protocol;

namespace BuildTools.Mcp;

/// <summary>
/// Executa o trabalho de uma Tool MCP, captura as mensagens de console e monta o <see cref="CallToolResult"/>.
/// </summary>
/// <remarks>
/// Tools de ação executam uma por vez. Tools de leitura executam em paralelo, inclusive durante uma Tool de ação.
/// </remarks>
/// <param name="consoleRoteado">Console roteado registrado como <c>IAnsiConsole</c> no modo MCP.</param>
public sealed class ExecutorTool(ConsoleRoteado consoleRoteado)
{
    private readonly SemaphoreSlim _semaforoAcao = new(1, 1);

    /// <summary>
    /// Executa o trabalho de uma Tool de ação, com exclusão mútua entre Tools de ação.
    /// </summary>
    /// <typeparam name="TDominio">Tipo do resultado devolvido pelos serviços.</typeparam>
    /// <typeparam name="T">Tipo dos dados publicados.</typeparam>
    /// <param name="trabalho">Validações e chamada aos serviços.</param>
    /// <param name="formato">Formato da resposta.</param>
    /// <param name="cancellationToken">Token de cancelamento da chamada.</param>
    /// <returns>Resultado da Tool.</returns>
    public async Task<CallToolResult> ExecutarAcaoAsync<TDominio, T>(Func<Task<TDominio>> trabalho, FormatoResposta<TDominio, T> formato, CancellationToken cancellationToken)
    {
        await _semaforoAcao.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            return await ExecutarAsync(trabalho, formato).ConfigureAwait(false);
        }
        finally
        {
            _semaforoAcao.Release();
        }
    }

    /// <summary>
    /// Executa o trabalho de uma Tool de leitura, sem exclusão mútua.
    /// </summary>
    /// <typeparam name="TDominio">Tipo do resultado devolvido pelos serviços.</typeparam>
    /// <typeparam name="T">Tipo dos dados publicados.</typeparam>
    /// <param name="trabalho">Validações e chamada aos serviços.</param>
    /// <param name="formato">Formato da resposta.</param>
    /// <returns>Resultado da Tool.</returns>
    public Task<CallToolResult> ExecutarLeituraAsync<TDominio, T>(Func<Task<TDominio>> trabalho, FormatoResposta<TDominio, T> formato)
        => ExecutarAsync(trabalho, formato);

    private async Task<CallToolResult> ExecutarAsync<TDominio, T>(Func<Task<TDominio>> trabalho, FormatoResposta<TDominio, T> formato)
    {
        var captura = new CapturaConsole();

        using (consoleRoteado.Desviar(captura.Console))
        {
            try
            {
                var dados = await trabalho().ConfigureAwait(false);
                var mensagens = captura.ObterMensagens();
                var markdown = FormatadorMarkdownMcp.AnexarAvisos(formato.Markdown(dados), mensagens);
                var estruturado = JsonSerializer.SerializeToElement(new RespostaTool<T>(formato.Mapear(dados), mensagens), formato.TipoJson);

                return new CallToolResult
                {
                    Content = [new TextContentBlock { Text = markdown }],
                    StructuredContent = estruturado,
                    IsError = !(formato.Sucesso?.Invoke(dados) ?? true)
                };
            }
            catch (Exception ex)
            {
                return new CallToolResult
                {
                    Content = [new TextContentBlock { Text = FormatadorMarkdownMcp.FormatarErro(ex.Message, captura.ObterMensagens()) }],
                    IsError = true
                };
            }
        }
    }
}
