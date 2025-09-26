using BuildTools.Models;
using BuildTools.Services;
using System.Diagnostics.CodeAnalysis;
using System.IO.Abstractions.TestingHelpers;
using System.Text.Json;

namespace BuildTools.Testes.Services;

/// <summary>
/// Testes unitários para VersaoBaseService.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class VersaoBaseServiceTestes
{
    private const string PASTA_TESTE = @"C:\teste";
    private readonly MockFileSystem _fileSystem = new();
    private readonly VersaoBaseService _service;

    public VersaoBaseServiceTestes()
        => _service = new VersaoBaseService(_fileSystem);

    [Fact]
    public void ObterVersaoDbScripts_QuandoArquivoNaoExiste_DeveLancarFileNotFoundException()
    {
        // Arrange
        const string ARQUIVO = $"{PASTA_TESTE}/inexistente.json";

        // Act & Assert
        Should.Throw<FileNotFoundException>(() => _service.ObterVersaoDbScripts(ARQUIVO));
    }

    [Fact]
    public void ObterVersaoDbScripts_QuandoJsonInvalido_DeveLancarInvalidOperationException()
    {
        // Arrange
        const string ARQUIVO = $"{PASTA_TESTE}/invalido.json";
        _fileSystem.AddFile(ARQUIVO, new MockFileData("{invalid json}"));

        // Act & Assert
        Should.Throw<InvalidOperationException>(() => _service.ObterVersaoDbScripts(ARQUIVO));
    }

    [Fact]
    public void ObterVersaoDbScripts_CenarioBasico_DeveRetornarVersaoCorreta()
    {
        // Arrange
        var config = new VersaoBaseConfig
        {
            Schema = "fiscal",
            Pastas = ["1.0", "1.1", "2.0"]
        };

        const string ARQUIVO = $"{PASTA_TESTE}/fiscal.json";
        var json = JsonSerializer.Serialize(config);
        _fileSystem.AddFile(ARQUIVO, new MockFileData(json));

        _fileSystem.AddFile($"{PASTA_TESTE}/2.0/0105.sql", new MockFileData(""));

        // Act
        var resultado = _service.ObterVersaoDbScripts(ARQUIVO);

        // Assert
        resultado.ShouldNotBeNull();
        resultado.Schema.ShouldBe("fiscal");
        resultado.Versao.ShouldBe("02.00.01.05");
    }

    [Fact]
    public void ObterVersaoDbScripts_PastasInvalidasSaoIgnoradas_DeveProcessarApenasValidas()
    {
        // Arrange
        var config = new VersaoBaseConfig
        {
            Schema = "vendas",
            Pastas = ["inicializacao", "10", "1.5", "procedures"]
        };

        const string ARQUIVO = $"{PASTA_TESTE}/vendas.json";
        var json = JsonSerializer.Serialize(config);
        _fileSystem.AddFile(ARQUIVO, new MockFileData(json));

        _fileSystem.AddFile($"{PASTA_TESTE}/1.5/0201.sql", new MockFileData(""));

        // Act
        var resultado = _service.ObterVersaoDbScripts(ARQUIVO);

        // Assert
        resultado.ShouldNotBeNull();
        resultado.Schema.ShouldBe("vendas");
        resultado.Versao.ShouldBe("01.05.02.01");
    }

    [Fact]
    public void ObterVersaoDbScripts_OrdemProcessamentoReversa_DeveProcessarPasta2Primeiro()
    {
        // Arrange
        var config = new VersaoBaseConfig
        {
            Schema = "teste",
            Pastas = ["1.0", "2.0", "1.5"]
        };

        const string ARQUIVO = $"{PASTA_TESTE}/teste.json";
        var json = JsonSerializer.Serialize(config);
        _fileSystem.AddFile(ARQUIVO, new MockFileData(json));

        _fileSystem.AddFile($"{PASTA_TESTE}/1.0/0100.sql", new MockFileData(""));
        _fileSystem.AddFile($"{PASTA_TESTE}/1.5/0200.sql", new MockFileData(""));
        _fileSystem.AddFile($"{PASTA_TESTE}/2.0/0300.sql", new MockFileData(""));

        // Act
        var resultado = _service.ObterVersaoDbScripts(ARQUIVO);

        // Assert
        resultado.ShouldNotBeNull();
        resultado.Versao.ShouldBe("02.00.03.00");
    }

    [Fact]
    public void ObterVersaoDbScripts_ArquivosInvalidosSaoIgnorados_DeveEscolherValido()
    {
        // Arrange
        var config = new VersaoBaseConfig
        {
            Schema = "schema",
            Pastas = ["1.0"]
        };

        var arquivo = $"{PASTA_TESTE}/schema.json";
        var json = JsonSerializer.Serialize(config);
        _fileSystem.AddFile(arquivo, new MockFileData(json));

        _fileSystem.AddFile($"{PASTA_TESTE}/1.0/123.sql", new MockFileData("")); // Inválido
        _fileSystem.AddFile($"{PASTA_TESTE}/1.0/12345.sql", new MockFileData("")); // Inválido
        _fileSystem.AddFile($"{PASTA_TESTE}/1.0/teste.sql", new MockFileData("")); // Inválido
        _fileSystem.AddFile($"{PASTA_TESTE}/1.0/0304.SQL", new MockFileData("")); // Válido
        _fileSystem.AddFile($"{PASTA_TESTE}/1.0/0205.sql", new MockFileData("")); // Válido

        // Act
        var resultado = _service.ObterVersaoDbScripts(arquivo);

        // Assert
        resultado.ShouldNotBeNull();
        resultado.Versao.ShouldBe("01.00.03.04");
    }

    [Fact]
    public void ObterVersaoDbScripts_NenhumaPastaValida_DeveRetornarNull()
    {
        // Arrange
        var config = new VersaoBaseConfig
        {
            Schema = "vazio",
            Pastas = ["procedures", "functions"]
        };

        const string ARQUIVO = $"{PASTA_TESTE}/vazio.json";
        var json = JsonSerializer.Serialize(config);
        _fileSystem.AddFile(ARQUIVO, new MockFileData(json));

        // Act
        var resultado = _service.ObterVersaoDbScripts(ARQUIVO);

        // Assert
        resultado.ShouldBeNull();
    }

    [Fact]
    public void ObterVersaoDbScripts_FormatacaoComZerosEsquerda_DeveFormatarCorreto()
    {
        // Arrange
        var config = new VersaoBaseConfig
        {
            Schema = "formato",
            Pastas = ["9.5"]
        };

        var arquivo = $"{PASTA_TESTE}/formato.json";
        var json = JsonSerializer.Serialize(config);
        _fileSystem.AddFile(arquivo, new MockFileData(json));

        _fileSystem.AddFile($"{PASTA_TESTE}/9.5/0001.sql", new MockFileData(""));

        // Act
        var resultado = _service.ObterVersaoDbScripts(arquivo);

        // Assert
        resultado.ShouldNotBeNull();
        resultado.Versao.ShouldBe("09.05.00.01");
    }

    [Fact]
    public void ProcessarVersoesBaseManifesto_QuandoManifestoSemVersoesBase_DeveRetornarListaVazia()
    {
        // Arrange
        var manifesto = new Manifesto
        {
            Nome = "Teste",
            Versao = "1.0.0"
        };

        // Act
        var resultado = _service.ProcessarVersoesBaseManifesto(manifesto, PASTA_TESTE);

        // Assert
        resultado.ShouldBeEmpty();
    }

    [Fact]
    public void ProcessarVersoesBaseManifesto_QuandoManifestoComVersoesBase_DeveProcessarTodasConfiguracoes()
    {
        // Arrange
        var manifesto = new Manifesto
        {
            Nome = "Teste",
            Versao = "1.0.0",
            VersoesBase =
            [
                new VersaoBaseConfig { Schema = "fiscal", Pastas = ["1.0"] },
                new VersaoBaseConfig { Schema = "vendas", Pastas = ["2.0"] }
            ]
        };

        _fileSystem.AddFile($"{PASTA_TESTE}/1.0/0100.sql", new MockFileData(""));
        _fileSystem.AddFile($"{PASTA_TESTE}/2.0/0200.sql", new MockFileData(""));

        // Act
        var resultado = _service.ProcessarVersoesBaseManifesto(manifesto, PASTA_TESTE);

        // Assert
        resultado.Count.ShouldBe(2);
        resultado[0].Schema.ShouldBe("fiscal");
        resultado[0].Versao.ShouldBe("01.00.01.00");
        resultado[1].Schema.ShouldBe("vendas");
        resultado[1].Versao.ShouldBe("02.00.02.00");
    }

    [Fact]
    public void ProcessarVersoesBaseManifesto_QuandoConfiguracaoInvalida_DeveIgnorarEContinuar()
    {
        // Arrange
        var manifesto = new Manifesto
        {
            Nome = "Teste",
            Versao = "1.0.0",
            VersoesBase =
            [
                new VersaoBaseConfig { Schema = "fiscal", Pastas = ["1.0"] },
                new VersaoBaseConfig { Schema = "invalido", Pastas = ["procedures"] } // Esta será ignorada
            ]
        };

        _fileSystem.AddFile($"{PASTA_TESTE}/1.0/0100.sql", new MockFileData(""));

        // Act
        var resultado = _service.ProcessarVersoesBaseManifesto(manifesto, PASTA_TESTE);

        // Assert
        resultado.Count.ShouldBe(1);
        resultado[0].Schema.ShouldBe("fiscal");
    }
}

