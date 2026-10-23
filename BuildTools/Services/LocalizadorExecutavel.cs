using System.IO.Abstractions;

namespace BuildTools.Services;

/// <inheritdoc cref="ILocalizadorExecutavel"/>
/// <param name="variaveisAmbiente">Acesso ao PATH e ao PATHEXT.</param>
/// <param name="fileSystem">Sistema de arquivos.</param>
public sealed class LocalizadorExecutavel(IVariaveisAmbiente variaveisAmbiente, IFileSystem fileSystem) : ILocalizadorExecutavel
{
    private const string PATHEXT_PADRAO = ".COM;.EXE;.BAT;.CMD";

    /// <inheritdoc />
    public string? Localizar(string nome)
    {
        var pastas = Dividir(variaveisAmbiente.Obter("PATH"));
        var extensoes = Dividir(variaveisAmbiente.Obter("PATHEXT"));

        if (extensoes.Count == 0)
            extensoes = Dividir(PATHEXT_PADRAO);

        foreach (var pasta in pastas)
        {
            foreach (var extensao in extensoes)
            {
                var candidato = fileSystem.Path.Combine(pasta, nome + extensao.ToLowerInvariant());

                if (fileSystem.File.Exists(candidato))
                    return candidato;
            }
        }

        return null;
    }

    private static List<string> Dividir(string? valor)
        => string.IsNullOrWhiteSpace(valor)
            ? []
            : [.. valor.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(static v => v.Trim('"')).Where(static v => v.Length > 0)];
}
