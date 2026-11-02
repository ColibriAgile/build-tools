using System.Diagnostics.CodeAnalysis;
using System.IO.Abstractions.TestingHelpers;
using BuildTools.Models;
using BuildTools.Services;

namespace BuildTools.Testes.Services;

/// <summary>
/// Testes para a classe <see cref="AnalisadorScriptsService"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class AnalisadorScriptsServiceTestes
{
    private const string PASTA = @"C:\scripts";

    private readonly MockFileSystem _fileSystem = new();
    private readonly AnalisadorScriptsService _analisador;

    public AnalisadorScriptsServiceTestes()
    {
        _fileSystem.AddDirectory(PASTA);
        _analisador = new AnalisadorScriptsService(_fileSystem);
    }

    private void Adicionar(string relativo, string conteudo = "select 1;")
        => _fileSystem.AddFile(Path.Combine(PASTA, relativo), new MockFileData(conteudo));

    [Fact]
    public void Analisar_ComZipsProntos_DeveIndicarZipPronto()
    {
        // Arrange
        Adicionar("_scripts01.zip", "zip");
        Adicionar(@"01Base\a.sql");

        // Act
        var analise = _analisador.Analisar(PASTA);

        // Assert
        analise.Modo.ShouldBe(ModoScripts.ZipPronto);
        analise.Zips.ShouldBe(["_scripts01.zip"]);
        analise.Problemas.ShouldBeEmpty();
    }

    [Fact]
    public void Analisar_ComConfigNaRaizEScripts_DeveIndicarBrutoSemProblemas()
    {
        // Arrange
        Adicionar("config.json", "{}");
        Adicionar(@"v1\a.sql");
        Adicionar(@"v1\b.migration");

        // Act
        var analise = _analisador.Analisar(PASTA);

        // Assert
        analise.Modo.ShouldBe(ModoScripts.Bruto);
        analise.ConfigJson.ShouldBe(EstadoConfigJson.Valido);
        analise.Problemas.ShouldBeEmpty();
    }

    [Fact]
    public void Analisar_ComSubpastas_DeveClassificarCadaUmaSemCriarArquivos()
    {
        // Arrange
        Adicionar(@"01Base\config.json", "{}");
        Adicionar(@"01Base\a.sql");
        Adicionar(@"01Base\b.sql");
        Adicionar(@"02Extras\c.sql");
        Adicionar(@"Docs\d.sql");
        var arquivosAntes = _fileSystem.AllFiles.Count();

        // Act
        var analise = _analisador.Analisar(PASTA);

        // Assert
        analise.Modo.ShouldBe(ModoScripts.Bruto);
        analise.ConfigJson.ShouldBe(EstadoConfigJson.Ausente);
        analise.Subpastas.ShouldBe
        (
            [
                new SubpastaScripts("01Base", true, EstadoConfigJson.Valido, 2),
                new SubpastaScripts("02Extras", false, EstadoConfigJson.Ausente, 1),
                new SubpastaScripts("Docs", false, EstadoConfigJson.Ausente, 1)
            ]
        );
        analise.Problemas.ShouldContain(static p => p.Contains("'02Extras'") && p.Contains("config.json"));
        analise.Problemas.ShouldContain(static p => p.Contains("'Docs'") && p.Contains("2 dígitos"));
        _fileSystem.AllFiles.Count().ShouldBe(arquivosAntes);
    }

    [Fact]
    public void Analisar_ComConfigInvalidoNaRaiz_DeveApontarOProblema()
    {
        // Arrange
        Adicionar("config.json", "{ inválido");
        Adicionar("a.sql");

        // Act
        var analise = _analisador.Analisar(PASTA);

        // Assert
        analise.ConfigJson.ShouldBe(EstadoConfigJson.Invalido);
        analise.Problemas.ShouldHaveSingleItem().ShouldContain("não é JSON válido");
    }

    [Fact]
    public void Analisar_ComPastaSemScripts_DeveIndicarInvalido()
    {
        // Arrange
        Adicionar("leia-me.txt", "nada");

        // Act
        var analise = _analisador.Analisar(PASTA);

        // Assert
        analise.Modo.ShouldBe(ModoScripts.Invalido);
        analise.Problemas.ShouldHaveSingleItem();
    }

    [Fact]
    public void Analisar_ComPastaInexistente_DeveFalhar()
    {
        // Act & Assert
        Should.Throw<DirectoryNotFoundException>(() => _analisador.Analisar(@"C:\nao-existe"));
    }
}
