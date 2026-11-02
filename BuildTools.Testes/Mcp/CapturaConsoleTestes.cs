using System.Diagnostics.CodeAnalysis;
using BuildTools.Mcp;
using Spectre.Console;

namespace BuildTools.Testes.Mcp;

/// <summary>
/// Testes para a classe <see cref="CapturaConsole"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class CapturaConsoleTestes
{
    [Fact]
    public void ObterMensagens_ComMarcadoresEMarkup_DeveSepararNivelETextoSemCor()
    {
        // Arrange
        var captura = new CapturaConsole();
        captura.Console.MarkupLine("[blue][[INFO]] Iniciando[/]");
        captura.Console.MarkupLine("[yellow][[WARN]] Arquivo ausente[/]");
        captura.Console.MarkupLine("[red][[ERROR]]Sem espaço[/]");
        captura.Console.MarkupLine("[green][[SUCCESS]] Pronto[/]");
        captura.Console.MarkupLine("[dim]linha livre[/]");

        // Act
        var mensagens = captura.ObterMensagens();

        // Assert
        mensagens.ShouldBe
        (
            [
                new MensagemTool("INFO", "Iniciando"),
                new MensagemTool("WARN", "Arquivo ausente"),
                new MensagemTool("ERROR", "Sem espaço"),
                new MensagemTool("SUCCESS", "Pronto"),
                new MensagemTool("TEXTO", "linha livre")
            ]
        );
        captura.Texto.ShouldNotContain("\u001b[");
    }

    [Fact]
    public void ObterMensagens_ComLinhaLonga_NaoDeveQuebrarAMensagem()
    {
        // Arrange
        var captura = new CapturaConsole();
        var caminho = @"C:\" + string.Join(@"\", Enumerable.Repeat("pasta-com-nome-longo", 20)) + @"\pacote.cmpkg";
        captura.Console.MarkupLineInterpolated($"[yellow][[WARN]] Arquivo .cmpkg não encontrado: \"{caminho}\"[/]");

        // Act
        var mensagens = captura.ObterMensagens();

        // Assert
        mensagens.Count.ShouldBe(1);
        mensagens[0].Texto.ShouldEndWith("pacote.cmpkg\"");
    }
}
