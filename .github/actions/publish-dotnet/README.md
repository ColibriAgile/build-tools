# Publish .NET Application Action

Esta action reutilizável publica aplicações .NET com configurações customizáveis.

## Inputs

### `arquivo-csproj`

**Obrigatório** - Caminho do arquivo .csproj a ser construído.

### `pasta-destino`

**Obrigatório** - Pasta de destino para a publicação.

### `versao`

**Opcional** - Versão do projeto para ser aplicada durante a publicação. Se fornecida, será aplicada às propriedades `Version` e `FileVersion`.

### `additional-publish-args`

**Opcional** - Argumentos adicionais para o comando de publicação (ex: `--property:PublishSingleFile=true`).

## Exemplo de uso

```yaml
- name: Publicar aplicação .NET
  uses: ColibriAgile/build-tools/.github/actions/publish-dotnet@master
  with:
    arquivo-csproj: './MeuProjeto/MeuProjeto.csproj'
    pasta-destino: './temp/publish'
    versao: '1.2.3'
    additional-publish-args: '--property:PublishSingleFile=true --property:SelfContained=false'
```

## Funcionalidades

- Publica o projeto em modo Release
- Define automaticamente `DebugType=None` e `DebugSymbols=false` para otimização
- Aplica versão aos metadados do assembly se fornecida
- Suporte a argumentos adicionais de publicação
- Lista o conteúdo da pasta de publicação após o build
- Tratamento de erros com códigos de saída apropriados

## Comportamento

A action executa os seguintes passos:

1. **Publicação**: Executa `dotnet publish` com as configurações especificadas
2. **Listagem**: Mostra o conteúdo da pasta de publicação para verificação

O comando `dotnet publish` é construído dinamicamente com base nos inputs fornecidos, garantindo flexibilidade e reutilização.
