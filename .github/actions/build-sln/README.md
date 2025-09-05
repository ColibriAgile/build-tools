# Build .NET Solution Action

Action customizada para construir soluções .NET (.sln) que podem conter múltiplos projetos.

## Descrição

Esta action executa o comando `dotnet build` em um arquivo de solução (.sln), oferecendo configurações flexíveis para diferentes cenários de build. Ao contrário da action `publish-dotnet` que é focada em publicar um projeto específico, esta action é otimizada para construir soluções completas que podem conter vários projetos.

## Inputs

| Parâmetro | Descrição | Obrigatório | Padrão |
|-----------|-----------|-------------|---------|
| `sln-file` | Caminho do arquivo .sln a ser construído | ✅ | - |
| `configuration` | Configuração de build (Debug, Release, etc.) | ❌ | `Release` |
| `version` | Versão a ser aplicada aos projetos durante o build | ❌ | `''` |
| `target-framework` | Framework alvo específico para o build | ❌ | `''` |
| `additional-build-args` | Argumentos adicionais para o comando de build | ❌ | `''` |
| `restore-packages` | Executar restore de pacotes antes do build | ❌ | `true` |
| `output-path` | Caminho de saída para os artefatos de build | ❌ | `''` |

## Outputs

| Parâmetro | Descrição |
|-----------|-----------|
| `build-path` | Caminho onde os artefatos de build foram gerados |

## Funcionalidades

- ✅ **Restore automático**: Restaura pacotes NuGet antes do build (configurável)
- ✅ **Múltiplos projetos**: Otimizada para soluções com vários projetos
- ✅ **Versioning**: Aplicação de versão consistente em todos os projetos
- ✅ **Framework targeting**: Suporte a frameworks específicos
- ✅ **Output customizável**: Definição de pasta de saída para artefatos
- ✅ **Debug detalhado**: Listagem de projetos e artefatos em modo debug
- ✅ **Otimizações**: Remove símbolos de debug para builds de produção

## Exemplo de Uso

### Uso Básico

```yaml
- name: Construir solução
  uses: ColibriAgile/build-tools/.github/actions/build-sln@master
  with:
    sln-file: './MinhaSolucao.sln'
```

### Uso Avançado

```yaml
- name: Construir solução com configurações customizadas
  uses: ColibriAgile/build-tools/.github/actions/build-sln@master
  with:
    sln-file: './src/MinhaSolucao.sln'
    configuration: 'Release'
    version: '1.2.3'
    target-framework: 'net8.0'
    output-path: './artifacts'
    additional-build-args: '--verbosity detailed --no-logo'
    restore-packages: 'true'
```

### Usando o Output

```yaml
- name: Construir solução
  id: build
  uses: ColibriAgile/build-tools/.github/actions/build-sln@master
  with:
    sln-file: './MinhaSolucao.sln'
    output-path: './dist'

- name: Usar artefatos de build
  shell: pwsh
  run: |
    Write-Host "Artefatos disponíveis em: ${{ steps.build.outputs.build-path }}"
    # Fazer algo com os artefatos...
```

## Diferenças da Action `publish-dotnet`

| Aspecto | `build-sln` | `publish-dotnet` |
|---------|-------------|------------------|
| **Escopo** | Soluções (.sln) com múltiplos projetos | Projetos individuais (.csproj) |
| **Comando** | `dotnet build` | `dotnet publish` |
| **Objetivo** | Compilação para desenvolvimento/CI | Preparação para deployment |
| **Artefatos** | Assemblies compilados | Aplicação pronta para execução |
| **Restore** | Configurável (padrão: true) | Sempre executa |

## Dependências

- ✅ .NET SDK (configurado no runner)
- ✅ Arquivo .sln válido
- ✅ Acesso aos pacotes NuGet (se restore habilitado)

## Troubleshooting

### Erro de Restore

Se o restore de pacotes falhar, verifique:

- Conectividade com repositórios NuGet
- Configuração de fontes privadas de pacotes
- Permissões de acesso aos feeds

### Build Falha

Se o build falhar:

- Ative o modo debug para ver logs detalhados
- Verifique se todos os projetos da solução compilam individualmente
- Confirme se as dependências entre projetos estão corretas

### Performance

Para melhorar a performance:

- Use `restore-packages: 'false'` se os pacotes já foram restaurados
- Considere usar `additional-build-args: '--no-logo --verbosity minimal'`
- Configure um output-path específico para melhor organização

## Logs de Debug

Para ativar logs detalhados, configure a variável de ambiente:

```yaml
env:
  ACTIONS_STEP_DEBUG: true
```

Isso mostrará:

- Lista de todos os projetos na solução
- Artefatos gerados (se output-path especificado)
- Comandos executados com parâmetros completos
