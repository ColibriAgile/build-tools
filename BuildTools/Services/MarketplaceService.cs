using System.Text;
using System.Text.Json;
using BuildTools.Models;
using BuildTools.Serialization;
using Spectre.Console;

namespace BuildTools.Services;

/// <summary>
/// Implementação do serviço de notificação do marketplace.
/// </summary>
/// <remarks>
/// Inicializa uma nova instância da classe <see cref="MarketplaceService"/>.
/// </remarks>
/// <param name="httpClient">Cliente HTTP para comunicação com o marketplace.</param>
/// <param name="jwtService">Serviço JWT para autenticação.</param>
public sealed class MarketplaceService(HttpClient httpClient, IJwtService jwtService, IAnsiConsole console) : IMarketplaceService
{
    /// <summary>
    /// Notifica o marketplace sobre um novo pacote.
    /// </summary>
    /// <param name="urlMarketplace">URL base do marketplace.</param>
    /// <param name="manifesto">Dados do manifesto do pacote.</param>
    /// <returns>True se a notificação foi bem-sucedida, false caso contrário.</returns>
    public async Task<bool> NotificarPacoteAsync(string urlMarketplace, ManifestoDeploy manifesto)
    {
        try
        {
            var token = jwtService.GerarToken();
            var url = $"{urlMarketplace.TrimEnd('/')}/api/secure/pacote/sync/";

            // Log da URL sendo chamada para diagnóstico
            console.MarkupLineInterpolated($"[blue][[DEBUG]] Chamando endpoint: {url}[/]");
            console.MarkupLineInterpolated($"[blue][[DEBUG]] Timeout configurado: {httpClient.Timeout.TotalMinutes} minutos[/]");

            var payload = new PayloadMarketplace
            {
                Nome = manifesto.Nome,
                Versao = manifesto.Versao,
                Manifesto = manifesto.DadosCompletos
            };

            var json = JsonSerializer.Serialize(payload, BuildToolsJsonContext.Default.PayloadMarketplace);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            httpClient.DefaultRequestHeaders.Clear();
            httpClient.DefaultRequestHeaders.Add("TOKEN", token);

            // Log do tamanho do payload e headers para diagnóstico
            console.MarkupLineInterpolated($"[blue][[DEBUG]] Tamanho do payload: {json.Length} bytes[/]");
            console.MarkupLineInterpolated($"[blue][[DEBUG]] Token length: {token.Length} chars[/]");

            // Teste de conectividade básica antes da requisição
            var baseUrl = new Uri(url);
            console.MarkupLineInterpolated($"[blue][[DEBUG]] Testando conectividade com {baseUrl.Host}...[/]");
            
            try
            {
                using var testRequest = new HttpRequestMessage(HttpMethod.Head, $"{baseUrl.Scheme}://{baseUrl.Host}");
                testRequest.Headers.Add("User-Agent", "Colibri-BuildTools-Test/1.0");
                using var testResponse = await httpClient.SendAsync(testRequest, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
                console.MarkupLineInterpolated($"[blue][[DEBUG]] Conectividade OK - Status: {(int)testResponse.StatusCode}[/]");
            }
            catch (Exception testEx)
            {
                console.MarkupLineInterpolated($"[yellow][[WARN]] Teste de conectividade falhou: {testEx.Message}[/]");
            }

            var response = await httpClient.PostAsync(url, content).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                // Log mais detalhado do erro
                var responseBody = string.Empty;
                try
                {
                    responseBody = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                }
                catch
                {
                    responseBody = "<não foi possível ler o conteúdo da resposta>";
                }

                console.MarkupLineInterpolated($"[red][[ERROR]]Erro ao notificar market: {(int)response.StatusCode} - {response.ReasonPhrase}[/]");
                console.MarkupLineInterpolated($"[red][[ERROR]]Response body: {responseBody}[/]");
                console.MarkupLineInterpolated($"[red][[ERROR]]URL chamada: {url}[/]");

                return false;
            }

            console.MarkupLine("[green][[SUCCESS]] Market Place notificado com sucesso.[/]");

            return true;
        }
        catch (Exception ex)
        {
            console.MarkupLineInterpolated($"[red][[ERROR]] Erro ao notificar market: {ex.Message}[/]");
            console.MarkupLineInterpolated($"[red][[ERROR]] Tipo da exceção: {ex.GetType().Name}[/]");
            
            // Log adicional se for HttpRequestException
            if (ex is HttpRequestException httpEx)
            {
                console.MarkupLineInterpolated($"[red][[ERROR]] Detalhes HTTP: {httpEx.Data?.Count} propriedades adicionais[/]");
            }

            return false;
        }
    }

    /// <inheritdoc />
    public string ObterUrlMarketplace(string ambiente, string? urlMarketplace = null)
    {
        if (!string.IsNullOrEmpty(urlMarketplace))
            return urlMarketplace;

        var isTest = string.Equals(Environment.GetEnvironmentVariable("TEST"), "true", StringComparison.OrdinalIgnoreCase);

        if (isTest)
            return "http://localhost:8888";

        return ambiente.ToLowerInvariant() switch
        {
            "stage" => "https://marketplace.nonprod.colibricloud.com",
            "producao" => "https://marketplace.colibricloud.com",
            "desenvolvimento" => "https://marketplace.nonprod.colibricloud.com",
            var _ => throw new ArgumentException($"Ambiente '{ambiente}' não é válido. Valores permitidos: 'desenvolvimento', 'producao', 'stage'.", nameof(ambiente))
        };
    }
}
