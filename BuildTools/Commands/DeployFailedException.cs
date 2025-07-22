using System;

namespace BuildTools.Commands;

/// <summary>
/// Exceção lançada quando o deploy falha para um ou mais arquivos.
/// </summary>
public sealed class DeployFailedException : Exception
{
    public int Falhas { get; }

    public DeployFailedException(int falhas)
        : base($"Deploy falhou para {falhas} arquivo(s).")
    {
        Falhas = falhas;
    }
}
