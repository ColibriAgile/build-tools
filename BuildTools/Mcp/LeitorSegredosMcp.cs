using BuildTools.Services;

namespace BuildTools.Mcp;

/// <summary>
/// Lê os segredos das Tools MCP nas variáveis de ambiente do processo do servidor.
/// </summary>
/// <remarks>
/// As Tools não recebem segredos por parâmetro (ADR 0002). As mensagens de erro citam só o nome da variável.
/// </remarks>
/// <param name="variaveisAmbiente">Acesso às variáveis de ambiente.</param>
public sealed class LeitorSegredosMcp(IVariaveisAmbiente variaveisAmbiente)
{
    /// <summary>
    /// Variável com a senha dos Pacotes.
    /// </summary>
    public const string VARIAVEL_SENHA_PACOTE = "BUILDTOOLS_SENHA_PACOTE";

    /// <summary>
    /// Variável com a chave de criptografia dos arquivos .perm.
    /// </summary>
    public const string VARIAVEL_CHAVE_PERM = "BUILDTOOLS_CHAVE_PERM";

    /// <summary>
    /// Obtém a senha dos Pacotes.
    /// </summary>
    /// <returns>Senha definida na variável <see cref="VARIAVEL_SENHA_PACOTE"/>.</returns>
    /// <exception cref="InvalidOperationException">Variável ausente ou vazia.</exception>
    public string ObterSenhaPacote() => ObterObrigatorio(VARIAVEL_SENHA_PACOTE);

    /// <summary>
    /// Obtém a chave de criptografia dos arquivos .perm.
    /// </summary>
    /// <returns>Chave definida na variável <see cref="VARIAVEL_CHAVE_PERM"/>.</returns>
    /// <exception cref="InvalidOperationException">Variável ausente ou vazia.</exception>
    public string ObterChavePerm() => ObterObrigatorio(VARIAVEL_CHAVE_PERM);

    private string ObterObrigatorio(string nome)
    {
        var valor = variaveisAmbiente.Obter(nome);

        if (string.IsNullOrEmpty(valor))
            throw new InvalidOperationException($"A variável de ambiente '{nome}' não está definida. Defina-a na configuração do servidor MCP no cliente.");

        return valor;
    }
}
