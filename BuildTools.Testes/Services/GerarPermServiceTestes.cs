using BuildTools.Services;
using System.Diagnostics.CodeAnalysis;
using System.IO.Abstractions.TestingHelpers;

namespace BuildTools.Testes.Services;

[ExcludeFromCodeCoverage]
public sealed class GerarPermServiceTestes
{
    private readonly ICriptografiaService _criptografiaService = Substitute.For<ICriptografiaService>();
    private readonly MockFileSystem _fileSystem = new();
    private readonly GerarPermService _service;

    public GerarPermServiceTestes()
    {
        _service = new GerarPermService(_criptografiaService, _fileSystem);
    }

    [Fact]
    public void GerarArquivosPerm_QuandoOrigemEhNull_DeveLancarArgumentException()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() => _service.GerarArquivosPerm(null!, "chave"));
        ex.ParamName.ShouldBe("origem");
    }

    [Fact]
    public void GerarArquivosPerm_QuandoChaveEhNull_DeveLancarArgumentException()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentNullException>(() => _service.GerarArquivosPerm("origem", null!));
        ex.ParamName.ShouldBe("chave");
    }

    [Fact]
    public void GerarArquivosPerm_QuandoNenhumArquivoYmlEncontrado_DeveLancarFileNotFoundException()
    {
        // Arrange
        _fileSystem.AddFile(@"C:\teste\arquivo.txt", "conteúdo");

        // Act & Assert
        var ex = Assert.Throws<FileNotFoundException>(() => _service.GerarArquivosPerm(@"C:\teste", "chave"));
        ex.Message.ShouldContain("Nenhum arquivo .yml válido foi encontrado");
    }

    [Fact]
    public void GerarArquivosPerm_QuandoArquivoEspecificoNaoEhYml_DeveLancarArgumentException()
    {
        // Arrange
        _fileSystem.AddFile(@"C:\teste\arquivo.txt", "conteúdo");

        // Act & Assert
        var ex = Assert.Throws<ArgumentException>(() => _service.GerarArquivosPerm(@"C:\teste\arquivo.txt", "chave"));
        ex.Message.ShouldContain("deve ter extensão .yml");
    }

    [Fact]
    public void GerarArquivosPerm_QuandoArquivoYmlValido_DeveGerarArquivoPerm()
    {
        // Arrange
        const string conteudoYml = "chave: valor\noutro: item";
        const string conteudoCriptografado = "YWJjZGVmZ2hpams=";
        
        _fileSystem.AddFile(@"C:\teste\config.yml", conteudoYml);
        _fileSystem.AddDirectory(@"C:\saida");
        
        _criptografiaService.CriptografarAes(conteudoYml, "minha-chave")
            .Returns(conteudoCriptografado);

        // Act
        var resultado = _service.GerarArquivosPerm(@"C:\teste\config.yml", "minha-chave", @"C:\saida");

        // Assert
        resultado.ShouldNotBeNull();
        resultado.pastaDestino.ShouldBe(@"C:\saida");
        resultado.arquivosProcessados.Count.ShouldBe(1);
        
        var arquivo = resultado.arquivosProcessados.First();
        arquivo.ArquivoOriginal.ShouldBe(@"C:\teste\config.yml");
        arquivo.ArquivoPerm.ShouldBe(@"C:\saida\config.perm");
        arquivo.TamanhoBytes.ShouldBeGreaterThan(0);
        
        _fileSystem.File.Exists(@"C:\saida\config.perm").ShouldBeTrue();
        _fileSystem.File.ReadAllText(@"C:\saida\config.perm").ShouldBe(conteudoCriptografado);
    }

    [Fact]
    public void GerarArquivosPerm_QuandoMascaraComMultiplosArquivos_DeveProcessarTodos()
    {
        // Arrange
        _fileSystem.AddFile(@"C:\teste\config1.yml", "config: 1");
        _fileSystem.AddFile(@"C:\teste\config2.yml", "config: 2");
        _fileSystem.AddFile(@"C:\teste\config.txt", "ignorar");
        _fileSystem.AddDirectory(@"C:\saida");
        
        _criptografiaService.CriptografarAes(Arg.Any<string>(), "chave")
            .Returns("criptografado");

        // Act
        var resultado = _service.GerarArquivosPerm(@"C:\teste\*.yml", "chave", @"C:\saida");

        // Assert
        resultado.arquivosProcessados.Count.ShouldBe(2);
        resultado.arquivosProcessados.ShouldContain(a => a.ArquivoOriginal.Contains("config1.yml"));
        resultado.arquivosProcessados.ShouldContain(a => a.ArquivoOriginal.Contains("config2.yml"));
        
        _fileSystem.File.Exists(@"C:\saida\config1.perm").ShouldBeTrue();
        _fileSystem.File.Exists(@"C:\saida\config2.perm").ShouldBeTrue();
    }

    [Fact]
    public void GerarArquivosPerm_QuandoDestinoNaoInformado_DeveUsarDiretorioAtual()
    {
        // Arrange
        _fileSystem.AddFile(@"C:\teste\config.yml", "conteudo");
        _fileSystem.Directory.SetCurrentDirectory(@"C:\atual");
        
        _criptografiaService.CriptografarAes(Arg.Any<string>(), Arg.Any<string>())
            .Returns("criptografado");

        // Act
        var resultado = _service.GerarArquivosPerm(@"C:\teste\config.yml", "chave");

        // Assert
        resultado.pastaDestino.ShouldBe(@"C:\atual");
        _fileSystem.File.Exists(@"C:\atual\config.perm").ShouldBeTrue();
    }

    [Fact]
    public void GerarArquivosPerm_QuandoPastaDestinoNaoExiste_DeveCriarPasta()
    {
        // Arrange
        _fileSystem.AddFile(@"C:\teste\config.yml", "conteudo");
        
        _criptografiaService.CriptografarAes(Arg.Any<string>(), Arg.Any<string>())
            .Returns("criptografado");

        // Act
        var resultado = _service.GerarArquivosPerm(@"C:\teste\config.yml", "chave", @"C:\nova-pasta");

        // Assert
        _fileSystem.Directory.Exists(@"C:\nova-pasta").ShouldBeTrue();
        resultado.pastaDestino.ShouldBe(@"C:\nova-pasta");
    }

    [Fact]
    public void GerarArquivosPerm_QuandoCriptografiaFalha_DeveLancarInvalidOperationException()
    {
        // Arrange
        _fileSystem.AddFile(@"C:\teste\config.yml", "conteudo");
        _fileSystem.AddDirectory(@"C:\saida");
        
        _criptografiaService.CriptografarAes(Arg.Any<string>(), Arg.Any<string>())
            .Returns((string?)null);

        // Act & Assert
        var ex = Assert.Throws<InvalidOperationException>(() => 
            _service.GerarArquivosPerm(@"C:\teste\config.yml", "chave", @"C:\saida"));
        
        ex.Message.ShouldContain("Falha ao criptografar o arquivo");
    }

    [Fact]
    public void GerarArquivosPerm_QuandoDiretorioComoOrigem_DeveProcessarTodosYmlsDaPasta()
    {
        // Arrange
        _fileSystem.AddFile(@"C:\teste\arquivo1.yml", "content1");
        _fileSystem.AddFile(@"C:\teste\arquivo2.yml", "content2");
        _fileSystem.AddFile(@"C:\teste\ignorar.txt", "ignorar");
        _fileSystem.AddDirectory(@"C:\saida");
        
        _criptografiaService.CriptografarAes(Arg.Any<string>(), Arg.Any<string>())
            .Returns("criptografado");

        // Act
        var resultado = _service.GerarArquivosPerm(@"C:\teste", "chave", @"C:\saida");

        // Assert
        resultado.arquivosProcessados.Count.ShouldBe(2);
        _fileSystem.File.Exists(@"C:\saida\arquivo1.perm").ShouldBeTrue();
        _fileSystem.File.Exists(@"C:\saida\arquivo2.perm").ShouldBeTrue();
    }
}
