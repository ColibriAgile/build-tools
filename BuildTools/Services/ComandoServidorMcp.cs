namespace BuildTools.Services;

/// <summary>
/// Linha de comando que um cliente MCP executa para iniciar o servidor do BuildTools.
/// </summary>
/// <param name="Comando">Executável.</param>
/// <param name="Argumentos">Argumentos do executável.</param>
public sealed record ComandoServidorMcp(string Comando, IReadOnlyList<string> Argumentos)
{
    private const string ASSEMBLY = "BuildTools.dll";

    /// <summary>
    /// Monta a linha do servidor a partir do processo em execução.
    /// </summary>
    /// <remarks>
    /// No executável publicado, o comando é o próprio <c>BuildTools.exe</c>. Quando o processo é <c>dotnet</c>
    /// (execução por <c>dotnet BuildTools.dll</c>), o comando é o <c>dotnet</c> com a dll como primeiro argumento.
    /// </remarks>
    /// <param name="caminhoProcesso">Caminho do executável do processo.</param>
    /// <param name="pastaBase">Pasta base da aplicação.</param>
    /// <param name="permitirProducao">Inclui a Liberação de produção (<c>--permitir-producao</c>).</param>
    /// <returns>Linha do servidor.</returns>
    public static ComandoServidorMcp Montar(string caminhoProcesso, string pastaBase, bool permitirProducao)
    {
        var argumentos = new List<string>();

        if (string.Equals(Path.GetFileNameWithoutExtension(caminhoProcesso), "dotnet", StringComparison.OrdinalIgnoreCase))
            argumentos.Add(Path.Combine(pastaBase, ASSEMBLY));

        argumentos.Add("mcp");

        if (permitirProducao)
            argumentos.Add("--permitir-producao");

        return new ComandoServidorMcp(caminhoProcesso, argumentos);
    }
}
