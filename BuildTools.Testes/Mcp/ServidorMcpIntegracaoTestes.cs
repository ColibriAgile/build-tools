using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace BuildTools.Testes.Mcp;

/// <summary>
/// Teste de integração do servidor MCP real: processo <c>BuildTools mcp</c> com JSON-RPC no stdin/stdout.
/// </summary>
/// <remarks>
/// Por padrão executa <c>dotnet BuildTools.dll mcp</c> da pasta de saída dos testes. A variável
/// <c>BUILDTOOLS_EXE_TESTE</c> troca o alvo para um executável publicado (trimmed, single file).
/// </remarks>
[ExcludeFromCodeCoverage]
public sealed class ServidorMcpIntegracaoTestes : IDisposable
{
    private static readonly TimeSpan _tempoLimite = TimeSpan.FromSeconds(60);

    private readonly string _pasta = Path.Combine(Path.GetTempPath(), $"mcp-integracao-{Guid.NewGuid():N}");

    public ServidorMcpIntegracaoTestes()
    {
        Directory.CreateDirectory(_pasta);
    }

    public void Dispose() => Directory.Delete(_pasta, recursive: true);

    [Fact]
    public async Task SessaoStdio_ComToolsDeLeituraAcaoEProducao_DeveResponderSoComProtocoloNoStdout()
    {
        // Arrange
        var fonte = Directory.CreateDirectory(Path.Combine(_pasta, "fonte")).FullName;
        var saida = Directory.CreateDirectory(Path.Combine(_pasta, "saida")).FullName;
        await File.WriteAllTextAsync(Path.Combine(fonte, "manifesto.server"), """
            {
              "nome": "PacoteIntegracao",
              "versao": "1.0.0",
              "sigla_empresa": "CLB",
              "arquivos": [ { "nome": "app.dll", "destino": "bin" } ],
              "dependencias": { "POS": "11.2.*" }
            }
            """, TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(fonte, "app.dll"), new string('x', 4096), TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(fonte, "extra.txt"), "fora do manifesto", TestContext.Current.CancellationToken);

        await using var sessao = await SessaoMcp.IniciarAsync(TestContext.Current.CancellationToken);

        // Act
        var inicializacao = await sessao.EnviarAsync("initialize", """{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"testes","version":"1"}}""");
        await sessao.NotificarAsync("notifications/initialized");
        var lista = await sessao.EnviarAsync("tools/list", "{}");
        var leitura = await sessao.ChamarAsync("ler_manifesto", new JsonObject { ["pasta"] = fonte });
        var empacotamento = await sessao.ChamarAsync("empacotar", new JsonObject { ["pasta"] = fonte, ["saida"] = saida });
        var deploy = await sessao.ChamarAsync("deploy", new JsonObject { ["pasta"] = saida, ["ambiente"] = "producao" });
        var linhasStdout = await sessao.EncerrarAsync();

        // Assert
        inicializacao["result"]!["serverInfo"]!["name"]!.GetValue<string>().ShouldBe("BuildTools");
        lista["result"]!["tools"]!.AsArray().Count.ShouldBe(11);

        leitura["isError"]!.GetValue<bool>().ShouldBeFalse();
        leitura["structuredContent"]!["dados"]!["origem"]!["dependencias"]!["POS"]!.GetValue<string>().ShouldBe("11.2.*");

        empacotamento["isError"]!.GetValue<bool>().ShouldBeFalse();
        var caminhoPacote = empacotamento["structuredContent"]!["dados"]!["caminhoPacote"]!.GetValue<string>();
        File.Exists(caminhoPacote).ShouldBeTrue();
        empacotamento["structuredContent"]!["mensagens"]!.AsArray()
            .ShouldContain(static m => m!["nivel"]!.GetValue<string>() == "WARN" && m["texto"]!.GetValue<string>().Contains("extra.txt"));

        deploy["isError"]!.GetValue<bool>().ShouldBeTrue();
        deploy["content"]![0]!["text"]!.GetValue<string>().ShouldContain("--permitir-producao");

        linhasStdout.ShouldNotBeEmpty();

        foreach (var linha in linhasStdout)
        {
            var mensagem = JsonNode.Parse(linha).ShouldNotBeNull($"Linha do stdout não é JSON: {linha}");
            mensagem["jsonrpc"]!.GetValue<string>().ShouldBe("2.0", $"Linha do stdout não é JSON-RPC: {linha}");
        }
    }

