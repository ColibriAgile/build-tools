using Spectre.Console;
using Spectre.Console.Rendering;

namespace BuildTools.Mcp;

/// <summary>
/// Console que encaminha toda escrita para o destino do contexto assíncrono atual.
/// </summary>
/// <remarks>
/// No modo MCP, os serviços recebem este console como <see cref="IAnsiConsole"/>. Cada chamada de Tool
/// desvia a escrita para a própria captura; fora de uma chamada, a escrita vai para o console padrão (stderr).
/// </remarks>
/// <param name="consolePadrao">Console usado quando não há desvio ativo.</param>
public sealed class ConsoleRoteado(IAnsiConsole consolePadrao) : IAnsiConsole
{
    private readonly AsyncLocal<IAnsiConsole?> _destino = new();

    private IAnsiConsole Atual => _destino.Value ?? consolePadrao;

    /// <inheritdoc />
    public Profile Profile => Atual.Profile;

    /// <inheritdoc />
    public IAnsiConsoleCursor Cursor => Atual.Cursor;

    /// <inheritdoc />
    public IAnsiConsoleInput Input => Atual.Input;

    /// <inheritdoc />
    public IExclusivityMode ExclusivityMode => Atual.ExclusivityMode;

    /// <inheritdoc />
    public RenderPipeline Pipeline => Atual.Pipeline;

    /// <inheritdoc />
    public void Clear(bool home) => Atual.Clear(home);

    /// <inheritdoc />
    public void Write(IRenderable renderable) => Atual.Write(renderable);

    /// <inheritdoc />
    public void WriteAnsi(Action<AnsiWriter> action) => Atual.WriteAnsi(action);

    /// <summary>
    /// Desvia a escrita do contexto assíncrono atual para o console informado.
    /// </summary>
    /// <param name="destino">Console que recebe a escrita até o descarte do retorno.</param>
    /// <returns>Objeto que restaura o destino anterior ao ser descartado.</returns>
    public IDisposable Desviar(IAnsiConsole destino)
    {
        var anterior = _destino.Value;
        _destino.Value = destino;

        return new Restauracao(_destino, anterior);
    }

    private sealed class Restauracao(AsyncLocal<IAnsiConsole?> destino, IAnsiConsole? anterior) : IDisposable
    {
        public void Dispose() => destino.Value = anterior;
    }
}
