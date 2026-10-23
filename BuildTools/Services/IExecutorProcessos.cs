namespace BuildTools.Services;

/// <summary>
/// Executa processos externos e captura a saída.
/// </summary>
public interface IExecutorProcessos
{
    /// <summary>
    /// Executa um processo, sem janela, e espera o fim dentro do tempo limite.
    /// </summary>
    /// <param name="arquivo">Caminho completo do executável (<c>.exe</c>, <c>.com</c>, <c>.cmd</c> ou <c>.bat</c>).</param>
    /// <param name="argumentos">Argumentos.</param>
    /// <returns>Código de saída, saída padrão e saída de erro.</returns>
    Task<ResultadoProcesso> ExecutarAsync(string arquivo, IReadOnlyList<string> argumentos);
}

/// <summary>
/// Resultado da execução de um processo.
/// </summary>
/// <param name="CodigoSaida">Código de saída; -1 quando o tempo limite foi excedido.</param>
/// <param name="Saida">Saída padrão.</param>
/// <param name="Erro">Saída de erro.</param>
public sealed record ResultadoProcesso(int CodigoSaida, string Saida, string Erro);
