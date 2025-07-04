using BuildTools.Models;

namespace BuildTools.Services;

/// <summary>
/// Serviço para empacotamento de scripts SQL conforme regras do empacotar_scripts.py.
/// </summary>
public interface IEmpacotadorScriptsService
{
    /// <summary>
    /// Empacota o conteúdo da pasta especificada de scripts em arquivos .zip e gera um pacote .cmpkg.
    /// </summary>
    /// <remarks>Use este método para empacotar arquivos de uma pasta especificada em arquivos ZIP na pasta do manifesto
    /// e gerar um pacote .cmpkg na pasta de saída. Certifique-se de que todas as pastas sejam válidas e acessíveis.
    /// O comportamento do método pode ser customizado utilizando os parâmetros padronizarNomes e silencioso.</remarks>
    /// <param name="pasta">O caminho para a pasta contendo os arquivos a serem empacotados. Não pode ser nulo ou vazio.</param>
    /// <param name="pastaManifesto">O caminho para a pasta onde os arquivos ZIP serão gerados e onde deve estar o manifesto.dat. Não pode ser nulo ou vazio.</param>
    /// <param name="pastaSaida">O caminho de saída onde o arquivo .cmpkg final será salvo. Não pode ser nulo ou vazio.</param>
    /// <param name="padronizarNomes">Indica se os nomes dos arquivos devem ser padronizados durante o empacotamento. true para padronizar;
    /// caso contrário, false.</param>
    /// <param name="silencioso">Indica se as mensagens de saída devem ser suprimidas durante o empacotamento. true para suprimir mensagens;
    /// caso contrário, false.</param>
    /// <param name="versao">Versão do pacote (opcional, sobrescreve a versão do manifesto.server).</param>
    /// <returns>Um objeto EmpacotamentoScriptResultado contendo o resultado da operação de empacotamento.</returns>
    EmpacotamentoScriptResultado Empacotar(string pasta, string pastaManifesto, string pastaSaida, bool padronizarNomes, bool silencioso, string? versao = null);
}