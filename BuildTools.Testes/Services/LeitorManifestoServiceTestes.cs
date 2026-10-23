using System.Diagnostics.CodeAnalysis;
using System.IO.Abstractions.TestingHelpers;
using BuildTools.Services;
using Spectre.Console.Testing;

namespace BuildTools.Testes.Services;

/// <summary>
/// Testes para a classe <see cref="LeitorManifestoService"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class LeitorManifestoServiceTestes
{
    private const string PASTA = @"C:\fonte";

    private const string MANIFESTO_ORIGEM = """
        {
          "nome": "MeuPacote",
          "versao": "1.0.0",
          "arquivos": [
            { "nome": "app.dll", "destino": "bin" },
            { "_pattern_nome": "^.*\\.cfg$", "destino": "cfg" }
          ],
          "dependencias": { "POS": "11.2.*", "Master": "6.3.*" }
        }
        """;

    private const string MANIFESTO_EXPANDIDO = """
        {
          "nome": "MeuPacote",
          "versao": "1.0.1",
          "develop": true,
          "arquivos": [ { "nome": "manifesto.dat" }, { "nome": "app.dll", "destino": "bin" } ],
          "dependencias": { "DConnect": "5.5.*", "Launcher": 5 }
        }
        """;

    private readonly MockFileSystem _fileSystem = new();
    private readonly TestConsole _console = new();
    private readonly LeitorManifestoService _leitor;

    public LeitorManifestoServiceTestes()
    {
        _fileSystem.AddDirectory(PASTA);
        _fileSystem.AddFile(Path.Combine(PASTA, "app.dll"), new MockFileData("dll"));
        _leitor = new LeitorManifestoService(_fileSystem, new ManifestoService(_fileSystem), _console);
    }

    [Fact]
    public async Task LerAsync_ComServerEDat_DeveLerRegrasDependenciasEManifestoExpandido()
    {
        // Arrange
        _fileSystem.AddFile(Path.Combine(PASTA, "manifesto.server"), new MockFileData(MANIFESTO_ORIGEM));
        _fileSystem.AddFile(Path.Combine(PASTA, "manifesto.local"), new MockFileData("""{"nome":"Local","versao":"9","arquivos":[]}"""));
        _fileSystem.AddFile(Path.Combine(PASTA, "manifesto.dat"), new MockFileData(MANIFESTO_EXPANDIDO));
        var arquivosAntes = _fileSystem.AllFiles.Count();

        // Act
        var leitura = await _leitor.LerAsync(PASTA);

        // Assert
        var origem = leitura.Origem.ShouldNotBeNull();
        origem.Arquivo.ShouldBe("manifesto.server");
        origem.Nome.ShouldBe("MeuPacote");
        origem.Regras[0].Arquivos.ShouldBe(["app.dll"]);
        origem.Regras[1].Padrao.ShouldBe(@"^.*\.cfg$");
        origem.Regras[1].Arquivos.ShouldBeEmpty();
        origem.Dependencias["POS"].ShouldBe("11.2.*");
        origem.Dependencias["Master"].ShouldBe("6.3.*");

        var expandido = leitura.Expandido.ShouldNotBeNull();
        expandido.Versao.ShouldBe("1.0.1");
        expandido.Develop.ShouldBeTrue();
        expandido.Arquivos.ShouldBe(["manifesto.dat", "app.dll"]);
        expandido.Dependencias.ShouldContainKeyAndValue("DConnect", "5.5.*");
        expandido.Dependencias.ShouldNotContainKey("Launcher");
        _console.Output.ShouldContain("[WARN] Dependência 'Launcher'");
        _fileSystem.AllFiles.Count().ShouldBe(arquivosAntes);
    }

    [Fact]
    public async Task LerAsync_SoComManifestoLocal_DeveLerOrigemSemExpandido()
    {
        // Arrange
        _fileSystem.AddFile(Path.Combine(PASTA, "manifesto.local"), new MockFileData("""{"nome":"Local","versao":"2.0.0","arquivos":[{"nome":"faltando.dll"}]}"""));

        // Act
        var leitura = await _leitor.LerAsync(PASTA);

        // Assert
        leitura.Origem.ShouldNotBeNull().Arquivo.ShouldBe("manifesto.local");
        leitura.Origem.Regras.ShouldHaveSingleItem().Arquivos.ShouldBeEmpty();
        leitura.Origem.Dependencias.ShouldBeEmpty();
        leitura.Expandido.ShouldBeNull();
    }

    [Fact]
    public async Task LerAsync_SemNenhumManifesto_DeveFalharComMensagemClara()
    {
        // Act & Assert
        var ex = await Should.ThrowAsync<FileNotFoundException>(() => _leitor.LerAsync(PASTA));
        ex.Message.ShouldContain("Nenhum manifesto");
    }

    [Fact]
    public async Task LerAsync_ComPastaInexistente_DeveFalhar()
    {
        // Act & Assert
        await Should.ThrowAsync<DirectoryNotFoundException>(() => _leitor.LerAsync(@"C:\nao-existe"));
    }
}
