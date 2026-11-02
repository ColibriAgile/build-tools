namespace BuildTools.Mcp;

/// <summary>
/// Validações de entrada comuns às Tools MCP.
/// </summary>
public static class ValidadorEntradaMcp
{
    /// <summary>
    /// Exige um caminho absoluto não vazio.
    /// </summary>
    /// <param name="nomeParametro">Nome do parâmetro da Tool, citado na mensagem de erro.</param>
    /// <param name="valor">Valor recebido.</param>
    /// <returns>O valor validado.</returns>
    /// <exception cref="ArgumentException">Valor vazio ou caminho relativo.</exception>
    public static string ExigirCaminhoAbsoluto(string nomeParametro, string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new ArgumentException($"O parâmetro '{nomeParametro}' é obrigatório.", nomeParametro);

        if (!Path.IsPathFullyQualified(valor))
            throw new ArgumentException($"O parâmetro '{nomeParametro}' deve ser um caminho absoluto. Valor recebido: {valor}", nomeParametro);

        return valor;
    }

    /// <summary>
    /// Exige um caminho absoluto quando o valor é informado.
    /// </summary>
    /// <param name="nomeParametro">Nome do parâmetro da Tool, citado na mensagem de erro.</param>
    /// <param name="valor">Valor recebido.</param>
    /// <returns>O valor validado, ou <see langword="null"/> quando vazio.</returns>
    /// <exception cref="ArgumentException">Caminho relativo.</exception>
    public static string? ExigirCaminhoAbsolutoOpcional(string nomeParametro, string? valor)
        => string.IsNullOrWhiteSpace(valor) ? null : ExigirCaminhoAbsoluto(nomeParametro, valor);
}
