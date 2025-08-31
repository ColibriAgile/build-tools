# Exemplo: Usando a Publish .NET Action

Este é um exemplo de como usar a action `publish-dotnet` em outros workflows.

## Exemplo básico

```yaml
name: Build e Deploy
on:
  push:
    branches: [main]

jobs:
  build:
    runs-on: windows-latest
    steps:
      - uses: actions/checkout@v4
      
      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '8.0.x'
          
      - name: Publicar aplicação
        uses: ColibriAgile/build-tools/.github/actions/publish-dotnet@master
        with:
          arquivo-csproj: './src/MeuApp/MeuApp.csproj'
          pasta-destino: './publish'
          versao: '1.0.0'
```

## Exemplo com argumentos adicionais

```yaml
- name: Publicar aplicação com single file
  uses: ColibriAgile/build-tools/.github/actions/publish-dotnet@master
  with:
    arquivo-csproj: './src/MeuApp/MeuApp.csproj'
    pasta-destino: './publish'
    versao: '2.1.0'
    additional-publish-args: |
      --property:PublishSingleFile=true
      --property:SelfContained=true
      --runtime win-x64
```

## Vantagens da reutilização

1. **Consistência**: Mesmo comportamento em todos os projetos
2. **Manutenibilidade**: Atualizações centralizadas
3. **Simplicidade**: Menos código duplicado nos workflows
4. **Testabilidade**: Action pode ser testada isoladamente
