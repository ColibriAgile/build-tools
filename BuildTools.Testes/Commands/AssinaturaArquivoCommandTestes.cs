using System.CommandLine;
using System.Diagnostics.CodeAnalysis;
using BuildTools.Commands;
using BuildTools.Services;
using Spectre.Console.Testing;

namespace BuildTools.Testes.Commands;

[ExcludeFromCodeCoverage]
public sealed class AssinaturaArquivoCommandTestes
{
    private readonly TestConsole _console = new();
    private readonly IAssinadorArquivo _assinadorArquivo = Substitute.For<IAssinadorArquivo>();
    private readonly RootCommand _rootCommand = new("Colibri BuildTools - Assinatura de arquivos");
    private readonly Option<string> _resumoOption = new("--resumo", "-r") { Recursive = true };
    private readonly Option<bool> _semCorOption = new("--sem-cor", "-sc") { Recursive = true };
    private readonly Option<bool> _silenciosoOption = new("--silencioso", "-sl") { Recursive = true };

    private readonly string ARQUIVO_TESTE;
    private readonly string ARQUIVO_INVALIDO;
    private readonly string ARQUIVO_INEXISTENTE;

    public AssinaturaArquivoCommandTestes()
    {
        var cmd = new AssinaturaArquivoCommand(_silenciosoOption, _semCorOption, _resumoOption, new AssinaturaArquivoService(_assinadorArquivo), _console);
        _rootCommand.Add(_resumoOption);
        _rootCommand.Add(_silenciosoOption);
        _rootCommand.Add(_semCorOption);
        _rootCommand.Add(cmd);

        // Criar arquivos temporários para teste
        var tempDir = Path.GetTempPath();
        ARQUIVO_TESTE = Path.Combine(tempDir, "arquivo_teste.exe");
        ARQUIVO_INVALIDO = Path.Combine(tempDir, "arquivo_invalido.txt");
        ARQUIVO_INEXISTENTE = Path.Combine(tempDir, "naoexiste.exe");

        // Simula que os arquivos existem
        File.WriteAllText(ARQUIVO_TESTE, new string('x', 2048));
        File.WriteAllText(ARQUIVO_INVALIDO, "teste");
    }

    [Fact]
    public void Handle_QuandoArquivoNaoExiste_DeveRetornarErro()
    {
        // Arrange & Act
        var result = _rootCommand.Parse([
            "assinar",
            ARQUIVO_INEXISTENTE
        ]).Invoke();

        // Assert
        result.ShouldBe(1);
        _console.Output.ShouldContain("Arquivo não encontrado");
    }

    [Fact]
    public void Handle_QuandoArquivoNaoEExe_DeveRetornarErro()
    {
        // Arrange & Act
        var result = _rootCommand.Parse([
            "assinar",
            ARQUIVO_INVALIDO
        ]).Invoke();

        // Assert
        result.ShouldBe(1);
        _console.Output.ShouldContain("Arquivo deve ter extensão .exe");
    }

    [Fact]
    public void Handle_QuandoAssinaturaComSucesso_DeveRetornarSucesso()
    {
        // Arrange
        _assinadorArquivo.AssinarArquivo(ARQUIVO_TESTE, false).Returns(true);

        // Act
        var result = _rootCommand.Parse([
            "assinar",
            ARQUIVO_TESTE
        ]).Invoke();

        // Assert
        result.ShouldBe(0);
        _console.Output.ShouldContain("SUCCESS");
        _assinadorArquivo.Received(1).AssinarArquivo(ARQUIVO_TESTE, false);
    }

    [Fact]
    public void Handle_QuandoAssinaturaComForcaReAssinatura_DevePassarParametroCorretamente()
    {
        // Arrange
        _assinadorArquivo.AssinarArquivo(ARQUIVO_TESTE, true).Returns(true);

        // Act
        var result = _rootCommand.Parse([
            "assinar",
            ARQUIVO_TESTE,
            "--forcar"
        ]).Invoke();

        // Assert
        result.ShouldBe(0);
        _assinadorArquivo.Received(1).AssinarArquivo(ARQUIVO_TESTE, true);
    }

    [Fact]
    public void Handle_QuandoValidacaoComSucesso_DeveRetornarSucesso()
    {
        // Arrange
        _assinadorArquivo.ValidarArquivo(ARQUIVO_TESTE).Returns(true);

        // Act
        var result = _rootCommand.Parse([
            "assinar",
            ARQUIVO_TESTE,
            "--validar"
        ]).Invoke();

        // Assert
        result.ShouldBe(0);
        _console.Output.ShouldContain("SUCCESS");
        _console.Output.ShouldContain("Validação");
        _assinadorArquivo.Received(1).ValidarArquivo(ARQUIVO_TESTE);
    }

