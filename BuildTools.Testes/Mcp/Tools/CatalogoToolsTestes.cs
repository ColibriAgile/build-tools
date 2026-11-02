using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using BuildTools.Mcp;
using ModelContextProtocol.Server;

namespace BuildTools.Testes.Mcp.Tools;

/// <summary>
/// Testes do catálogo de Tools MCP: nomes, anotações e ausência de parâmetros de segredo.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class CatalogoToolsTestes
{
    private static readonly string[] _parametrosDeSegredo = ["senha", "chave", "awsAccessKey", "awsSecretKey", "secret", "password"];

    private static readonly Dictionary<string, (bool ReadOnly, bool Destructive, bool Idempotent, bool OpenWorld)> _esperado = new()
    {
        ["empacotar"] = (false, true, false, false),
        ["empacotar_scripts"] = (false, true, false, false),
        ["gerar_perm"] = (false, true, false, false),
        ["gerar_eventos"] = (false, true, false, false),
        ["assinar"] = (false, true, false, false),
        ["deploy"] = (false, true, false, true),
        ["notificar_market"] = (false, true, false, true),
        ["validar_assinatura"] = (true, false, true, false),
        ["planejar_deploy"] = (true, false, true, true),
        ["ler_manifesto"] = (true, false, true, false),
        ["validar_scripts"] = (true, false, true, false)
    };

    private static List<(MethodInfo Metodo, McpServerToolAttribute Atributo)> Tools()
        => [.. typeof(ExecutorTool).Assembly.GetTypes()
            .Where(static t => t.GetCustomAttribute<McpServerToolTypeAttribute>() is not null)
            .SelectMany(static t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static))
            .Select(static m => (Metodo: m, Atributo: m.GetCustomAttribute<McpServerToolAttribute>()))
            .Where(static x => x.Atributo is not null)
            .Select(static x => (x.Metodo, x.Atributo!))];

    [Fact]
    public void Catalogo_DeveTerAs11ToolsComAnotacoesExplicitasEResultadoEstruturado()
    {
        // Act
        var tools = Tools();

        // Assert
        tools.Select(static t => t.Atributo.Name).Order().ShouldBe(_esperado.Keys.Order());

        foreach (var (_, atributo) in tools)
        {
            var (readOnly, destructive, idempotent, openWorld) = _esperado[atributo.Name!];
            atributo.ReadOnly.ShouldBe(readOnly, atributo.Name);
            atributo.Destructive.ShouldBe(destructive, atributo.Name);
            atributo.Idempotent.ShouldBe(idempotent, atributo.Name);
            atributo.OpenWorld.ShouldBe(openWorld, atributo.Name);
            atributo.UseStructuredContent.ShouldBeTrue(atributo.Name);
            atributo.OutputSchemaType.ShouldNotBeNull(atributo.Name);
        }
    }

    [Fact]
    public void Catalogo_NenhumaToolDeveReceberSegredoPorParametro()
    {
        // Act
        var parametros = Tools()
            .SelectMany(static t => t.Metodo.GetParameters())
            .Where(static p => p.ParameterType != typeof(CancellationToken))
            .Select(static p => p.Name!)
            .ToList();

        // Assert
        parametros.ShouldNotBeEmpty();
        parametros.ShouldAllBe(static p => !_parametrosDeSegredo.Contains(p, StringComparer.OrdinalIgnoreCase));
    }
}