/// <summary>
/// Testes unitários para ManifestoService.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class ManifestoServiceTestes
{
    private const string PASTA_TESTE = "C:/manifesto";
    private readonly MockFileSystem _fileSystem = new();
    private readonly ManifestoService _service;

    public ManifestoServiceTestes()
        => _service = new ManifestoService(_fileSystem);

    [Fact]
    public void LerManifesto_ComObterVersaoDoJson_DeveExpandirConfiguracao()
    {
        // Arrange
        var configExterno = new { schema = "fiscal", pastas = new[] { "1.0", "1.1", "2.0" } };
        var jsonConfigExterno = JsonSerializer.Serialize(configExterno, new JsonSerializerOptions { WriteIndented = true });
        _fileSystem.AddFile($"{PASTA_TESTE}/config/fiscal.json", new MockFileData(jsonConfigExterno));

        var manifesto = new
        {
            nome = "TestePacote",
            versao = "1.0.0",
            versoes_bases = new[]
            {
                new { _obter_versao_do_json = "config/fiscal.json" }
            },
            arquivos = Array.Empty<object>()
        };

        var json = JsonSerializer.Serialize(manifesto, new JsonSerializerOptions { WriteIndented = true });
        _fileSystem.AddFile($"{PASTA_TESTE}/manifesto.server", new MockFileData(json));

        // Act
        var lido = _service.LerManifesto(PASTA_TESTE);

        // Assert
        lido.Nome.ShouldBe("TestePacote");
        lido.Versao.ShouldBe("1.0.0");
        lido.VersoesBase.ShouldNotBeNull();
        lido.VersoesBase.Count.ShouldBe(1);
        lido.VersoesBase[0].Schema.ShouldBe("fiscal");
        lido.VersoesBase[0].Pastas.ShouldBe(new[] { "1.0", "1.1", "2.0" });
    }

    [Fact]
    public void LerManifesto_ComObterVersaoDoJsonArquivoInexistente_DeveIgnorarConfiguracao()
    {
        // Arrange
        var manifesto = new
        {
            nome = "TestePacote",
            versao = "1.0.0", 
            versoes_bases = new[]
            {
                new { _obter_versao_do_json = "config/nao_existe.json" }
            },
            arquivos = new object[0]
        };

        var json = JsonSerializer.Serialize(manifesto, new JsonSerializerOptions { WriteIndented = true });
        _fileSystem.AddFile($"{PASTA_TESTE}/manifesto.server", new MockFileData(json));

        // Act
        var lido = _service.LerManifesto(PASTA_TESTE);

        // Assert
        lido.Nome.ShouldBe("TestePacote");
        lido.Versao.ShouldBe("1.0.0");
        lido.VersoesBase.ShouldNotBeNull();
        lido.VersoesBase.Count.ShouldBe(0); // Configuração inválida foi ignorada
    }

    [Fact]
    public void LerManifesto_CenarioRealManifestoServer_DeveCarregarComSucesso()
    {
        // Arrange - Simula o config.json real do projeto fiscal
        var configFiscal = new
        {
            schema = "fiscal",
            pastas = new[]
            {
                "inicializacao",
                "1.0",
                "1.1",
                "8.5",
                "9.0",
                "10",
                "11",
                "procedures",
                "functions",
                "paf",
                "views",
                "dados",
                "finalizacao"
            }
        };

        var jsonConfigFiscal = JsonSerializer.Serialize(configFiscal, new JsonSerializerOptions { WriteIndented = true });
        _fileSystem.AddFile($"{PASTA_TESTE}/../fiscal/_scripts/config.json", new MockFileData(jsonConfigFiscal));

        // Arrange - Simula o manifesto.server real do erro original
        var manifesto = new
        {
            versao = "1.0.0.0",
            arquivos = new[]
            {
                new
                {
                    params_serv = "/SP- /SILENT /VERYSILENT /SUPPRESSMSGBOXES /NOCANCEL /NORESTART /SERVIDOR",
                    destino = "server",
                    _pattern_nome = ".*fiscal(64)?\\.exe\\b"
                }
            },
            versoes_bases = new[]
            {
                new { _obter_versao_do_json = "../fiscal/_scripts/config.json" }
            },
            produto = "pos",
            nome = "Plugin_Fiscal"
        };

        var json = JsonSerializer.Serialize(manifesto, new JsonSerializerOptions { WriteIndented = true });
        _fileSystem.AddFile($"{PASTA_TESTE}/manifesto.server", new MockFileData(json));

        // Act
        var lido = _service.LerManifesto(PASTA_TESTE);

        // Assert
        lido.Nome.ShouldBe("Plugin_Fiscal");
        lido.Versao.ShouldBe("1.0.0.0");
        lido.VersoesBase.ShouldNotBeNull();
        lido.VersoesBase.Count.ShouldBe(1);
        lido.VersoesBase[0].Schema.ShouldBe("fiscal");
        lido.VersoesBase[0].Pastas.Length.ShouldBe(13);
        lido.VersoesBase[0].Pastas.ShouldContain("inicializacao");
        lido.VersoesBase[0].Pastas.ShouldContain("1.0");
        lido.VersoesBase[0].Pastas.ShouldContain("procedures");
    }

    [Fact]
    public void LerManifesto_ManifestoExpandidoDevePreservarVersoesBase()
    {
        // Arrange - Testa integração completa entre ManifestoService e ManifestoGeradorService
        var configFiscal = new
        {
            schema = "fiscal",
            pastas = new[] { "1.0", "1.1", "2.0" }
        };

        var jsonConfigFiscal = JsonSerializer.Serialize(configFiscal, new JsonSerializerOptions { WriteIndented = true });
        _fileSystem.AddFile($"{PASTA_TESTE}/config/fiscal.json", new MockFileData(jsonConfigFiscal));

        var manifesto = new
        {
            nome = "Plugin_Fiscal",
            versao = "1.0.0.0",
            versoes_bases = new object[]
            {
                new { _obter_versao_do_json = "config/fiscal.json" }
            },
            arquivos = new object[0]
        };

        var json = JsonSerializer.Serialize(manifesto, new JsonSerializerOptions { WriteIndented = true });
        _fileSystem.AddFile($"{PASTA_TESTE}/manifesto.server", new MockFileData(json));

        // Act
        var lido = _service.LerManifesto(PASTA_TESTE);

        // Assert
        lido.Nome.ShouldBe("Plugin_Fiscal");
        lido.Versao.ShouldBe("1.0.0.0");
        lido.VersoesBase.ShouldNotBeNull();
        lido.VersoesBase.Count.ShouldBe(1);
        lido.VersoesBase[0].Schema.ShouldBe("fiscal");
        lido.VersoesBase[0].Pastas.ShouldBe(new[] { "1.0", "1.1", "2.0" });

        // Teste adicional: Simula o que ManifestoGeradorService deve fazer
        var geradorService = new ManifestoGeradorService(_fileSystem, new VersaoBaseService(_fileSystem));
        var manifestoExpandido = geradorService.GerarManifestoExpandido(PASTA_TESTE, lido);

        // O manifesto expandido deve preservar as VersoesBase
        manifestoExpandido.VersoesBase.ShouldNotBeNull();
        manifestoExpandido.VersoesBase.Count.ShouldBe(1);
        manifestoExpandido.VersoesBase[0].Schema.ShouldBe("fiscal");
        manifestoExpandido.VersoesBase[0].Pastas.ShouldBe(new[] { "1.0", "1.1", "2.0" });
    }

    [Fact]
    public void LerManifesto_QuandoExisteManifestoServer_DeveLerComSucesso()
    {
        // Arrange
        var manifesto = new Manifesto { Nome = "Pacote", Versao = "1.0.0", Arquivos = [] };
        var json = JsonSerializer.Serialize(manifesto, new JsonSerializerOptions { WriteIndented = true });
        _fileSystem.AddFile($"{PASTA_TESTE}/manifesto.server", new MockFileData(json));

        // Act
        var lido = _service.LerManifesto(PASTA_TESTE);

        // Assert
        lido.Nome.ShouldBe("Pacote");
        lido.Versao.ShouldBe("1.0.0");
        lido.Arquivos.ShouldBeEmpty();
    }

    [Fact]
    public void LerManifesto_QuandoExisteManifestoLocal_DeveLerComSucesso()
    {
        // Arrange
        var manifesto = new Manifesto { Nome = "PacoteLocal", Versao = "2.0.0", Arquivos = [] };
        var json = JsonSerializer.Serialize(manifesto, new JsonSerializerOptions { WriteIndented = true });
        _fileSystem.AddFile($"{PASTA_TESTE}/manifesto.local", new MockFileData(json));

        // Act
        var lido = _service.LerManifesto(PASTA_TESTE);

        // Assert
        lido.Nome.ShouldBe("PacoteLocal");
        lido.Versao.ShouldBe("2.0.0");
        lido.Arquivos.ShouldBeEmpty();
    }

    [Fact]
    public void LerManifesto_QuandoNaoExisteManifesto_DeveLancarFileNotFoundException()
    {
        // Act & Assert
        Should.Throw<FileNotFoundException>(() => _service.LerManifesto(PASTA_TESTE));
    }

    [Fact]
    public void LerManifesto_QuandoJsonInvalido_DeveLancarJsonException()
    {
        // Arrange
        _fileSystem.AddFile($"{PASTA_TESTE}/manifesto.server", new MockFileData("{invalido}"));

        // Act & Assert
        Should.Throw<JsonException>(() => _service.LerManifesto(PASTA_TESTE));
    }

    [Fact]
    public void LerManifesto_QuandoPropriedadeObrigatoriaMissing_DeveLancarInvalidOperationException()
    {
        // Arrange
        const string JSON_INCOMPLETO = """{"nome": "PacoteIncompleto", "arquivos": []}""";
        _fileSystem.AddFile($"{PASTA_TESTE}/manifesto.server", new MockFileData(JSON_INCOMPLETO));

        // Act & Assert
        var exception = Should.Throw<InvalidOperationException>(() => _service.LerManifesto(PASTA_TESTE));

        exception.Message.ShouldContain("está incompleto");
        exception.Message.ShouldContain("Propriedades obrigatórias estão faltando");
        exception.InnerException.ShouldBeOfType<JsonException>();
    }

    [Fact]
    public void SalvarManifesto_DeveSalvarArquivoManifestoDat()
    {
        // Arrange
        var manifesto = new Manifesto { Nome = "PacoteSalvo", Versao = "3.0.0", Arquivos = [] };

        // Act
        _service.SalvarManifesto(PASTA_TESTE, manifesto);

        // Assert
        _fileSystem.File.Exists($"{PASTA_TESTE}/manifesto.dat").ShouldBeTrue();
        var json = _fileSystem.File.ReadAllText($"{PASTA_TESTE}/manifesto.dat");
        var lido = JsonSerializer.Deserialize<Manifesto>(json);
        lido.ShouldNotBeNull();
        lido.Nome.ShouldBe("PacoteSalvo");
        lido.Versao.ShouldBe("3.0.0");
    }

    [Fact]
    public async Task LerManifestoDeployAsync_QuandoExisteManifestoDat_DeveLerComSucesso()
    {
        // Arrange
        var dadosManifesto = new Dictionary<string, object>
        {
            ["nome"] = "PacoteDeploy",
            ["versao"] = "1.5.0",
            ["develop"] = false,
            ["siglaEmpresa"] = "TESTE"
        };

        var json = JsonSerializer.Serialize(dadosManifesto, new JsonSerializerOptions { WriteIndented = true });
        _fileSystem.AddFile($"{PASTA_TESTE}/manifesto.dat", new MockFileData(json));

        // Act
        var manifesto = await _service.LerManifestoDeployAsync(PASTA_TESTE);

        // Assert
        manifesto.ShouldNotBeNull();
        manifesto.Nome.ShouldBe("PacoteDeploy");
        manifesto.Versao.ShouldBe("1.5.0");
        manifesto.Develop.ShouldBeFalse();
        manifesto.SiglaEmpresa.ShouldBe("TESTE");
        manifesto.DadosCompletos.ShouldNotBeNull();
        manifesto.DadosCompletos.Count.ShouldBe(4);
    }

    [Fact]
    public async Task LerManifestoDeployAsync_QuandoManifestoComDevelop_DeveLerCorreto()
    {
        // Arrange
        var dadosManifesto = new Dictionary<string, object>
        {
            ["nome"] = "PacoteDesenv",
            ["versao"] = "2.0.0-dev",
            ["develop"] = true
        };

        var json = JsonSerializer.Serialize(dadosManifesto, new JsonSerializerOptions { WriteIndented = true });
        _fileSystem.AddFile($"{PASTA_TESTE}/manifesto.dat", new MockFileData(json));

        // Act
        var manifesto = await _service.LerManifestoDeployAsync(PASTA_TESTE);

        // Assert
        manifesto.Nome.ShouldBe("PacoteDesenv");
        manifesto.Versao.ShouldBe("2.0.0-dev");
        manifesto.Develop.ShouldBeTrue();
        manifesto.SiglaEmpresa.ShouldBeNull();
    }

    [Fact]
    public async Task LerManifestoDeployAsync_QuandoManifestoSemSiglaEmpresa_DeveLerCorreto()
    {
        // Arrange
        var dadosManifesto = new Dictionary<string, object>
        {
            ["nome"] = "PacoteSemEmpresa",
            ["versao"] = "1.0.0",
            ["develop"] = false
        };

        var json = JsonSerializer.Serialize(dadosManifesto, new JsonSerializerOptions { WriteIndented = true });
        _fileSystem.AddFile($"{PASTA_TESTE}/manifesto.dat", new MockFileData(json));

        // Act
        var manifesto = await _service.LerManifestoDeployAsync(PASTA_TESTE);

        // Assert
        manifesto.Nome.ShouldBe("PacoteSemEmpresa");
        manifesto.Versao.ShouldBe("1.0.0");
        manifesto.Develop.ShouldBeFalse();
        manifesto.SiglaEmpresa.ShouldBeNull();
    }

    [Fact]
    public async Task LerManifestoDeployAsync_QuandoNaoExisteManifestoDat_DeveLancarFileNotFoundException()
    {
        // Act & Assert
        var exception = await Should.ThrowAsync<FileNotFoundException>(() => _service.LerManifestoDeployAsync(PASTA_TESTE));

        exception.Message.ShouldContain("Arquivo manifesto.dat não encontrado na pasta");
        exception.Message.ShouldContain(PASTA_TESTE);
    }

    [Fact]
    public async Task LerManifestoDeployAsync_QuandoJsonInvalido_DeveLancarInvalidOperationException()
    {
        // Arrange
        _fileSystem.AddFile($"{PASTA_TESTE}/manifesto.dat", new MockFileData("{json invalido}"));

        // Act & Assert
        var exception = await Should.ThrowAsync<JsonException>(() => _service.LerManifestoDeployAsync(PASTA_TESTE));

        exception.ShouldNotBeNull();
    }

    [Fact]
    public async Task LerManifestoDeployAsync_QuandoManifestoVazio_DeveLancarInvalidOperationException()
    {
        // Arrange
        _fileSystem.AddFile($"{PASTA_TESTE}/manifesto.dat", new MockFileData("null"));

        // Act & Assert
        var exception = await Should.ThrowAsync<InvalidOperationException>(() => _service.LerManifestoDeployAsync(PASTA_TESTE));

        exception.Message.ShouldContain("Não foi possível deserializar o manifesto");
    }

    [Fact]
    public async Task LerManifestoDeployAsync_QuandoManifestoComCamposVazios_DeveLerComValoresPadrao()
    {
        // Arrange
        var dadosManifesto = new Dictionary<string, object>
        {
            ["nome"] = "",
            ["versao"] = "",
            ["develop"] = false
        };

        var json = JsonSerializer.Serialize(dadosManifesto, new JsonSerializerOptions { WriteIndented = true });
        _fileSystem.AddFile($"{PASTA_TESTE}/manifesto.dat", new MockFileData(json));

        // Act
        var manifesto = await _service.LerManifestoDeployAsync(PASTA_TESTE);

        // Assert
        manifesto.Nome.ShouldBe(string.Empty);
        manifesto.Versao.ShouldBe(string.Empty);
        manifesto.Develop.ShouldBeFalse();
        manifesto.SiglaEmpresa.ShouldBeNull();
    }
}
