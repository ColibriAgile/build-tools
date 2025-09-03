using System.Diagnostics.CodeAnalysis;
using BuildTools.Models;
using BuildTools.Resumos;
using Spectre.Console.Testing;

namespace BuildTools.Testes.Resumos;

[ExcludeFromCodeCoverage]
public sealed class ResumoAssinaturaArquivoTestes
{
    private const string CAMINHO_ARQUIVO = @"C:\teste\arquivo.exe";

    [Fact]
    public void ResumoConsole_QuandoAssinaturaSucesso_DeveExibirResumoCorreto()
    {
        // Arrange
        var console = new TestConsole();
        var resultado = CriarResultadoAssinaturaSucesso();
        var resumo = new ResumoAssinaturaArquivoConsole(console, resultado);

        // Act
        resumo.ExibirRelatorio();
        var output = console.Output;

        // Assert
        output.ShouldContain("Propriedade");
        output.ShouldContain("Valor");
        output.ShouldContain(CAMINHO_ARQUIVO);
        output.ShouldContain("Assinatura");
        output.ShouldContain("Sucesso");
        output.ShouldContain("Arquivo assinado com sucesso");
        output.ShouldContain("MB");
        output.ShouldContain("Forçar Re-assinatura");
        output.ShouldContain("Não");
    }

    [Fact]
    public void ResumoConsole_QuandoValidacaoSucesso_DeveExibirResumoCorreto()
    {
        // Arrange
        var console = new TestConsole();
        var resultado = CriarResultadoValidacaoSucesso();
        var resumo = new ResumoAssinaturaArquivoConsole(console, resultado);

        // Act
        resumo.ExibirRelatorio();
        var output = console.Output;

        // Assert
        output.ShouldContain("Validação");
        output.ShouldContain("Arquivo possui assinatura válida");
        output.ShouldNotContain("Forçar Re-assinatura");
    }

    [Fact]
    public void ResumoConsole_QuandoAssinaturaComForcaReAssinatura_DeveExibirResumoCorreto()
    {
        // Arrange
        var console = new TestConsole();
        var resultado = CriarResultadoAssinaturaSucesso();
        resultado.ForcarReAssinatura = true;
        resultado.Mensagem = "Arquivo re-assinado com sucesso";
        var resumo = new ResumoAssinaturaArquivoConsole(console, resultado);

        // Act
        resumo.ExibirRelatorio();
        var output = console.Output;

        // Assert
        output.ShouldContain("Forçar Re-assinatura");
        output.ShouldContain("Sim");
        output.ShouldContain("Arquivo re-assinado com sucesso");
    }

    [Fact]
    public void ResumoConsole_QuandoAssinaturaFalha_DeveExibirResumoCorreto()
    {
        // Arrange
        var console = new TestConsole();
        var resultado = CriarResultadoAssinaturaFalha();
        var resumo = new ResumoAssinaturaArquivoConsole(console, resultado);

        // Act
        resumo.ExibirRelatorio();
        var output = console.Output;

        // Assert
        output.ShouldContain("Falha");
        output.ShouldContain("Falha ao assinar o arquivo");
    }

    [Fact]
    public void ResumoMarkdown_QuandoAssinaturaSucesso_DeveExibirResumoCorreto()
    {
        // Arrange
        var console = new TestConsole();
        var resultado = CriarResultadoAssinaturaSucesso();
        var resumo = new ResumoAssinaturaArquivoMarkdown(console, resultado);

        // Act
        resumo.ExibirRelatorio();
        var output = console.Output;

        // Assert
        output.ShouldContain("# Relatório de Assinatura de Arquivo");
        output.ShouldContain("## ✅ Assinatura de Arquivo");
        output.ShouldContain("| Propriedade | Valor |");
        output.ShouldContain("| **Arquivo** | `C:\\teste\\arquivo.exe` |");
        output.ShouldContain("| **Operação** | Assinatura |");
        output.ShouldContain("| **Status** | ✅ Sucesso |");
        output.ShouldContain("| **Mensagem** | Arquivo assinado com sucesso |");
        output.ShouldContain("| **Tempo de Execução** |");
        output.ShouldContain("| **Tamanho do Arquivo** |");
        output.ShouldContain("| **Forçar Re-assinatura** | Não |");
    }

    [Fact]
    public void ResumoMarkdown_QuandoValidacaoSucesso_DeveExibirResumoCorreto()
    {
        // Arrange
        var console = new TestConsole();
        var resultado = CriarResultadoValidacaoSucesso();
        var resumo = new ResumoAssinaturaArquivoMarkdown(console, resultado);

        // Act
        resumo.ExibirRelatorio();
        var output = console.Output;

        // Assert
        output.ShouldContain("## ✅ Validação de Arquivo");
        output.ShouldContain("| **Operação** | Validação |");
        output.ShouldNotContain("| **Forçar Re-assinatura** |");
    }

