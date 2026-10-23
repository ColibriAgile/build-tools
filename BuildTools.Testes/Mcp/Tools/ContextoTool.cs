using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using BuildTools.Mcp;
using BuildTools.Services;
using ModelContextProtocol.Protocol;
using Spectre.Console.Testing;

namespace BuildTools.Testes.Mcp.Tools;

/// <summary>
/// Dependências reais de infraestrutura MCP para os testes de Tools.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed class ContextoTool
{
    public ContextoTool()
    {
        ConsoleRoteado = new ConsoleRoteado(ConsolePadrao);
        Executor = new ExecutorTool(ConsoleRoteado);
        LeitorSegredos = new LeitorSegredosMcp(VariaveisAmbiente);
    }

    public TestConsole ConsolePadrao { get; } = new();

    public ConsoleRoteado ConsoleRoteado { get; }

    public ExecutorTool Executor { get; }

    public IVariaveisAmbiente VariaveisAmbiente { get; } = Substitute.For<IVariaveisAmbiente>();

    public LeitorSegredosMcp LeitorSegredos { get; }

    public static string Texto(CallToolResult resultado)
        => resultado.Content.OfType<TextContentBlock>().Single().Text;

    public static JsonElement Dados(CallToolResult resultado)
        => resultado.StructuredContent.ShouldNotBeNull().GetProperty("dados");

    public static string Json(CallToolResult resultado)
        => resultado.StructuredContent?.GetRawText() ?? string.Empty;
}
