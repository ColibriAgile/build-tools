# Action: dotnet

Executa um comando `dotnet` (build, publish, test, etc.) com parâmetros configuráveis.

Descrição em Português: Esta action é um wrapper simples para executar comandos `dotnet` em runners GitHub Actions, permitindo especificar arquivo/solução, pasta de saída e argumentos adicionais.

## Inputs

- `file` (required): Caminho do arquivo `.csproj` ou `.sln` a ser usado. Pode ser um caminho relativo.
- `command` (required): Comando `dotnet` a executar. Ex.: `publish`, `build`, `test`. Default: `build`.
- `target-folder` (optional): Pasta de saída para o resultado (equivalente a `-o <folder>` no dotnet).
- `additional-args` (optional): Argumentos adicionais passados ao comando (ex.: `--runtime win-x64 --self-contained true`).

## Uso

Exemplo básico (build):

```yaml
- name: Build .NET
  uses: ColibriAgile/build-tools/.github/actions/dotnet@master
  with:
    file: './src/MyApp/MyApp.csproj'
    command: 'build'
    target-folder: './artifacts'
    additional-args: '--configuration Release'
```

Exemplo publish:

```yaml
- name: Publish app
  uses: ColibriAgile/build-tools/.github/actions/dotnet@master
  with:
    file: './src/MyApp/MyApp.csproj'
    command: 'publish'
    target-folder: './publish'
    additional-args: '--configuration Release --runtime win-x64 --self-contained true'
```

## Observações

- A action usa `pwsh` como shell (recomendado para Windows runners). Para runners Linux/Mac, o PowerShell Core também funciona se instalado.
- `additional-args` é dividido por espaços simples; se precisar de parâmetros com espaços, prefira usar escaping adequado.
- Em modo de debug (`ACTIONS_STEP_DEBUG=true`) a action listará os arquivos da pasta de destino quando informada.

## Erros e códigos de saída

- A action repassa o código de saída do comando `dotnet`. Se o comando falhar, o step será marcado como failed com o mesmo código de saída.
