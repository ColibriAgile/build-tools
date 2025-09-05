using BuildTools.Models;
using BuildTools.Services;
using System.Diagnostics.CodeAnalysis;

namespace BuildTools.Testes.Services;

using System.IO.Abstractions.TestingHelpers;
using Spectre.Console.Testing;

/// <summary>
/// Testes unitários para EmpacotadorService.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class EmpacotadorServiceTestes
{
    private readonly IZipService _zipService = Substitute.For<IZipService>();
    private readonly IManifestoService _manifestoService = Substitute.For<IManifestoService>();
    private readonly IManifestoGeradorService _manifestoGeradorService = Substitute.For<IManifestoGeradorService>();
    private readonly IArquivoService _arquivoService = Substitute.For<IArquivoService>();
    private readonly IEmpacotadorScriptsService _empacotadorScriptsService = Substitute.For<IEmpacotadorScriptsService>();
    private readonly TestConsole _console = new();
    private readonly MockFileSystem _fileSystem = new();
    private readonly EmpacotadorService _service;

    private const string PASTA = @"C:\origem";
    private const string PASTA_TESTE = @"C:\teste";
    private const string PASTA_SAIDA = @"C:\saida";
    private const string NOME_PACOTE = "TestePacote";
    private const string VERSAO_PACOTE = "1.0.0";
    private const string SIGLA_EMPRESA = "COL";

    public EmpacotadorServiceTestes()
        => _service = new EmpacotadorService
        (
            _zipService,
            _manifestoService,
            _manifestoGeradorService,
            _arquivoService,
            _console,
            _fileSystem,
            _empacotadorScriptsService
        );

    [Fact]
    public void Empacotar_DeveChamarTodosServicosENomearArquivoCorretamente()
    {
        // Arrange
        var manifestoOriginal = new Manifesto
        {
            Nome = "Meu Pacote",
            Versao = "1.2.3",
            Arquivos =
            []
        };

        var manifestoExpandido = new Manifesto
        {
            Nome = "Meu Pacote",
            Versao = "1.2.3",
            Arquivos =
            [
                new ManifestoArquivo
                {
                    Nome = "manifesto.dat"
                },
                new ManifestoArquivo
                {
                    Nome = "arquivo1.txt"
                }
            ]
        };

        _fileSystem.AddFile(@"C:\origem\manifesto.dat", new MockFileData("conteudo"));
        _fileSystem.AddFile(@"C:\origem\arquivo1.txt", new MockFileData("conteudo"));

        var arquivos = new List<string> { "manifesto.dat", "arquivo1.txt" };
        _manifestoService
            .LerManifesto(PASTA)
            .Returns(manifestoOriginal);

        _manifestoGeradorService
            .GerarManifestoExpandido(PASTA, manifestoOriginal)
            .Returns(manifestoExpandido);

        // Act
        var resultado = _service.Empacotar(PASTA, PASTA_SAIDA, senha: "senha123", versao: "1.2.3", develop: true);

        // Assert
        resultado
            .CaminhoPacote
            .ShouldBe(@"C:\saida\MeuPacote_1_2_3.cmpkg");

        resultado
            .ArquivosIncluidos
            .ShouldContain(static a => a.CaminhoRelativo == "manifesto.dat");

        resultado
            .ArquivosIncluidos
            .ShouldContain(static a => a.CaminhoRelativo == "arquivo1.txt");

        _manifestoService
            .Received(1)
            .LerManifesto(PASTA);

        _manifestoGeradorService
            .Received(1)
            .GerarManifestoExpandido(PASTA, manifestoOriginal);

        _manifestoService
            .Received(1)
            .SalvarManifesto(PASTA, manifestoExpandido);

        _manifestoService
            .Received(1)
            .SalvarManifesto(PASTA_SAIDA, manifestoExpandido);

        _arquivoService
            .Received(1)
            .ExcluirComPrefixo(PASTA_SAIDA, "MeuPacote_", ".cmpkg");

        _zipService
            .Received(1)
            .CompactarZip
            (
                @"C:\origem",
                Arg.Is<List<string>>(l => l.SequenceEqual(arquivos)),
                @"C:\saida\MeuPacote_1_2_3.cmpkg",
                "senha123"
            );

        manifestoOriginal
            .Extras
            .ShouldNotBeNull();

        manifestoOriginal
            .Extras!["develop"]
            .ShouldBe(true);

        manifestoOriginal
            .Versao
            .ShouldBe("1.2.3");
    }

    [Fact]
    public void Empacotar_QuandoVersaoNaoInformada_DeveManterVersaoDoManifesto()
    {
        // Arrange
        var manifestoOriginal = new Manifesto
        {
            Nome = "Pacote",
            Versao = "9.9.9",
            Arquivos =
            []
        };

        var manifestoExpandido = new Manifesto
        {
            Nome = "Pacote",
            Versao = "9.9.9",
            Arquivos =
            [
                new ManifestoArquivo
                {
                    Nome = "manifesto.dat"
                }
            ]
        };

        _fileSystem.AddFile(PASTA + @"\manifesto.dat", new MockFileData("conteudo"));
        _manifestoService
            .LerManifesto(PASTA)
            .Returns(manifestoOriginal);

        _manifestoGeradorService
            .GerarManifestoExpandido(PASTA, manifestoOriginal)
            .Returns(manifestoExpandido);

        // Act
        var resultado2 = _service.Empacotar(PASTA, PASTA_SAIDA);

        // Assert
        resultado2
            .CaminhoPacote
            .ShouldBe(@"C:\saida\Pacote_9_9_9.cmpkg");

        resultado2
            .ArquivosIncluidos
            .ShouldContain(static a => a.CaminhoRelativo == "manifesto.dat");

        manifestoOriginal
            .Versao
            .ShouldBe("9.9.9");
    }

    [Fact]
    public void Empacotar_SetaDevelopFalseQuandoNaoInformado()
    {
        // Arrange
        var manifestoOriginal = new Manifesto
        {
            Nome = "Pacote",
            Versao = "9.9.0",
            Arquivos =
            []
        };

        var manifestoExpandido = new Manifesto
        {
            Nome = "Pacote",
            Versao = "9.9.0",
            Arquivos =
            [
                new ManifestoArquivo
                {
                    Nome = "manifesto.dat"
                }
            ]
        };

        _fileSystem.AddFile(PASTA + @"\manifesto.dat", new MockFileData("conteudo"));

        _manifestoService
            .LerManifesto(PASTA)
            .Returns(manifestoOriginal);

        _manifestoGeradorService
            .GerarManifestoExpandido(PASTA, manifestoOriginal)
            .Returns(manifestoExpandido);

        // Act
        var resultado3 = _service.Empacotar(PASTA, PASTA_SAIDA);

        // Assert
        resultado3
            .CaminhoPacote
            .ShouldBe(@"C:\saida\Pacote_9_9_0.cmpkg");

        manifestoOriginal
            .Extras
            .ShouldNotBeNull();

        manifestoOriginal
            .Extras!["develop"]
            .ShouldBe(false);
    }

    [Fact]
    public void Empacotar_DeveEmitirWarnQuandoArquivosNaoIncluidos()
    {
        // Arrange
        // Cria arquivos na pasta de origem
        _fileSystem.AddFile(@"C:\origem\manifesto.server", new MockFileData("conteudo"));
        _fileSystem.AddFile(@"C:\origem\manifesto.dat", new MockFileData("manifesto dados"));
        _fileSystem.AddFile(@"C:\origem\nao_incluido.txt", new MockFileData("extra"));

        var manifestoOriginal = new Manifesto
        {
            Nome = "Pacote",
            Versao = "1.0.0",
            Arquivos = []
        };

        var manifestoExpandido = new Manifesto
        {
            Nome = "Pacote",
            Versao = "1.0.0",
            Arquivos = [new ManifestoArquivo { Nome = "manifesto.dat" }]
        };

        _manifestoService
            .LerManifesto(PASTA)
            .Returns(manifestoOriginal);

        _manifestoGeradorService
            .GerarManifestoExpandido(PASTA, manifestoOriginal)
            .Returns(manifestoExpandido);

        // Act
        _service.Empacotar(PASTA, PASTA_SAIDA);

        // Assert
        _console.Output.ShouldContain("nao_incluido.txt");
        _console.Output.ShouldNotContain("manifesto.server");
        _console.Output.ShouldContain("WARN");
    }

    [Fact]
    public void Empacotar_ComSiglaEmpresa_DeveGerarNomeArquivoCompativel()
    {
        // Arrange
        var manifestoOriginal = new Manifesto
        {
            Nome = NOME_PACOTE,
            Versao = VERSAO_PACOTE,
            SiglaEmpresa = SIGLA_EMPRESA,
            Arquivos = []
        };

        var manifestoExpandido = new Manifesto
        {
            Nome = NOME_PACOTE,
            Versao = VERSAO_PACOTE,
            SiglaEmpresa = SIGLA_EMPRESA,
            Arquivos =
            [
                new ManifestoArquivo { Nome = "arquivo1.dll" },
                new ManifestoArquivo { Nome = "arquivo2.exe" }
            ]
        };

        _fileSystem.AddDirectory(PASTA_TESTE);
        _fileSystem.AddDirectory(PASTA_SAIDA);
        _fileSystem.AddFile($@"{PASTA_TESTE}\arquivo1.dll", new MockFileData("conteudo1"));
        _fileSystem.AddFile($@"{PASTA_TESTE}\arquivo2.exe", new MockFileData("conteudo2"));

        _manifestoService.LerManifesto(PASTA_TESTE).Returns(manifestoOriginal);
        _manifestoGeradorService.GerarManifestoExpandido(PASTA_TESTE, manifestoOriginal).Returns(manifestoExpandido);

        // Act
        var resultado = _service.Empacotar(PASTA_TESTE, PASTA_SAIDA);

        // Assert
        const string NOME_ARQUIVO_ESPERADO = "COL-TestePacote_1_0_0.cmpkg";
        const string CAMINHO_ESPERADO = $@"{PASTA_SAIDA}\{NOME_ARQUIVO_ESPERADO}";

        resultado.CaminhoPacote.ShouldBe(CAMINHO_ESPERADO);
    }

    [Fact]
    public void Empacotar_SemSiglaEmpresa_DeveGerarNomeArquivoSemPrefixo()
    {
        // Arrange
        var manifestoOriginal = new Manifesto
        {
            Nome = NOME_PACOTE,
            Versao = VERSAO_PACOTE,
            Arquivos = []
        };

        var manifestoExpandido = new Manifesto
        {
            Nome = NOME_PACOTE,
            Versao = VERSAO_PACOTE,
            Arquivos =
            [
                new ManifestoArquivo { Nome = "arquivo1.dll" }
            ]
        };

        _fileSystem.AddDirectory(PASTA_TESTE);
        _fileSystem.AddDirectory(PASTA_SAIDA);
        _fileSystem.AddFile($@"{PASTA_TESTE}\arquivo1.dll", new MockFileData("conteudo1"));

        _manifestoService.LerManifesto(PASTA_TESTE).Returns(manifestoOriginal);
        _manifestoGeradorService.GerarManifestoExpandido(PASTA_TESTE, manifestoOriginal).Returns(manifestoExpandido);

        // Act
        var resultado = _service.Empacotar(PASTA_TESTE, PASTA_SAIDA);

        // Assert
        const string NOME_ARQUIVO_ESPERADO = "TestePacote_1_0_0.cmpkg";
        const string CAMINHO_ESPERADO = $@"{PASTA_SAIDA}\{NOME_ARQUIVO_ESPERADO}";

        resultado.CaminhoPacote.ShouldBe(CAMINHO_ESPERADO);
    }

    [Fact]
    public void Empacotar_QuandoPastaScriptsInformada_DeveCopiarArquivosEAdicionarAoManifesto()
    {
        // Arrange
        const string PASTA_SCRIPTS = @"C:\scripts";

        _fileSystem.AddDirectory(PASTA_SCRIPTS);
        _fileSystem.AddFile(@"C:\scripts\script1_scripts.zip", new MockFileData("conteudo script 1"));
        _fileSystem.AddFile(@"C:\scripts\script2_scripts_v2.zip", new MockFileData("conteudo script 2"));
        _fileSystem.AddDirectory(PASTA_TESTE);
        _fileSystem.AddFile($@"{PASTA_TESTE}\manifesto.dat", new MockFileData("manifesto dados"));

        var manifestoOriginal = new Manifesto
        {
            Nome = NOME_PACOTE,
            Versao = VERSAO_PACOTE,
            SiglaEmpresa = SIGLA_EMPRESA,
            Arquivos = []
        };

        var manifestoExpandido = new Manifesto
        {
            Nome = NOME_PACOTE,
            Versao = VERSAO_PACOTE,
            SiglaEmpresa = SIGLA_EMPRESA,
            Arquivos = [new ManifestoArquivo { Nome = "manifesto.dat" }]
        };

        _manifestoService.LerManifesto(PASTA_TESTE).Returns(manifestoOriginal);
        _manifestoGeradorService.GerarManifestoExpandido(PASTA_TESTE, Arg.Is<Manifesto>(static m => m.Arquivos.Count >= 2)).Returns(manifestoExpandido);

        // Act
        var resultado = _service.Empacotar(PASTA_TESTE, PASTA_SAIDA, pastaScripts: PASTA_SCRIPTS);

        // Assert
        resultado.ShouldNotBeNull();
        _fileSystem.File.Exists(@"C:\teste\script1_scripts.zip").ShouldBeTrue();
        _fileSystem.File.Exists(@"C:\teste\script2_scripts_v2.zip").ShouldBeTrue();

        _manifestoService.Received(1).LerManifesto(PASTA_TESTE);

        _manifestoGeradorService.Received(1).GerarManifestoExpandido
        (
            PASTA_TESTE, Arg.Is<Manifesto>
            (
                static m =>
                    m.Arquivos.Any(static a => a.Nome == "script1_scripts.zip" && a.Destino == "scripts") &&
                    m.Arquivos.Any(static a => a.Nome == "script2_scripts_v2.zip" && a.Destino == "scripts")
            )
        );
    }

    [Fact]
    public void Empacotar_QuandoPastaScriptsNaoExiste_DeveLancarDirectoryNotFoundException()
    {
        // Arrange
        const string PASTA_SCRIPTS = @"C:\scripts_nao_existe";

        var manifestoOriginal = new Manifesto
        {
            Nome = NOME_PACOTE,
            Versao = VERSAO_PACOTE,
            SiglaEmpresa = SIGLA_EMPRESA,
            Arquivos = []
        };

        _manifestoService.LerManifesto(PASTA_TESTE).Returns(manifestoOriginal);

        // Act & Assert
        var exception = Should.Throw<DirectoryNotFoundException>(
            () => _service.Empacotar(PASTA_TESTE, PASTA_SAIDA, pastaScripts: PASTA_SCRIPTS));

        exception.Message.ShouldContain("A pasta de scripts não foi encontrada");
        exception.Message.ShouldContain(PASTA_SCRIPTS);
    }

    [Fact]
    public void Empacotar_QuandoPastaScriptsSemArquivos_DeveLancarInvalidOperationException()
    {
        // Arrange
        const string PASTA_SCRIPTS = @"C:\scripts_vazia";

        _fileSystem.AddDirectory(PASTA_SCRIPTS);
        _fileSystem.AddFile(@"C:\scripts_vazia\arquivo_comum.txt", new MockFileData("conteudo comum"));

        var manifestoOriginal = new Manifesto
        {
            Nome = NOME_PACOTE,
            Versao = VERSAO_PACOTE,
            SiglaEmpresa = SIGLA_EMPRESA,
            Arquivos = []
        };

        _manifestoService.LerManifesto(PASTA_TESTE).Returns(manifestoOriginal);

        // Act & Assert
        var exception = Should.Throw<InvalidOperationException>(
            () => _service.Empacotar(PASTA_TESTE, PASTA_SAIDA, pastaScripts: PASTA_SCRIPTS));

        exception.Message.ShouldContain("Nenhum arquivo de script encontrado na pasta");
        exception.Message.ShouldContain(PASTA_SCRIPTS);
    }

    [Fact]
    public void Empacotar_QuandoArquivoScriptJaExiste_DeveExibirWarningESobrescrever()
    {
        // Arrange
        const string PASTA_SCRIPTS = @"C:\scripts";

        _fileSystem.AddDirectory(PASTA_SCRIPTS);
        _fileSystem.AddDirectory(PASTA_TESTE);
        _fileSystem.AddFile(@"C:\scripts\script_scripts.zip", new MockFileData("conteudo novo"));
        _fileSystem.AddFile(@"C:\teste\script_scripts.zip", new MockFileData("conteudo antigo"));
        _fileSystem.AddFile($@"{PASTA_TESTE}\manifesto.dat", new MockFileData("manifesto dados"));

        var manifestoOriginal = new Manifesto
        {
            Nome = NOME_PACOTE,
            Versao = VERSAO_PACOTE,
            SiglaEmpresa = SIGLA_EMPRESA,
            Arquivos = []
        };

        var manifestoExpandido = new Manifesto
        {
            Nome = NOME_PACOTE,
            Versao = VERSAO_PACOTE,
            SiglaEmpresa = SIGLA_EMPRESA,
            Arquivos = [new ManifestoArquivo { Nome = "manifesto.dat" }]
        };

        _manifestoService.LerManifesto(PASTA_TESTE).Returns(manifestoOriginal);
        _manifestoGeradorService.GerarManifestoExpandido(PASTA_TESTE, Arg.Any<Manifesto>()).Returns(manifestoExpandido);

        // Act
        var resultado = _service.Empacotar(PASTA_TESTE, PASTA_SAIDA, pastaScripts: PASTA_SCRIPTS);

        // Assert
        resultado.ShouldNotBeNull();
        _console.Output.ShouldContain("WARN");
        _console.Output.ShouldContain("Arquivo de script será sobrescrito");
        _console.Output.ShouldContain("script_scripts.zip");

        var conteudoArquivo = _fileSystem.File.ReadAllText(@"C:\teste\script_scripts.zip");
        conteudoArquivo.ShouldBe("conteudo novo");
    }

    [Fact]
    public void Empacotar_QuandoManifestoComArquivosVaziosEApenasPastaScripts_DeveGerarPacoteApenasComScripts()
    {
        // Arrange
        const string PASTA_SCRIPTS = @"C:\scripts";

        _fileSystem.AddDirectory(PASTA_SCRIPTS);
        _fileSystem.AddDirectory(PASTA_TESTE);
        _fileSystem.AddFile(@"C:\scripts\instalacao_scripts.zip", new MockFileData("script instalacao"));
        _fileSystem.AddFile(@"C:\scripts\backup_scripts_v1.zip", new MockFileData("script backup"));
        _fileSystem.AddFile($@"{PASTA_TESTE}\manifesto.dat", new MockFileData("manifesto dados"));

        var manifestoOriginal = new Manifesto
        {
            Nome = NOME_PACOTE,
            Versao = VERSAO_PACOTE,
            SiglaEmpresa = SIGLA_EMPRESA,
            Arquivos = [] // Manifesto sem arquivos, apenas scripts serão incluídos
        };

        var manifestoExpandido = new Manifesto
        {
            Nome = NOME_PACOTE,
            Versao = VERSAO_PACOTE,
            SiglaEmpresa = SIGLA_EMPRESA,
            Arquivos =
            [
                new ManifestoArquivo { Nome = "manifesto.dat" },
                new ManifestoArquivo { Nome = "instalacao_scripts.zip", Destino = "scripts" },
                new ManifestoArquivo { Nome = "backup_scripts_v1.zip", Destino = "scripts" }
            ]
        };

        _manifestoService.LerManifesto(PASTA_TESTE).Returns(manifestoOriginal);

        _manifestoGeradorService.GerarManifestoExpandido(PASTA_TESTE, Arg.Is<Manifesto>(static m =>
            m.Arquivos.Count == 2 && // Apenas os 2 scripts adicionados
            m.Arquivos.All(static a => a.Nome!.Contains("scripts") || a.Nome == "manifesto.dat")
        )).Returns(manifestoExpandido);

        // Act
        var resultado = _service.Empacotar(PASTA_TESTE, PASTA_SAIDA, pastaScripts: PASTA_SCRIPTS);

        // Assert
        resultado.ShouldNotBeNull();
        resultado.ArquivosIncluidos.ShouldContain(static a => a.CaminhoRelativo == "manifesto.dat");
        resultado.ArquivosIncluidos.ShouldContain(static a => a.CaminhoRelativo == "instalacao_scripts.zip");
        resultado.ArquivosIncluidos.ShouldContain(static a => a.CaminhoRelativo == "backup_scripts_v1.zip");
        resultado.ArquivosIncluidos.Count.ShouldBe(3); // Apenas manifesto.dat + 2 scripts

        // Verifica se os arquivos foram copiados para a pasta de teste
        _fileSystem.File.Exists(@"C:\teste\instalacao_scripts.zip").ShouldBeTrue();
        _fileSystem.File.Exists(@"C:\teste\backup_scripts_v1.zip").ShouldBeTrue();

        // Verifica se o manifesto original foi modificado com os scripts
        _manifestoGeradorService.Received(1).GerarManifestoExpandido(PASTA_TESTE, Arg.Is<Manifesto>(static m =>
            m.Arquivos.Any(static a => a.Nome == "instalacao_scripts.zip" && a.Destino == "scripts") &&
            m.Arquivos.Any(static a => a.Nome == "backup_scripts_v1.zip" && a.Destino == "scripts")
        ));
    }

    [Fact]
    public void Empacotar_QuandoPastaScriptsIgualPastaOrigem_NaoDeveCopiarArquivos()
    {
        // Arrange
        const string PASTA_MESMA = @"C:\mesma-pasta";

        _fileSystem.AddDirectory(PASTA_MESMA);
        _fileSystem.AddFile(@"C:\mesma-pasta\script1_scripts.zip", new MockFileData("script 1"));
        _fileSystem.AddFile(@"C:\mesma-pasta\script2_scripts.zip", new MockFileData("script 2"));
        _fileSystem.AddFile(@"C:\mesma-pasta\manifesto.dat", new MockFileData("manifesto dados"));

        var manifestoOriginal = new Manifesto
        {
            Nome = NOME_PACOTE,
            Versao = VERSAO_PACOTE,
            SiglaEmpresa = SIGLA_EMPRESA,
            Arquivos = []
        };

        var manifestoExpandido = new Manifesto
        {
            Nome = NOME_PACOTE,
            Versao = VERSAO_PACOTE,
            SiglaEmpresa = SIGLA_EMPRESA,
            Arquivos = [new ManifestoArquivo { Nome = "manifesto.dat" }]
        };

        _manifestoService.LerManifesto(PASTA_MESMA).Returns(manifestoOriginal);
        _manifestoGeradorService.GerarManifestoExpandido(PASTA_MESMA, Arg.Any<Manifesto>()).Returns(manifestoExpandido);

        // Act
        var resultado = _service.Empacotar(PASTA_MESMA, PASTA_SAIDA, pastaScripts: PASTA_MESMA);

        // Assert
        resultado.ShouldNotBeNull();
        _console.Output.ShouldContain("INFO");
        _console.Output.ShouldContain("Pasta de scripts é igual à pasta de origem");

        // Verifica que os arquivos continuam existindo (não foram "copiados")
        _fileSystem.File.Exists(@"C:\mesma-pasta\script1_scripts.zip").ShouldBeTrue();
        _fileSystem.File.Exists(@"C:\mesma-pasta\script2_scripts.zip").ShouldBeTrue();

        // Verifica que os scripts foram adicionados ao manifesto mesmo assim
        _manifestoGeradorService.Received(1).GerarManifestoExpandido
        (
            PASTA_MESMA,
            Arg.Is<Manifesto>
            (
                static m => m.Arquivos.Any(static a => a.Nome == "script1_scripts.zip" && a.Destino == "scripts")
                    && m.Arquivos.Any(static a => a.Nome == "script2_scripts.zip" && a.Destino == "scripts")
            )
        );
    }
}
