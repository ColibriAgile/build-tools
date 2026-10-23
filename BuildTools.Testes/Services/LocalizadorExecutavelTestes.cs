using System.Diagnostics.CodeAnalysis;
using System.IO.Abstractions.TestingHelpers;
using BuildTools.Services;

namespace BuildTools.Testes.Services;

/// <summary>
/// Testes para a classe <see cref="LocalizadorExecutavel"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class LocalizadorExecutavelTestes
{
    private readonly MockFileSystem _fileSystem = new();
    private readonly IVariaveisAmbiente _variaveis = Substitute.For<IVariaveisAmbiente>();
    private readonly LocalizadorExecutavel _localizador;

    public LocalizadorExecutavelTestes()
    {
        _variaveis.Obter("PATH").Returns(@"C:\vazia;""C:\npm global"";C:\local\bin");
        _variaveis.Obter("PATHEXT").Returns(".COM;.EXE;.BAT;.CMD");
        _fileSystem.AddDirectory(@"C:\vazia");
        _localizador = new LocalizadorExecutavel(_variaveis, _fileSystem);
    }

    [Fact]
    public void Localizar_ComExeECmdEmPastasDiferentes_DeveDevolverOPrimeiroNaOrdemDoPath()
    {
        // Arrange
        _fileSystem.AddFile(@"C:\npm global\claude.cmd", new MockFileData("@echo off"));
        _fileSystem.AddFile(@"C:\local\bin\claude.exe", new MockFileData("exe"));

        // Act & Assert
        _localizador.Localizar("claude").ShouldBe(@"C:\npm global\claude.cmd");
    }

    [Fact]
    public void Localizar_NaMesmaPasta_DevePreferirAOrdemDoPathext()
    {
        // Arrange
        _fileSystem.AddFile(@"C:\local\bin\codex.cmd", new MockFileData("cmd"));
        _fileSystem.AddFile(@"C:\local\bin\codex.exe", new MockFileData("exe"));

        // Act & Assert
        _localizador.Localizar("codex").ShouldBe(@"C:\local\bin\codex.exe");
    }

    [Fact]
    public void Localizar_SemPathextDefinido_DeveUsarAsExtensoesPadrao()
    {
        // Arrange
        _variaveis.Obter("PATHEXT").Returns((string?)null);
        _fileSystem.AddFile(@"C:\local\bin\claude.exe", new MockFileData("exe"));

        // Act & Assert
        _localizador.Localizar("claude").ShouldBe(@"C:\local\bin\claude.exe");
    }

    [Fact]
    public void Localizar_SemOExecutavel_DeveDevolverNulo()
    {
        // Act & Assert
        _localizador.Localizar("codex").ShouldBeNull();
    }
}
