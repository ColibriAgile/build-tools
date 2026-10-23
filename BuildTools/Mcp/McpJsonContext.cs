using System.Text.Json;
using System.Text.Json.Serialization;
using BuildTools.Mcp.Resultados;
using BuildTools.Models;
using ModelContextProtocol;

namespace BuildTools.Mcp;

/// <summary>
/// Contexto de serialização gerado para os parâmetros e resultados das Tools MCP.
/// </summary>
/// <remarks>
/// Com <c>PublishTrimmed</c>, todo tipo de parâmetro e de resultado precisa estar registrado aqui.
/// </remarks>
[JsonSourceGenerationOptions
(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    UseStringEnumConverter = true
)]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(string[]))]
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(MensagemTool))]
[JsonSerializable(typeof(RespostaTool<EmpacotarResultadoMcp>))]
[JsonSerializable(typeof(RespostaTool<EmpacotarScriptsResultadoMcp>))]
[JsonSerializable(typeof(RespostaTool<GerarPermResultadoMcp>))]
[JsonSerializable(typeof(RespostaTool<GerarEventosResultadoMcp>))]
[JsonSerializable(typeof(RespostaTool<AssinaturaResultadoMcp>))]
[JsonSerializable(typeof(RespostaTool<DeployResultadoMcp>))]
[JsonSerializable(typeof(RespostaTool<NotificarMarketResultadoMcp>))]
[JsonSerializable(typeof(RespostaTool<PlanoDeploy>))]
[JsonSerializable(typeof(RespostaTool<LeituraManifesto>))]
[JsonSerializable(typeof(RespostaTool<AnaliseScripts>))]
public sealed partial class McpJsonContext : JsonSerializerContext
{
    /// <summary>
    /// Cria as opções JSON do servidor: resolvedor gerado das Tools antes dos tipos do SDK.
    /// </summary>
    /// <returns>Opções somente leitura.</returns>
    public static JsonSerializerOptions CriarOpcoesServidor()
    {
        var opcoes = new JsonSerializerOptions(McpJsonUtilities.DefaultOptions);
        opcoes.TypeInfoResolverChain.Insert(0, Default);
        opcoes.MakeReadOnly();

        return opcoes;
    }
}
