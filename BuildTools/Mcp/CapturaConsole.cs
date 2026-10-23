using System.Text.RegularExpressions;
using Spectre.Console;

namespace BuildTools.Mcp;

/// <summary>
/// Console Spectre em memória que guarda o texto escrito durante uma chamada de Tool.
/// </summary>
public sealed partial class CapturaConsole
{
    private const string NIVEL_TEXTO = "TEXTO";
    private const int LARGURA = 4096;

    private readonly StringWriter _escritor = new();

    /// <summary>
    /// Inicializa uma nova instância da classe <see cref="CapturaConsole"/>.
    /// </summary>
    public CapturaConsole()
    {
        Console = CriarConsole(_escritor);
    }

    /// <summary>
    /// Console que escreve na memória, sem ANSI, sem cores e sem quebra de linha por largura.
    /// </summary>
    public IAnsiConsole Console { get; }

    /// <summary>
    /// Texto completo escrito no console.
    /// </summary>
    public string Texto => _escritor.ToString();

    /// <summary>
    /// Cria um console Spectre sem ANSI, sem cores e não interativo sobre o escritor informado.
    /// </summary>
    /// <remarks>
    /// Os enrichers padrão ficam desligados porque os enrichers de CI (por exemplo, GitHub Actions)
    /// ligam o ANSI e ignoram <see cref="AnsiSupport.No"/>.
    /// </remarks>
    /// <param name="escritor">Destino do texto.</param>
    /// <returns>Console configurado.</returns>
    public static IAnsiConsole CriarConsole(TextWriter escritor)
    {
        var console = AnsiConsole.Create
        (
            new AnsiConsoleSettings
            {
                Ansi = AnsiSupport.No,
                ColorSystem = ColorSystemSupport.NoColors,
                Interactive = InteractionSupport.No,
                Enrichment = new ProfileEnrichment { UseDefaultEnrichers = false },
                Out = new AnsiConsoleOutput(escritor)
            }
        );

        console.Profile.Width = LARGURA;

        return console;
    }

    /// <summary>
    /// Converte o texto capturado em mensagens, uma por linha não vazia.
    /// </summary>
    /// <returns>Mensagens na ordem em que foram escritas.</returns>
    public IReadOnlyList<MensagemTool> ObterMensagens()
    {
        var linhas = Texto.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var mensagens = new List<MensagemTool>(linhas.Length);

        foreach (var linha in linhas)
        {
            var correspondencia = RegexNivel().Match(linha);

            mensagens.Add
            (
                correspondencia.Success
                    ? new MensagemTool(correspondencia.Groups["nivel"].Value, correspondencia.Groups["texto"].Value.Trim())
                    : new MensagemTool(NIVEL_TEXTO, linha)
            );
        }

        return mensagens;
    }

    [GeneratedRegex(@"^\[(?<nivel>INFO|WARN|ERROR|SUCCESS|DEBUG)\](?<texto>.*)$")]
    private static partial Regex RegexNivel();
}
