# Scripts Compartilhados

Esta pasta contém scripts e módulos PowerShell reutilizáveis entre as GitHub Actions do repositório.

## 📋 Módulos Disponíveis

### DelphiUtils.psm1

Módulo PowerShell com funções utilitárias para compilação de projetos Delphi.

#### Funções Disponíveis

| Função | Descrição |
|--------|-----------|
| `Split-CommandLineArgs` | Divide uma linha de comando em argumentos respeitando aspas |
| `Invoke-DelphiCompiler` | Executa o compilador Delphi com controle de argumentos |
| `Set-DelphiEnvironment` | Configura o ambiente Delphi (PATH, bibliotecas) |
| `Get-DelphiCompileOptions` | Gera opções padrão de compilação |

#### Uso nas Actions

Para usar o módulo em uma GitHub Action:

```powershell
# Importar o módulo
Import-Module "${{ github.workspace }}/.github/scripts/DelphiUtils.psm1" -Force

# Usar as funções
$delphiPath = Set-DelphiEnvironment -PastaBase $pastaBase -PastaDcu $pastaDcu -PastaSaida $pastaSaida
$dccOptions = Get-DelphiCompileOptions -DelphiPath $delphiPath -PastaDcu $pastaDcu -PastaSaida $pastaSaida
Invoke-DelphiCompiler -DelphiExe $delphiExe -ProjectFile $arquivoProjeto -Options $dccOptions
```

## 🔧 Vantagens dos Scripts Compartilhados

- **Reutilização de Código**: Evita duplicação de funções entre actions
- **Manutenção Centralizada**: Mudanças em uma função se aplicam a todas as actions
- **Consistência**: Garante que todas as actions usem a mesma lógica
- **Testabilidade**: Permite testar as funções isoladamente
- **Documentação**: Cada função tem documentação PowerShell padrão

## 📝 Diretrizes para Novos Scripts

- Use documentação PowerShell padrão (comment-based help)
- Inclua validação de parâmetros obrigatórios
- Use nomes descritivos para funções e parâmetros
- Adicione logging apropriado com emojis
- Exporte apenas as funções que devem ser públicas
- Mantenha compatibilidade com as versões do PowerShell usadas no GitHub Actions

## 🧪 Testando Localmente

Para testar os módulos localmente:

```powershell
# Importar o módulo
Import-Module ".\DelphiUtils.psm1" -Force

# Listar funções disponíveis
Get-Command -Module DelphiUtils

# Ver ajuda de uma função
Get-Help Split-CommandLineArgs -Full

# Testar uma função
Split-CommandLineArgs '-U"C:\Program Files\Delphi" -N"C:\temp" file.pas'
```
