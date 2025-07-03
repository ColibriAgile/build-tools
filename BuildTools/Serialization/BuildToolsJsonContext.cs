#pragma warning disable IDE1006 // Naming Styles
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
[JsonSerializable(typeof(Dictionary<string, object>))]
[JsonSerializable(typeof(List<ManifestoArquivo>))]
[JsonSerializable(typeof(string[]))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(object))]
[JsonSerializable(typeof(JsonElement))]
// Tipos anônimos para serialização
[JsonSerializable(typeof(InfoPacote))]
[JsonSerializable(typeof(PayloadMarketplace))]
public partial class BuildToolsJsonContext : JsonSerializerContext
{
}

/// <summary>
/// Representa informações do pacote para serialização.
/// </summary>
public record InfoPacote
{
    public string nome { get; set; } = string.Empty;
    public string versao { get; set; } = string.Empty;
    public Dictionary<string, object> manifesto { get; set; } = [];
}

/// <summary>
/// Representa payload para o marketplace.
/// </summary>
public record PayloadMarketplace
{
    public string nome { get; set; } = string.Empty;
    public string versao { get; set; } = string.Empty;
  public Dictionary<string, object> manifesto { get; set; } = [];
}
#pragma warning restore IDE1006 // Naming Styles
