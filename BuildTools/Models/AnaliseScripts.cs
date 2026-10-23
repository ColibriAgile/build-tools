using System.Text.Json.Serialization;

namespace BuildTools.Models;

/// <summary>
/// Análise de uma pasta de scripts conforme as regras do empacotamento de scripts.
/// </summary>
/// <param name="Pasta">Pasta analisada.</param>
/// <param name="Modo">Forma da pasta: zips prontos, scripts brutos ou inválida.</param>
/// <param name="Zips">Zips <c>*scripts*.zip</c> encontrados.</param>
/// <param name="ConfigJson">Situação do <c>config.json</c> na raiz da pasta.</param>
/// <param name="Subpastas">Subpastas analisadas quando não há <c>config.json</c> na raiz.</param>
/// <param name="Problemas">Problemas que impedem ou reduzem o empacotamento.</param>
public sealed record AnaliseScripts
(
    string Pasta,
    ModoScripts Modo,
    IReadOnlyList<string> Zips,
    EstadoConfigJson ConfigJson,
    IReadOnlyList<SubpastaScripts> Subpastas,
    IReadOnlyList<string> Problemas
);

/// <summary>
/// Subpasta de scripts.
/// </summary>
/// <param name="Nome">Nome da subpasta.</param>
/// <param name="Valida">Indica se o empacotamento gera um zip para a subpasta (nome numerado e <c>config.json</c> válido).</param>
/// <param name="ConfigJson">Situação do <c>config.json</c> da subpasta.</param>
/// <param name="Scripts">Quantidade de arquivos .sql e .migration na subpasta.</param>
public sealed record SubpastaScripts(string Nome, bool Valida, EstadoConfigJson ConfigJson, int Scripts);

/// <summary>
/// Forma de uma pasta de scripts. Os nomes publicados seguem o RF-16: <c>zip-pronto</c>, <c>bruto</c>, <c>invalido</c>.
/// </summary>
public enum ModoScripts
{
    /// <summary>A pasta tem zips <c>*scripts*.zip</c>; o empacotamento os usa como estão.</summary>
    [JsonStringEnumMemberName("zip-pronto")]
    ZipPronto,

    /// <summary>A pasta tem scripts brutos; o empacotamento gera os zips.</summary>
    [JsonStringEnumMemberName("bruto")]
    Bruto,

    /// <summary>A pasta não tem zips, scripts nem <c>config.json</c>.</summary>
    [JsonStringEnumMemberName("invalido")]
    Invalido
}

/// <summary>
/// Situação de um arquivo <c>config.json</c>.
/// </summary>
public enum EstadoConfigJson
{
    /// <summary>O arquivo não existe.</summary>
    Ausente,

    /// <summary>O arquivo existe e é JSON válido.</summary>
    Valido,

    /// <summary>O arquivo existe, mas não é JSON válido.</summary>
    Invalido
}
