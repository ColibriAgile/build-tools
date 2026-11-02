using System.CommandLine;
using BuildTools.Models;
using BuildTools.Services;
using Spectre.Console;

namespace BuildTools.Commands;

/// <summary>
/// Opção <c>--cliente</c> e saída no console comuns aos comandos <c>mcp-instalar</c> e <c>mcp-remover</c>.
/// </summary>
internal static class SaidaClienteMcp
{
    private const string TODOS = "todos";
    private const string CLAUDE = "claude";
    private const string CODEX = "codex";

    /// <summary>
    /// Cria a opção <c>--cliente</c>, que aceita só <c>todos</c>, <c>claude</c> ou <c>codex</c>.
    /// </summary>
    /// <returns>Opção com o valor padrão <c>todos</c>.</returns>
    public static Option<string> CriarOpcaoCliente()
    {
        var opcao = new Option<string>("--cliente", "-c")
        {
            Description = "Cliente MCP (\"todos\", \"claude\" ou \"codex\")",
            DefaultValueFactory = static _ => TODOS
        };

        opcao.AcceptOnlyFromAmong(TODOS, CLAUDE, CODEX);

        return opcao;
    }

    /// <summary>
    /// Converte o valor da opção <c>--cliente</c> para <see cref="ClienteMcp"/>.
    /// </summary>
    /// <param name="valor">Valor já validado pela opção.</param>
    /// <returns>Cliente correspondente.</returns>
    public static ClienteMcp Converter(string valor)
        => valor switch
        {
            CLAUDE => ClienteMcp.Claude,
            CODEX => ClienteMcp.Codex,
            _ => ClienteMcp.Todos
        };

    /// <summary>
    /// Escreve uma linha por cliente e calcula o código de saída.
    /// </summary>
    /// <param name="console">Console de saída.</param>
    /// <param name="resultados">Resultados por cliente.</param>
    /// <param name="silencioso">Se verdadeiro, escreve só os erros.</param>
    /// <returns>1 se algum cliente falhou; senão 0.</returns>
    public static int Exibir(IAnsiConsole console, IReadOnlyList<ResultadoClienteMcp> resultados, bool silencioso)
    {
        foreach (var resultado in resultados)
        {
            if (resultado.Situacao == SituacaoClienteMcp.Falha)
            {
                console.MarkupLineInterpolated($"[red][[ERROR]] {resultado.Cliente}: {resultado.Detalhe}[/]");

                continue;
            }

            if (silencioso)
                continue;

            var servidor = InstaladorMcpService.NOME_SERVIDOR;

            switch (resultado.Situacao)
            {
                case SituacaoClienteMcp.Registrado:
                    console.MarkupLineInterpolated($"[green][[SUCCESS]] {resultado.Cliente}: servidor MCP '{servidor}' registrado. Reinicie o {resultado.Cliente} para carregar o servidor.[/]");

                    break;
                case SituacaoClienteMcp.Removido:
                    console.MarkupLineInterpolated($"[green][[SUCCESS]] {resultado.Cliente}: servidor MCP '{servidor}' removido.[/]");

                    break;
                case SituacaoClienteMcp.NaoRegistrado:
                    console.MarkupLineInterpolated($"[blue][[INFO]] {resultado.Cliente}: servidor MCP '{servidor}' não estava registrado.[/]");

                    break;
                case SituacaoClienteMcp.ClienteAusente:
                    console.MarkupLineInterpolated($"[yellow][[WARN]] {resultado.Cliente}: {resultado.Detalhe} O cliente foi ignorado.[/]");

                    break;
            }
        }

        return resultados.Any(static r => r.Situacao == SituacaoClienteMcp.Falha) ? 1 : 0;
    }
}
