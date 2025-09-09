using BuildTools.Services;
using Spectre.Console.Testing;
using System.IO.Abstractions.TestingHelpers;
using System.Text.Json;
using System.Diagnostics.CodeAnalysis;

namespace BuildTools.Testes.Services;

[ExcludeFromCodeCoverage]
public sealed class GerarEventosServiceTestes
{
    private readonly MockFileSystem _fileSystem = new();
    private readonly TestConsole _console = new();
    private readonly GerarEventosService _service;

    public GerarEventosServiceTestes()
    {
        _service = new GerarEventosService(_fileSystem, _console);
    }

    [Fact]
    public void TesteRegex_DeveEncontrarEventos()
    {
        const string CONTEUDO = @"
            TipoDeEventoTeste = (EventoA, EventoB, EventoC);
            TipoDeEventoOutro = (Evento1, Evento2);
        ";

        var pattern = @"TipoDe(Evento\w*)\s*=\s*\(([^\)]+)\)";
        var matches = System.Text.RegularExpressions.Regex.Matches(CONTEUDO, pattern);
        
        matches.Count.ShouldBe(2);
        matches[0].Groups[1].Value.ShouldBe("EventoTeste");
        matches[1].Groups[1].Value.ShouldBe("EventoOutro");
    }

    [Fact]
    public void GerarEventosJson_QuandoChamadoComParametrosValidos_DeveGerarArquivoCorretamente()
    {
        // Arrange
        const string CONTEUDO_ARQUIVO = @"
            unit TestEventos;
            interface
            type
                TipoDeEventoTeste = (EventoA, EventoB, EventoC);
                TipoDeEventoOutro = (Evento1, Evento2);
            implementation
            end.
        ";

        _fileSystem.AddDirectory(@"C:\fonte");
        _fileSystem.AddDirectory(@"C:\fonte\modulo1");
        _fileSystem.AddFile(@"C:\fonte\modulo1\teste.eventos.pas", new MockFileData(CONTEUDO_ARQUIVO));
        _fileSystem.AddDirectory(@"C:\saida");

        var sourceFolders = new List<string> { @"C:\fonte" };
        const string TARGET_FILE = @"C:\saida\eventos.json";

        // Act
        var resultado = _service.GerarEventosJson(sourceFolders, TARGET_FILE);

        // Assert
        resultado.ShouldNotBeNull();
        resultado.ArquivoGerado.ShouldBe(@"C:\saida\eventos.json");
        
        // Debug - vamos ver o que foi capturado
        foreach (var kvp in resultado.EventosEncontrados)
        {
            Console.WriteLine($"Chave encontrada: '{kvp.Key}', Valores: [{string.Join(", ", kvp.Value)}]");
        }
        resultado.EventosEncontrados.Count.ShouldBe(2);
        resultado.EventosEncontrados.ContainsKey("EventoTeste").ShouldBeTrue();
        resultado.EventosEncontrados.ContainsKey("EventoOutro").ShouldBeTrue();
        resultado.ArquivosProcessados.Count.ShouldBe(1);
        resultado.PastasVerificadas.Count.ShouldBe(1);

        // Verifica se o arquivo foi criado
        _fileSystem.File.Exists(@"C:\saida\eventos.json").ShouldBeTrue();

        // Verifica o conteúdo do arquivo JSON
        var jsonContent = _fileSystem.File.ReadAllText(@"C:\saida\eventos.json");
        var jsonObj = JsonSerializer.Deserialize<JsonElement>(jsonContent);
        
        jsonObj.GetProperty("eventos").GetProperty("EventoTeste").GetArrayLength().ShouldBe(3);
        jsonObj.GetProperty("eventos").GetProperty("EventoOutro").GetArrayLength().ShouldBe(2);
    }

    [Fact]
    public void GerarEventosJson_QuandoPastaInexistente_DeveExibirWarningEContinuar()
    {
        // Arrange
        _fileSystem.AddDirectory(@"C:\saida");
        var sourceFolders = new List<string> { @"C:\inexistente", @"C:\tambem-inexistente" };
        const string TARGET_FILE = @"C:\saida\eventos.json";

        // Act
        var resultado = _service.GerarEventosJson(sourceFolders, TARGET_FILE);

        // Assert
        resultado.ShouldNotBeNull();
        resultado.EventosEncontrados.Count.ShouldBe(0);
        resultado.ArquivosProcessados.Count.ShouldBe(0);
        resultado.PastasVerificadas.Count.ShouldBe(2);

        // Verifica se warnings foram exibidos
        var output = _console.Output;
        output.ShouldContain("Pasta não encontrada");
    }