    [Fact]
    public void Handle_QuandoValidacaoFalha_DeveRetornarErro()
    {
        // Arrange
        _assinadorArquivo.ValidarArquivo(ARQUIVO_TESTE).Returns(false);

        // Act
        var result = _rootCommand.Parse([
            "assinar",
            ARQUIVO_TESTE,
            "--validar"
        ]).Invoke();

        // Assert
        result.ShouldBe(1);
        _console.Output.ShouldContain("ERROR");
        _console.Output.ShouldContain("não possui assinatura válida");
    }

    [Fact]
    public void Handle_QuandoAssinaturaFalha_DeveRetornarErro()
    {
        // Arrange
        _assinadorArquivo.AssinarArquivo(ARQUIVO_TESTE, false).Returns(false);
        _assinadorArquivo.ValidarArquivo(ARQUIVO_TESTE).Returns(false);

        // Act
        var result = _rootCommand.Parse([
            "assinar",
            ARQUIVO_TESTE
        ]).Invoke();

        // Assert
        result.ShouldBe(1);
        _console.Output.ShouldContain("ERROR");
    }

    [Fact]
    public void Handle_QuandoArquivoJaAssinadoSemForcar_DeveRetornarErroComMensagemApropriada()
    {
        // Arrange
        _assinadorArquivo.AssinarArquivo(ARQUIVO_TESTE, false).Returns(false);
        _assinadorArquivo.ValidarArquivo(ARQUIVO_TESTE).Returns(true);

        // Act
        var result = _rootCommand.Parse([
            "assinar",
            ARQUIVO_TESTE
        ]).Invoke();

        // Assert
        result.ShouldBe(1);
        _console.Output.ShouldContain("já está assinado");
        _console.Output.ShouldContain("Use --forcar");
    }

    [Fact]
    public void Handle_QuandoModoSilencioso_NaoDeveExibirMensagens()
    {
        // Arrange
        _assinadorArquivo.AssinarArquivo(ARQUIVO_TESTE, false).Returns(true);

        // Act
        var result = _rootCommand.Parse([
            "assinar",
            ARQUIVO_TESTE,
            "--silencioso"
        ]).Invoke();

        // Assert
        result.ShouldBe(0);
        _console.Output.ShouldBeEmpty();
    }

    [Fact]
    public void Handle_QuandoResumoConsole_DeveExibirResumoConsole()
    {
        // Arrange
        _assinadorArquivo.AssinarArquivo(ARQUIVO_TESTE, false).Returns(true);

        // Act
        var result = _rootCommand.Parse([
            "assinar",
            ARQUIVO_TESTE,
            "--resumo",
            "console"
        ]).Invoke();

        // Assert
        result.ShouldBe(0);
        _console.Output.ShouldContain("Propriedade");
        _console.Output.ShouldContain("Valor");
        _console.Output.ShouldContain("Arquivo");
        _console.Output.ShouldContain("Operação");
    }

    [Fact]
    public void Handle_QuandoResumoMarkdown_DeveExibirResumoMarkdown()
    {
        // Arrange
        _assinadorArquivo.ValidarArquivo(ARQUIVO_TESTE).Returns(true);

        // Act
        var result = _rootCommand.Parse([
            "assinar",
            ARQUIVO_TESTE,
            "--validar",
            "--resumo",
            "markdown"
        ]).Invoke();

        // Assert
        result.ShouldBe(0);
        _console.Output.ShouldContain("# Relatório de Assinatura de Arquivo");
        _console.Output.ShouldContain("✅ Validação de Arquivo");
        _console.Output.ShouldContain("| **Arquivo** |");
    }

    [Fact]
    public void Handle_QuandoExcecaoOcorre_DeveRetornarErro()
    {
        // Arrange
        _assinadorArquivo.When(x => x.AssinarArquivo(Arg.Any<string>(), Arg.Any<bool>()))
                        .Do(_ => throw new InvalidOperationException("Erro de teste"));

        // Act
        var result = _rootCommand.Parse([
            "assinar",
            ARQUIVO_TESTE
        ]).Invoke();

        // Assert
        result.ShouldBe(1);
        _console.Output.ShouldContain("ERROR");
        _console.Output.ShouldContain("Erro de teste");
    }

    [Fact]
    public void Handle_QuandoSemCor_DeveDesabilitarCores()
    {
        // Arrange
        _assinadorArquivo.AssinarArquivo(ARQUIVO_TESTE, false).Returns(true);

        // Act
        var result = _rootCommand.Parse([
            "assinar",
            ARQUIVO_TESTE,
            "--sem-cor"
        ]).Invoke();

        // Assert
        result.ShouldBe(0);
        _console.Profile.Capabilities.Ansi.ShouldBeFalse();
    }
}
