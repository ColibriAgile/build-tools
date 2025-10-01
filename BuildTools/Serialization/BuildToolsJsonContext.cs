using System.Text.Json;
using System.Text.Json.Serialization;
using BuildTools.Models;

namespace BuildTools.Serialization;

/// <summary>
/// Contexto de serialização JSON para os modelos do BuildTools.
/// Usado para compatibilidade com AOT (Ahead-of-Time) compilation.
/// </summary>
[JsonSerializable(typeof(Manifesto))]
[JsonSerializable(typeof(ManifestoArquivo))]
[JsonSerializable(typeof(ManifestoDeploy))]
[JsonSerializable(typeof(VersaoBaseConfig))]
[JsonSerializable(typeof(List<VersaoBaseConfig>))]
[JsonSerializable(typeof(Dictionary<string, object>))]
[JsonSerializable(typeof(Dictionary<string, IReadOnlyList<string>>))]
[JsonSerializable(typeof(Dictionary<string, List<string>>))]
[JsonSerializable(typeof(List<Dictionary<string, object>>))]
[JsonSerializable(typeof(List<ManifestoArquivo>))]
[JsonSerializable(typeof(List<string>))]
[JsonSerializable(typeof(IReadOnlyList<string>))]
[JsonSerializable(typeof(string[]))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(object))]
[JsonSerializable(typeof(JsonElement))]
// Tipos anônimos para serialização
[JsonSerializable(typeof(InfoPacote))]
[JsonSerializable(typeof(PayloadMarketplace))]
[JsonSerializable(typeof(EstruturaEventos))]
[JsonSerializable(typeof(Dictionary<string, string>))]


[JsonSourceGenerationOptions(
    WriteIndented = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
)]

public sealed partial class BuildToolsJsonContext : JsonSerializerContext;

/// <summary>
/// Representa informações do pacote para serialização.
/// </summary>
public sealed record InfoPacote
{
    public string Nome { get; set; } = string.Empty;
    public string Versao { get; set; } = string.Empty;
    public Dictionary<string, object> Manifesto { get; set; } = [];
}

/// <summary>
/// Representa payload para o marketplace.
/// </summary>
public sealed record PayloadMarketplace
{
    [JsonPropertyName("nome")]
    public string Nome { get; set; } = string.Empty;
    
    [JsonPropertyName("versao")]
    public string Versao { get; set; } = string.Empty;
    
    [JsonPropertyName("manifesto")]
    public Dictionary<string, object> Manifesto { get; set; } = [];
}

/// <summary>
/// Representa a estrutura de eventos para serialização JSON.
/// </summary>
public sealed record EstruturaEventos
{
    [JsonPropertyName("eventos")]
    public Dictionary<string, IReadOnlyList<string>> Eventos { get; set; } = [];
}