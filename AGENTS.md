# BuildTools

## Verificação

- Use o SDK .NET 11; os projetos `BuildTools/BuildTools.csproj` e `BuildTools.Testes/BuildTools.Testes.csproj` usam `net11.0` e `LangVersion=preview`.
- Restaure a solução com `dotnet restore BuildTools.sln` antes de validar alterações.
- Compile a solução com `dotnet build BuildTools.sln --configuration Release --no-restore`.
- Execute os testes com `dotnet test BuildTools.Testes/BuildTools.Testes.csproj --configuration Release --no-build --no-restore` depois do build.

## Arquitetura

- Mantenha `BuildTools/Program.cs` como bootstrap mínimo e concentre DI e registro de opções/comandos em `BuildTools/Startup.cs`.
- Coloque parsing e interação da CLI em `BuildTools/Commands`; delegue regras de negócio aos serviços em `BuildTools/Services`.
- Use `BuildTools/Models` para manifestos e resultados, `BuildTools/Resumos` para saídas Console/Markdown e `BuildTools/Validation` para validação de opções.

## Convenções de implementação

- Use namespaces file-scoped `BuildTools.*`, nomes de domínio em português/PascalCase e interfaces com prefixo `I`.
- Preserve campos privados em `_camelCase`, opções da CLI em kebab-case e classes concretas de produção normalmente `public sealed`.
- Centralize registros em `Startup.ConfigureServices`; prefira contratos (`I*`) e mantenha `IFileSystem`/`IAnsiConsole` injetáveis para teste.
- Use `IAnsiConsole` para saída operacional com marcadores `[INFO]`, `[WARN]`, `[ERROR]` e `[SUCCESS]`; respeite as opções globais `--silencioso`, `--sem-cor` e `--resumo`.
- Em comandos, valide a entrada, reporte `ex.Message` e relance a exceção para o handler padrão; em lotes, acumule falhas no resultado quando esse for o padrão do serviço.
- Mantenha documentação XML pública e use `/// <inheritdoc />` quando o contrato já documentar o comportamento.

## Testes

- Espelhe a pasta de produção em `BuildTools.Testes` e nomeie classes com o sufixo `Testes`.
- Use xUnit, Shouldly, NSubstitute, `Spectre.Console.Testing` e `System.IO.Abstractions.TestingHelpers` conforme os testes existentes.
- Nomeie testes no formato `Metodo_Cenario_DeveComportamento` e organize-os em Arrange/Act/Assert.
- Atualize `docs/HELP_CLI.md` e os testes do comando ao adicionar ou alterar comandos e opções.
