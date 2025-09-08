# Módulo PowerShell para funções compartilhadas de compilação Delphi
# Este módulo contém funções utilitárias reutilizáveis para GitHub Actions que compilam projetos Delphi

<#
.SYNOPSIS
    Divide uma linha de comando em argumentos individuais respeitando aspas
    
.DESCRIPTION
    Esta função analisa uma string de linha de comando e divide em argumentos individuais,
    respeitando aspas duplas para argumentos que contêm espaços
    
.PARAMETER CommandLine
    A linha de comando a ser dividida
    
.EXAMPLE
    Split-CommandLineArgs '-U"C:\Program Files\Delphi" -N"C:\temp" file.pas'
    Retorna: @('-U"C:\Program Files\Delphi"', '-N"C:\temp"', 'file.pas')
#>
function Split-CommandLineArgs {
    param([string]$CommandLine)
    
    $args = @()
    $current = ""
    $inQuotes = $false
    $i = 0
        
    while ($i -lt $CommandLine.Length) {
        $char = $CommandLine[$i]
        if ($char -eq '"' -and ($i -eq 0 -or $CommandLine[$i - 1] -ne '`')) {
            $inQuotes = -not $inQuotes
            $current += $char
        }
        elseif ($char -eq ' ' -and -not $inQuotes) {
            if ($current -ne "") {
                $args += $current
                $current = ""
            }
        }
        else {
            $current += $char
        }
        $i++
    }
    if ($current -ne "") {
        $args += $current
    }
    return $args
}

<#
.SYNOPSIS
    Executa o compilador Delphi com os parâmetros especificados
    
.DESCRIPTION
    Esta função executa o compilador Delphi (dcc32.exe) com controle adequado de argumentos
    e captura do código de saída
    
.PARAMETER DelphiExe
    Caminho completo para o executável do compilador Delphi
    
.PARAMETER ProjectFile
    Caminho completo para o arquivo de projeto (.dpr, .dpk, .pas)
    
.PARAMETER Options
    String com as opções de compilação
    
.EXAMPLE
    Invoke-DelphiCompiler -DelphiExe "C:\delphi\dcc32.exe" -ProjectFile "C:\src\MyApp.dpr" -Options "-B -Q"
    
.NOTES
    Esta função atualiza a variável global $LASTEXITCODE com o código de saída do processo
