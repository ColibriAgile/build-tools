namespace BuildTools.Services;

/// <summary>
/// Dados do processo do BuildTools em execução.
/// </summary>
public interface IProcessoAtual
{
    /// <summary>
    /// Caminho completo do executável do processo (o <c>BuildTools.exe</c> ou o <c>dotnet</c>).
    /// </summary>
    string CaminhoProcesso { get; }

    /// <summary>
    /// Pasta base da aplicação, onde fica o <c>BuildTools.dll</c> quando o processo é <c>dotnet</c>.
    /// </summary>
    string PastaBase { get; }
}
