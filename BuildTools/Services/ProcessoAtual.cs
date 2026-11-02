using System.Diagnostics.CodeAnalysis;

namespace BuildTools.Services;

/// <inheritdoc cref="IProcessoAtual"/>
[ExcludeFromCodeCoverage]
public sealed class ProcessoAtual : IProcessoAtual
{
    /// <inheritdoc />
    public string CaminhoProcesso
        => Environment.ProcessPath ?? throw new InvalidOperationException("Não foi possível obter o caminho do executável em execução.");

    /// <inheritdoc />
    public string PastaBase => AppContext.BaseDirectory;
}