#>
function Invoke-DelphiCompiler {
    param(
        [Parameter(Mandatory=$true)]
        [string]$DelphiExe,
        
        [Parameter(Mandatory=$true)]
        [string]$ProjectFile,
        
        [Parameter(Mandatory=$true)]
        [string]$Options
    )
    
    # Verifica se o executável do Delphi existe
    if (-not (Test-Path $DelphiExe)) {
        Write-Output "::error:: ❌ Executável do Delphi não encontrado: $DelphiExe"
        $global:LASTEXITCODE = 1
        return
    }
    
    # Verifica se o arquivo de projeto existe
    if (-not (Test-Path $ProjectFile)) {
        Write-Output "::error:: ❌ Arquivo de projeto não encontrado: $ProjectFile"
        $global:LASTEXITCODE = 1
        return
    }
    
    # Monta o comando completo como string
    $fullCommand = "`"$ProjectFile`" $Options"
    
    Write-Host "🔧 Executando compilador Delphi..."
    Write-Host "   Executável: $DelphiExe"
    Write-Host "   Comando: $fullCommand"
    
    try {
        # Executa usando Start-Process para melhor controle dos argumentos
        $process = Start-Process -FilePath $DelphiExe -ArgumentList $fullCommand -Wait -PassThru -NoNewWindow
        
        # Atualiza a variável global LASTEXITCODE
        $global:LASTEXITCODE = $process.ExitCode
        
        if ($process.ExitCode -eq 0) {
            Write-Host "✅ Compilação concluída com sucesso (Exit Code: $($process.ExitCode))"
        } else {
            Write-Host "❌ Compilação falhou (Exit Code: $($process.ExitCode))"
        }
    }
    catch {
        Write-Output "::error:: ❌ Erro ao executar o compilador Delphi: $($_.Exception.Message)"
        $global:LASTEXITCODE = 1
    }
}

<#
.SYNOPSIS
    Configura o ambiente Delphi com caminhos e variáveis necessárias
    
.DESCRIPTION
    Esta função configura o PATH e outras variáveis necessárias para compilação Delphi,
    incluindo suporte às bibliotecas Agile e Colibri
    
.PARAMETER PastaBase
    Pasta raiz do repositório
    
.PARAMETER PastaDcu
    Pasta para arquivos .dcu temporários
    
.PARAMETER PastaSaida
    Pasta onde os arquivos compilados serão gerados
    
.EXAMPLE
    Set-DelphiEnvironment -PastaBase "C:\src" -PastaDcu "C:\temp\dcu" -PastaSaida "C:\output"
#>
function Set-DelphiEnvironment {
    param(
        [Parameter(Mandatory=$true)]
        [string]$PastaBase,
        
        [Parameter(Mandatory=$true)]
        [string]$PastaDcu,
        
        [Parameter(Mandatory=$true)]
        [string]$PastaSaida
    )
    
    # Adiciona as pastas de UI das bibliotecas
    $agileLibUi = Join-Path $PastaBase "\_agile-lib\src\ui"
    $colibriLibUi = Join-Path $PastaBase "\_colibri-lib\src\ui"

    # Monta o delphiPath: concatena DELPHI_PATH + ';' + $pastaDcu + ';' + $pastaSaida + pastas UI
    $delphiPath = "$env:DELPHI_PATH;$PastaDcu;$PastaSaida;$agileLibUi;$colibriLibUi"
          
    # Adiciona os paths do delphiPath ao PATH do processo atual
    $env:PATH = "$delphiPath;$env:PATH"
    
    Write-Host "🔧 Ambiente Delphi configurado:"
    Write-Host "   Pasta base: $PastaBase"
    Write-Host "   Pasta DCU: $PastaDcu"
    Write-Host "   Pasta saída: $PastaSaida"
    Write-Host "   Agile Lib UI: $agileLibUi"
    Write-Host "   Colibri Lib UI: $colibriLibUi"
    
    return $delphiPath
}

<#
.SYNOPSIS
    Gera as opções padrão de compilação para projetos Delphi
    
.DESCRIPTION
    Esta função gera uma string com as opções padrão de compilação utilizadas
    nos projetos Delphi da organização
    
.PARAMETER DelphiPath
    Caminhos das bibliotecas Delphi (separados por ponto e vírgula)
    
.PARAMETER PastaDcu
    Pasta para arquivos .dcu temporários
    
.PARAMETER PastaSaida
    Pasta onde os arquivos compilados serão gerados
    
.EXAMPLE
    Get-DelphiCompileOptions -DelphiPath "C:\lib1;C:\lib2" -PastaDcu "C:\temp" -PastaSaida "C:\output"
#>
function Get-DelphiCompileOptions {
    param(
        [Parameter(Mandatory=$true)]
        [string]$DelphiPath,
        
        [Parameter(Mandatory=$true)]
        [string]$PastaDcu,
        
        [Parameter(Mandatory=$true)]
        [string]$PastaSaida
    )
    
    $scopeNames = $env:DELPHI_SCOPE_NAMES
    $aliases = "Generics.Collections=System.Generics.Collections;Generics.Defaults=System.Generics.Defaults;WinTypes=Windows;WinProcs=Windows;DbiTypes=BDE;DbiProcs=BDE;DbiErrs=BDE"
    
    return "-H -B -Q -GD -W-SYMBOL_PLATFORM -W-UNIT_PLATFORM -U`"$DelphiPath`" -N`"$PastaDcu`" -E`"$PastaSaida`" -NS`"$scopeNames`" -A`"$aliases`""
}

# Exporta as funções para uso externo
Export-ModuleMember -Function Split-CommandLineArgs, Invoke-DelphiCompiler, Set-DelphiEnvironment, Get-DelphiCompileOptions