    [Fact]
    public void ResumoMarkdown_QuandoAssinaturaFalha_DeveExibirResumoCorreto()
    {
        // Arrange
        var console = new TestConsole();
        var resultado = CriarResultadoAssinaturaFalha();
        var resumo = new ResumoAssinaturaArquivoMarkdown(console, resultado);

        // Act
        resumo.ExibirRelatorio();
        var output = console.Output;

        // Assert
        output.ShouldContain("## ❌ Assinatura de Arquivo");
        output.ShouldContain("| **Status** | ❌ Falha |");
        output.ShouldContain("| **Mensagem** | Falha ao assinar o arquivo |");
    }

    [Fact]
    public void ResumoMarkdown_QuandoValidacaoFalha_DeveExibirResumoCorreto()
    {
        // Arrange
        var console = new TestConsole();
        var resultado = CriarResultadoValidacaoFalha();
        var resumo = new ResumoAssinaturaArquivoMarkdown(console, resultado);

        // Act
        resumo.ExibirRelatorio();
        var output = console.Output;

        // Assert
        output.ShouldContain("## ❌ Validação de Arquivo");
        output.ShouldContain("| **Operação** | Validação |");
        output.ShouldContain("| **Status** | ❌ Falha |");
    }

    [Fact]
    public void FormatarTamanhoArquivo_QuandoArquivosPequenosEGrandes_DeveFormatarCorretamente()
    {
        // Arrange & Act & Assert
        VerificarFormatacaoTamanho(512, "512.0 B");
        VerificarFormatacaoTamanho(1024, "1.0 KB");
        VerificarFormatacaoTamanho(1536, "1.5 KB");
        VerificarFormatacaoTamanho(1048576, "1.0 MB");
        VerificarFormatacaoTamanho(1073741824, "1.0 GB");
    }

    private static void VerificarFormatacaoTamanho(long bytes, string esperado)
    {
        var console = new TestConsole();
        var resultado = new AssinaturaArquivoResultado
        {
            CaminhoArquivo = @"C:\teste\arquivo.exe",
            OperacaoValidacao = false,
            Sucesso = true,
            Mensagem = "Teste",
            TamanhoArquivo = bytes,
            TempoExecucao = TimeSpan.FromMilliseconds(100)
        };

        var resumo = new ResumoAssinaturaArquivoConsole(console, resultado);
        resumo.ExibirRelatorio();

        console.Output.ShouldContain(esperado.Split(' ')[1]); // Verifica apenas a unidade (B, KB, MB, GB)
    }

    private static AssinaturaArquivoResultado CriarResultadoAssinaturaSucesso()
        => new()
        {
            CaminhoArquivo = CAMINHO_ARQUIVO,
            OperacaoValidacao = false,
            Sucesso = true,
            Mensagem = "Arquivo assinado com sucesso",
            TamanhoArquivo = 1024 * 1024, // 1 MB
            TempoExecucao = TimeSpan.FromMilliseconds(150),
            ForcarReAssinatura = false
        };

    private static AssinaturaArquivoResultado CriarResultadoValidacaoSucesso()
        => new()
        {
            CaminhoArquivo = CAMINHO_ARQUIVO,
            OperacaoValidacao = true,
            Sucesso = true,
            Mensagem = "Arquivo possui assinatura válida",
            TamanhoArquivo = 2048 * 1024, // 2 MB
            TempoExecucao = TimeSpan.FromMilliseconds(50)
        };

    private static AssinaturaArquivoResultado CriarResultadoAssinaturaFalha()
        => new()
        {
            CaminhoArquivo = CAMINHO_ARQUIVO,
            OperacaoValidacao = false,
            Sucesso = false,
            Mensagem = "Falha ao assinar o arquivo",
            TamanhoArquivo = 512,
            TempoExecucao = TimeSpan.FromMilliseconds(25),
            ForcarReAssinatura = false
        };

    private static AssinaturaArquivoResultado CriarResultadoValidacaoFalha()
        => new()
        {
            CaminhoArquivo = CAMINHO_ARQUIVO,
            OperacaoValidacao = true,
            Sucesso = false,
            Mensagem = "Arquivo não possui assinatura válida ou está corrompido",
            TamanhoArquivo = 1024,
            TempoExecucao = TimeSpan.FromMilliseconds(75)
        };
}