    /// <summary>
    /// Processo do servidor MCP com leitura das respostas por id.
    /// </summary>
    private sealed class SessaoMcp : IAsyncDisposable
    {
        private readonly Process _processo;
        private readonly CancellationToken _cancellationToken;
        private readonly List<string> _linhas = [];
        private int _proximoId;

        private SessaoMcp(Process processo, CancellationToken cancellationToken)
        {
            _processo = processo;
            _cancellationToken = cancellationToken;
        }

        public static Task<SessaoMcp> IniciarAsync(CancellationToken cancellationToken)
        {
            var exePublicado = Environment.GetEnvironmentVariable("BUILDTOOLS_EXE_TESTE");
            var info = string.IsNullOrEmpty(exePublicado)
                ? new ProcessStartInfo("dotnet") { ArgumentList = { Path.Combine(AppContext.BaseDirectory, "BuildTools.dll"), "mcp" } }
                : new ProcessStartInfo(exePublicado) { ArgumentList = { "mcp" } };

            info.RedirectStandardInput = true;
            info.RedirectStandardOutput = true;
            info.RedirectStandardError = true;
            info.UseShellExecute = false;
            info.StandardOutputEncoding = Encoding.UTF8;
            info.StandardInputEncoding = new UTF8Encoding(false);
            info.Environment.Remove("BUILDTOOLS_SENHA_PACOTE");
            info.Environment.Remove("BUILDTOOLS_CHAVE_PERM");

            var processo = Process.Start(info) ?? throw new InvalidOperationException("Não foi possível iniciar o servidor MCP.");
            processo.ErrorDataReceived += static (_, _) => { };
            processo.BeginErrorReadLine();

            return Task.FromResult(new SessaoMcp(processo, cancellationToken));
        }

        public async Task<JsonNode> EnviarAsync(string metodo, string parametrosJson)
        {
            var id = ++_proximoId;
            await EscreverAsync($$"""{"jsonrpc":"2.0","id":{{id}},"method":"{{metodo}}","params":{{parametrosJson}}}""");

            return await LerRespostaAsync(id);
        }

        public async Task<JsonNode> ChamarAsync(string tool, JsonObject argumentos)
        {
            var parametros = new JsonObject { ["name"] = tool, ["arguments"] = argumentos };
            var resposta = await EnviarAsync("tools/call", parametros.ToJsonString());

            return resposta["result"] ?? throw new InvalidOperationException($"Resposta sem 'result' para {tool}: {resposta.ToJsonString()}");
        }

        public Task NotificarAsync(string metodo)
            => EscreverAsync($$"""{"jsonrpc":"2.0","method":"{{metodo}}"}""");

        public async Task<IReadOnlyList<string>> EncerrarAsync()
        {
            _processo.StandardInput.Close();

            string? linha;

            while ((linha = await LerLinhaAsync()) is not null)
                Registrar(linha);

            using var limite = CancellationTokenSource.CreateLinkedTokenSource(_cancellationToken);
            limite.CancelAfter(_tempoLimite);
            await _processo.WaitForExitAsync(limite.Token);

            return _linhas;
        }

        public ValueTask DisposeAsync()
        {
            if (!_processo.HasExited)
                _processo.Kill(entireProcessTree: true);

            _processo.Dispose();

            return ValueTask.CompletedTask;
        }

        private async Task EscreverAsync(string json)
        {
            await _processo.StandardInput.WriteLineAsync(json.AsMemory(), _cancellationToken);
            await _processo.StandardInput.FlushAsync(_cancellationToken);
        }

        private async Task<JsonNode> LerRespostaAsync(int id)
        {
            while (await LerLinhaAsync() is { } linha)
            {
                Registrar(linha);

                if (JsonNode.Parse(linha) is { } mensagem && mensagem["id"]?.GetValueKind() == JsonValueKind.Number && mensagem["id"]!.GetValue<int>() == id)
                    return mensagem;
            }

            throw new InvalidOperationException($"O servidor encerrou o stdout sem responder à requisição {id}.");
        }

        private async Task<string?> LerLinhaAsync()
        {
            using var limite = CancellationTokenSource.CreateLinkedTokenSource(_cancellationToken);
            limite.CancelAfter(_tempoLimite);

            return await _processo.StandardOutput.ReadLineAsync(limite.Token);
        }

        private void Registrar(string linha)
        {
            if (!string.IsNullOrWhiteSpace(linha))
                _linhas.Add(linha);
        }
    }
}