    [Fact]
    public void GerarEventosJson_QuandoTargetFileEhDiretorio_DeveAdicionarNomeArquivo()
    {
        // Arrange
        const string CONTEUDO_ARQUIVO = "TipoDeEventoTeste = (EventoA);";
        _fileSystem.AddFile(@"C:\fonte\teste.eventos.pas", new MockFileData(CONTEUDO_ARQUIVO));
        _fileSystem.AddDirectory(@"C:\saida");

        var sourceFolders = new List<string> { @"C:\fonte" };
        const string TARGET_DIRECTORY = @"C:\saida";

        // Act
        var resultado = _service.GerarEventosJson(sourceFolders, TARGET_DIRECTORY);

        // Assert
        resultado.ArquivoGerado.ShouldBe(@"C:\saida\eventos.json");
        _fileSystem.File.Exists(@"C:\saida\eventos.json").ShouldBeTrue();
    }

    [Fact]
    public void GerarEventosJson_QuandoSourceFoldersVazio_DeveLancarExcecao()
    {
        // Arrange
        var sourceFolders = new List<string>();
        const string TARGET_FILE = @"C:\saida\eventos.json";

        // Act & Assert
        Should.Throw<ArgumentException>(() => _service.GerarEventosJson(sourceFolders, TARGET_FILE))
            .Message.ShouldContain("A lista de pastas de origem não pode estar vazia.");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void GerarEventosJson_QuandoTargetFileInvalido_DeveLancarExcecao(string targetFile)
    {
        // Arrange
        var sourceFolders = new List<string> { @"C:\fonte" };

        // Act & Assert
        Should.Throw<ArgumentException>(() => _service.GerarEventosJson(sourceFolders, targetFile));
    }

    [Fact]
    public void GerarEventosJson_QuandoTargetFileEhNull_DeveLancarExcecao()
    {
        // Arrange
        var sourceFolders = new List<string> { @"C:\fonte" };

        // Act & Assert
        Should.Throw<ArgumentException>(() => _service.GerarEventosJson(sourceFolders, null!));
    }

    [Fact]
    public void GerarEventosJson_QuandoSourceFoldersEhNull_DeveLancarExcecao()
    {
        // Arrange
        const string TARGET_FILE = @"C:\saida\eventos.json";

        // Act & Assert
        Should.Throw<ArgumentNullException>(() => _service.GerarEventosJson(null!, TARGET_FILE));
    }

    [Fact]
    public void GerarEventosJson_QuandoArquivoComEventosComplexos_DeveProcessarCorretamente()
    {
        // Arrange
        const string CONTEUDO_ARQUIVO = @"
            unit EventosComplexos;
            interface
            type
                TipoDeEventoUsuario = (
                    UsuarioLogou,
                    UsuarioDeslogou,
                    UsuarioTrocouSenha,
                    UsuarioAlterouPerfil
                );
                
                TipoDeEventoSistema = (
                    SistemaIniciado,
                    SistemaParado
                );
            implementation
            end.
        ";

        _fileSystem.AddFile(@"C:\fonte\eventos.eventos.pas", new MockFileData(CONTEUDO_ARQUIVO));
        _fileSystem.AddDirectory(@"C:\saida");

        var sourceFolders = new List<string> { @"C:\fonte" };
        const string TARGET_FILE = @"C:\saida\eventos.json";

        // Act
        var resultado = _service.GerarEventosJson(sourceFolders, TARGET_FILE);

        // Assert
        resultado.EventosEncontrados["EventoUsuario"].Count.ShouldBe(4);
        resultado.EventosEncontrados["EventoUsuario"].ShouldContain("UsuarioLogou");
        resultado.EventosEncontrados["EventoUsuario"].ShouldContain("UsuarioDeslogou");
        resultado.EventosEncontrados["EventoUsuario"].ShouldContain("UsuarioTrocouSenha");
        resultado.EventosEncontrados["EventoUsuario"].ShouldContain("UsuarioAlterouPerfil");

        resultado.EventosEncontrados["EventoSistema"].Count.ShouldBe(2);
        resultado.EventosEncontrados["EventoSistema"].ShouldContain("SistemaIniciado");
        resultado.EventosEncontrados["EventoSistema"].ShouldContain("SistemaParado");
    }

    [Fact]
    public void GerarEventosJson_QuandoPastasMultiplas_DeveProcessarTodasAsPastas()
    {
        // Arrange
        _fileSystem.AddFile(@"C:\fonte1\eventos1.eventos.pas", 
            new MockFileData("TipoDeEventoTeste1 = (Evento1A, Evento1B);"));
        _fileSystem.AddFile(@"C:\fonte2\eventos2.eventos.pas", 
            new MockFileData("TipoDeEventoTeste2 = (Evento2A, Evento2B);"));
        _fileSystem.AddDirectory(@"C:\saida");

        var sourceFolders = new List<string> { @"C:\fonte1", @"C:\fonte2" };
        const string TARGET_FILE = @"C:\saida\eventos.json";

        // Act
        var resultado = _service.GerarEventosJson(sourceFolders, TARGET_FILE);

        // Assert
        resultado.EventosEncontrados.ContainsKey("EventoTeste1").ShouldBeTrue();
        resultado.EventosEncontrados.ContainsKey("EventoTeste2").ShouldBeTrue();
        resultado.ArquivosProcessados.Count.ShouldBe(2);
        resultado.PastasVerificadas.Count.ShouldBe(2);
    }
}
