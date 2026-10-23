namespace BuildTools.Models;

/// <summary>
/// Leitura dos manifestos de uma pasta: Manifesto de origem, Manifesto expandido e Dependências.
/// </summary>
/// <param name="Pasta">Pasta lida.</param>
/// <param name="Origem">Manifesto de origem, quando existe.</param>
/// <param name="Expandido">Manifesto expandido, quando existe.</param>
public sealed record LeituraManifesto(string Pasta, ManifestoOrigemLido? Origem, ManifestoExpandidoLido? Expandido);

/// <summary>
/// Manifesto de origem lido, com os arquivos que cada regra seleciona na pasta.
/// </summary>
/// <param name="Arquivo">Nome do arquivo lido: <c>manifesto.server</c> ou <c>manifesto.local</c>.</param>
/// <param name="Nome">Nome do Pacote.</param>
/// <param name="Versao">Versão do Pacote.</param>
/// <param name="SiglaEmpresa">Sigla da empresa.</param>
/// <param name="Regras">Regras de arquivos e os arquivos que cada uma seleciona.</param>
/// <param name="Dependencias">Dependências: nome do Pacote → padrão de versão.</param>
public sealed record ManifestoOrigemLido
(
    string Arquivo,
    string Nome,
    string Versao,
    string? SiglaEmpresa,
    IReadOnlyList<RegraManifestoLida> Regras,
    IReadOnlyDictionary<string, string> Dependencias
);

/// <summary>
/// Regra de arquivos de um Manifesto de origem.
/// </summary>
/// <param name="Nome">Nome exato do arquivo, quando a regra é por nome.</param>
/// <param name="Padrao">Expressão regular do nome, quando a regra é por padrão.</param>
/// <param name="Destino">Destino do arquivo no Pacote.</param>
/// <param name="Arquivos">Arquivos da pasta que a regra seleciona; vazio quando nenhum casa.</param>
public sealed record RegraManifestoLida(string? Nome, string? Padrao, string? Destino, IReadOnlyList<string> Arquivos);

/// <summary>
/// Manifesto expandido (<c>manifesto.dat</c>) lido.
/// </summary>
/// <param name="Arquivo">Nome do arquivo lido.</param>
/// <param name="Nome">Nome do Pacote.</param>
/// <param name="Versao">Versão do Pacote.</param>
/// <param name="Develop">Indica se é versão de desenvolvimento.</param>
/// <param name="SiglaEmpresa">Sigla da empresa.</param>
/// <param name="Arquivos">Lista final de arquivos do Pacote.</param>
/// <param name="Dependencias">Dependências: nome do Pacote → padrão de versão.</param>
public sealed record ManifestoExpandidoLido
(
    string Arquivo,
    string Nome,
    string Versao,
    bool Develop,
    string? SiglaEmpresa,
    IReadOnlyList<string> Arquivos,
    IReadOnlyDictionary<string, string> Dependencias
);
