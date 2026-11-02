using System.Diagnostics.CodeAnalysis;
using BuildTools.Mcp;
using Spectre.Console;
using Spectre.Console.Testing;

namespace BuildTools.Testes.Mcp;

/// <summary>
/// Testes para a classe <see cref="ConsoleRoteado"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class ConsoleRoteadoTestes
{
    private readonly TestConsole _consolePadrao = new();
    private readonly ConsoleRoteado _consoleRoteado;

    public ConsoleRoteadoTestes()
    {
        _consoleRoteado = new ConsoleRoteado(_consolePadrao);
    }

    [Fact]
    public void Write_SemDesvio_DeveEscreverNoConsolePadrao()
    {
        // Act
        _consoleRoteado.MarkupLine("[blue][[INFO]] padrão[/]");

        // Assert
        _consolePadrao.Output.ShouldContain("[INFO] padrão");
    }

    [Fact]
    public void Desviar_ComCapturaAtiva_DeveEscreverSoNaCapturaERestaurarAoDescartar()
    {
        // Arrange
        var captura = new CapturaConsole();

        // Act
        using (_consoleRoteado.Desviar(captura.Console))
            _consoleRoteado.MarkupLine("[yellow][[WARN]] desviado[/]");

        _consoleRoteado.MarkupLine("depois");

        // Assert
        captura.Texto.ShouldContain("[WARN] desviado");
        captura.Texto.ShouldNotContain("depois");
        _consolePadrao.Output.ShouldNotContain("desviado");
        _consolePadrao.Output.ShouldContain("depois");
    }

    [Fact]
    public async Task Desviar_EmContextosAssincronosParalelos_DeveIsolarCadaCaptura()
    {
        // Arrange
        var capturaA = new CapturaConsole();
        var capturaB = new CapturaConsole();
        var barreira = new Barrier(2);

        Task Escrever(CapturaConsole captura, string texto) => Task.Run
        (
            () =>
            {
                using var _ = _consoleRoteado.Desviar(captura.Console);
                barreira.SignalAndWait(TestContext.Current.CancellationToken);
                _consoleRoteado.WriteLine(texto);
                barreira.SignalAndWait(TestContext.Current.CancellationToken);
            },
            TestContext.Current.CancellationToken
        );

        // Act
        await Task.WhenAll(Escrever(capturaA, "linha A"), Escrever(capturaB, "linha B"));

        // Assert
        capturaA.Texto.Trim().ShouldBe("linha A");
        capturaB.Texto.Trim().ShouldBe("linha B");
        _consolePadrao.Output.ShouldBeEmpty();
    }
}
