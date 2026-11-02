using System.Diagnostics;

namespace BuildTools.Services;

/// <inheritdoc cref="IExecutorProcessos"/>
/// <remarks>
/// Arquivos <c>.cmd</c> e <c>.bat</c> rodam pelo <c>cmd.exe /d /s /c</c> com a linha entre aspas externas;
/// os demais rodam direto, com <see cref="ProcessStartInfo.ArgumentList"/>.
/// </remarks>
public sealed class ExecutorProcessos : IExecutorProcessos
{
    private static readonly TimeSpan _tempoLimite = TimeSpan.FromSeconds(60);
    private static readonly char[] _caracteresQueExigemAspas = [' ', '\t', '"', '&', '|', '<', '>', '^', '(', ')'];

    /// <inheritdoc />
    public async Task<ResultadoProcesso> ExecutarAsync(string arquivo, IReadOnlyList<string> argumentos)
    {
        using var processo = new Process { StartInfo = CriarInicio(arquivo, argumentos) };
        processo.Start();

        var saida = processo.StandardOutput.ReadToEndAsync();
        var erro = processo.StandardError.ReadToEndAsync();
        using var limite = new CancellationTokenSource(_tempoLimite);

        try
        {
            await processo.WaitForExitAsync(limite.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            processo.Kill(entireProcessTree: true);

            return new ResultadoProcesso(-1, string.Empty, $"Tempo limite de {_tempoLimite.TotalSeconds:N0} s excedido ao executar {Path.GetFileName(arquivo)}.");
        }

        return new ResultadoProcesso(processo.ExitCode, await saida.ConfigureAwait(false), await erro.ConfigureAwait(false));
    }

    /// <summary>
    /// Monta o início do processo conforme a extensão do arquivo.
    /// </summary>
    /// <param name="arquivo">Executável.</param>
    /// <param name="argumentos">Argumentos.</param>
    /// <returns>Configuração do processo.</returns>
    internal static ProcessStartInfo CriarInicio(string arquivo, IReadOnlyList<string> argumentos)
    {
        var extensao = Path.GetExtension(arquivo);
        ProcessStartInfo info;

        if (extensao.Equals(".cmd", StringComparison.OrdinalIgnoreCase) || extensao.Equals(".bat", StringComparison.OrdinalIgnoreCase))
        {
            var linha = string.Join(' ', argumentos.Select(Citar).Prepend(Citar(arquivo)));
            info = new ProcessStartInfo(Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe") { Arguments = $"/d /s /c \"{linha}\"" };
        }
        else
        {
            info = new ProcessStartInfo(arquivo);

            foreach (var argumento in argumentos)
                info.ArgumentList.Add(argumento);
        }

        info.UseShellExecute = false;
        info.CreateNoWindow = true;
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;

        return info;
    }

    /// <summary>
    /// Coloca o valor entre aspas quando ele tem espaço ou caractere especial do <c>cmd</c>.
    /// </summary>
    /// <param name="valor">Valor.</param>
    /// <returns>Valor pronto para a linha do <c>cmd</c>.</returns>
    internal static string Citar(string valor)
        => valor.Length > 0 && valor.IndexOfAny(_caracteresQueExigemAspas) < 0
            ? valor
            : $"\"{valor.Replace("\"", "\"\"")}\"";
}
