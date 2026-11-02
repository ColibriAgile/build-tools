using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace BuildTools.Mcp;

/// <summary>
/// Raiz de composição do modo MCP: monta os serviços do BuildTools com o servidor stdio e o executa.
/// </summary>
/// <remarks>
/// O stdout é o canal do protocolo. Antes de montar os serviços, <see cref="Console.Out"/> passa a escrever no stderr,
/// e o console padrão dos serviços também escreve no stderr.
/// </remarks>
[ExcludeFromCodeCoverage(Justification = "Coberto pelo teste de integração do processo stdio.")]
public sealed class ServidorMcp : IServidorMcp
{
    /// <inheritdoc />
    public async Task ExecutarAsync(OpcoesServidorMcp opcoes, CancellationToken cancellationToken)
    {
        Console.SetOut(Console.Error);

        var consolePadrao = CapturaConsole.CriarConsole(Console.Error);

        await using var provider = new ServiceCollection()
            .ConfigureServices()
            .ConfigureMcp(opcoes, consolePadrao)
            .BuildServiceProvider();

        // Raiz de composição do modo MCP (DEC-02): resolver o servidor aqui é intencional.
        var servidor = provider.GetRequiredService<McpServer>();

        await servidor.RunAsync(cancellationToken).ConfigureAwait(false);
    }
}
