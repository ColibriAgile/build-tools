namespace BuildTools.Mcp;

/// <summary>
/// Aplica a Liberação de produção às Tools que publicam.
/// </summary>
public static class GuardaProducao
{
    private const string AMBIENTE_PRODUCAO = "producao";

    /// <summary>
    /// Bloqueia o Ambiente <c>producao</c> quando o servidor não recebeu a Liberação de produção.
    /// </summary>
    /// <param name="ambiente">Ambiente pedido pela Tool.</param>
    /// <param name="opcoes">Opções do servidor MCP.</param>
    /// <exception cref="InvalidOperationException">Ambiente <c>producao</c> sem a Liberação de produção.</exception>
    public static void Verificar(string ambiente, OpcoesServidorMcp opcoes)
    {
        if (opcoes.PermitirProducao || !string.Equals(ambiente, AMBIENTE_PRODUCAO, StringComparison.OrdinalIgnoreCase))
            return;

        throw new InvalidOperationException
        (
            "O ambiente 'producao' está bloqueado neste servidor MCP. "
            + "Para liberar, a pessoa responsável inicia o servidor com 'BuildTools.exe mcp --permitir-producao'."
        );
    }
}
