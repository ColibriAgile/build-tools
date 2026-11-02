using System.Diagnostics.CodeAnalysis;

namespace BuildTools.Services;

/// <inheritdoc cref="IVariaveisAmbiente"/>
[ExcludeFromCodeCoverage]
public sealed class VariaveisAmbiente : IVariaveisAmbiente
{
    /// <inheritdoc />
    public string? Obter(string nome) => Environment.GetEnvironmentVariable(nome);
}
