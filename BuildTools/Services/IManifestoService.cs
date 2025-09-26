using BuildTools.Models;

namespace BuildTools.Services;

/// <summary>
/// Serviço para processamento de versões base de schemas de banco de dados.
/// </summary>
public interface IVersaoBaseService
{
    /// <summary>
    /// Determina a versão de um schema baseado em arquivos JSON de configuração.
    /// </summary>
    /// <param name="arquivoJson">Caminho para o arquivo JSON de configuração do schema.</param>
    /// <returns>Resultado com schema e versão determinada, ou null se nenhuma versão válida for encontrada.</returns>
    /// <exception cref="FileNotFoundException">Lançada quando o arquivo JSON não for encontrado.</exception>
    /// <exception cref="InvalidOperationException">Lançada quando o JSON está malformado ou inválido.</exception>
    VersaoBaseResultado? ObterVersaoDbScripts(string arquivoJson);

    /// <summary>
    /// Processa todas as configurações de versões base de um manifesto.
    /// </summary>
    /// <param name="manifesto">Manifesto contendo as configurações de versões base.</param>
    /// <param name="pastaBase">Pasta base onde estão localizados os arquivos de configuração.</param>
    /// <returns>Lista de resultados com as versões determinadas para cada schema.</returns>
    List<VersaoBaseResultado> ProcessarVersoesBaseManifesto(Manifesto manifesto, string pastaBase);
}

/// <summary>
/// Serviço para manipulação de manifestos de empacotamento.
/// </summary>
public interface IManifestoService
{
    /// <summary>
    /// Lê o manifesto de uma pasta.
    /// Busca primeiro por 'manifesto.server', depois por 'manifesto.local'.
    /// </summary>
    /// <param name="pasta">Caminho da pasta.</param>
    /// <returns>Manifesto lido.</returns>
    /// <exception cref="FileNotFoundException">
    /// Lançada quando nenhum arquivo de manifesto for encontrado na pasta.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Lançada quando o arquivo de manifesto está incompleto ou inválido,
    /// incluindo quando propriedades obrigatórias como 'nome' e 'versao' estão faltando.
    /// </exception>
    Manifesto LerManifesto(string pasta);

    /// <summary>
    /// Salva o manifesto na pasta informada.
    /// </summary>
    /// <param name="pasta">Caminho da pasta.</param>
    /// <param name="manifesto">Manifesto a ser salvo.</param>
    void SalvarManifesto(string pasta, Manifesto manifesto);

    /// <summary>
    /// Lê o manifesto de deploy (manifesto.dat) de uma pasta.
    /// </summary>
    /// <param name="pasta">Caminho da pasta contendo o arquivo manifesto.dat.</param>
    /// <returns>Manifesto de deploy lido.</returns>
    Task<ManifestoDeploy> LerManifestoDeployAsync(string pasta);
}
