# Publish .NET Application Action

Esta action reutilizável publica aplicações .NET com configurações customizáveis. Suporta publicação de um ou múltiplos projetos .csproj em uma única execução.

## Inputs

### `csproj-file`

**Obrigatório** - Caminho(s) do(s) arquivo(s) .csproj a ser(em) construído(s). Pode ser um único arquivo ou múltiplos arquivos separados por quebra de linha.

**Exemplos:**

- Um único arquivo: `./MeuProjeto/MeuProjeto.csproj`
- Múltiplos arquivos:

  ```yaml
  ./Projeto1/Projeto1.csproj
  ./Projeto2/Projeto2.csproj
  ./Projeto3/Projeto3.csproj
  ```

### `target-folder`

**Obrigatório** - Pasta de destino para a publicação.

### `version`

**Opcional** - Versão do projeto para ser aplicada durante a publicação. Se fornecida, será aplicada às propriedades `Version` e `FileVersion`.

### `additional-publish-args`

**Opcional** - Argumentos adicionais para o comando de publicação (ex: `--property:PublishSingleFile=true`).

## Exemplo de uso

### Publicação de um único projeto

```yaml
- name: Publicar aplicação .NET
  uses: ColibriAgile/build-tools/.github/actions/publish-dotnet@master
  with:
    csproj-file: './MeuProjeto/MeuProjeto.csproj'
    target-folder: './temp/publish'
    version: '1.2.3'
    additional-publish-args: '--property:PublishSingleFile=true --property:SelfContained=false'
```

### Publicação de múltiplos projetos

```yaml
- name: Publicar múltiplas aplicações .NET
  uses: ColibriAgile/build-tools/.github/actions/publish-dotnet@master
  with:
    csproj-file: |
      ./Projeto1/Projeto1.csproj
      ./Projeto2/Projeto2.csproj
      ./Projeto3/Projeto3.csproj
    target-folder: './temp/publish'
    version: '1.2.3'
    additional-publish-args: '--property:PublishSingleFile=true'
```

## Funcionalidades

- Suporta publicação de um ou múltiplos projetos .csproj em uma única execução
- Publica o projeto em modo Release
- Define automaticamente `DebugType=None` e `DebugSymbols=false` para otimização
- Aplica versão aos metadados do assembly se fornecida
- Suporte a argumentos adicionais de publicação
- Lista o conteúdo da pasta de publicação após o build (em modo debug)
- Tratamento de erros com códigos de saída apropriados
- Logs organizados e informativos com emojis para melhor visualização
- Resumo final com estatísticas de sucesso/falha

## Comportamento

A action executa os seguintes passos:

1. **Análise dos inputs**: Processa a lista de arquivos .csproj separados por quebra de linha
2. **Publicação sequencial**: Para cada projeto:
   - Executa `dotnet publish` com as configurações especificadas
   - Registra logs detalhados com progresso
   - Trata erros individualmente sem interromper outros projetos
3. **Listagem**: Mostra o conteúdo da pasta de publicação para verificação (apenas em modo debug)
4. **Resumo final**: Apresenta estatísticas de sucesso e falha

### Tratamento de erros

- Se um projeto falhar, a action continua processando os demais projetos
- Um resumo final indica quais projetos falharam
- A action falha (exit code 1) apenas se pelo menos um projeto falhou
- Logs de erro são destacados para fácil identificação

O comando `dotnet publish` é construído dinamicamente com base nos inputs fornecidos, garantindo flexibilidade e reutilização.
