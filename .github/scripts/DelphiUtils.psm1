# Módulo PowerShell para funções compartilhadas de compilação Delphi
# Este módulo contém funções utilitárias reutilizáveis para GitHub Actions que compilam projetos Delphi

<#
.SYNOPSIS
    Divide uma linha de comando em argumentos individuais respeitando aspas
    
.DESCRIPTION
    Esta função analisa uma string de linha de comando e divi  # Configura a versão do executável se fornecida
  $versionOptions = ""
  if (-not [string]::IsNullOrWhiteSpace($VersionString)) {
    $versionParts = $VersionString -split '\.' 
    if ($versionParts.Count -eq 4) {
      # Para Delphi XE2, as propriedades de versão devem ser definidas assim
      $versionOptions = @(
        "/p:VerInfo_MajorVer=`"$($versionParts[0])`"",
        "/p:VerInfo_MinorVer=`"$($versionParts[1])`"",
        "/p:VerInfo_Release=`"$($versionParts[2])`"",
        "/p:VerInfo_Build=`"$($versionParts[3])`"",
        "/p:VerInfo_Keys=`"FileVersion=$VersionString;ProductVersion=$VersionString`""
      ) -join " "
      Write-Host "ℹ️ Versão do executável definida: $VersionString"
    } else {
      Write-Output "::warning:: ⚠️ Formato de versão inválido: '$VersionString'. Esperado formato MAJOR.MINOR.RELEASE.BUILD (ex: 2.1.0.42)"
    }
  }ntos individuais,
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
    [Parameter(Mandatory = $true)]
    [string]$DelphiExe,
        
    [Parameter(Mandatory = $true)]
    [string]$ProjectFile,
        
    [Parameter(Mandatory = $true)]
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
    }
    else {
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
    [Parameter(Mandatory = $true)]
    [string]$PastaBase,
        
    [Parameter(Mandatory = $true)]
    [string]$PastaDcu,
        
    [Parameter(Mandatory = $true)]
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
    [Parameter(Mandatory = $true)]
    [string]$DelphiPath,
        
    [Parameter(Mandatory = $true)]
    [string]$PastaDcu,
        
    [Parameter(Mandatory = $true)]
    [string]$PastaSaida
  )
    
  $scopeNames = $env:DELPHI_SCOPE_NAMES
  $aliases = "Generics.Collections=System.Generics.Collections;Generics.Defaults=System.Generics.Defaults;WinTypes=Windows;WinProcs=Windows;DbiTypes=BDE;DbiProcs=BDE;DbiErrs=BDE"
    
  return "-H -B -Q -GD -W-SYMBOL_PLATFORM -W-UNIT_PLATFORM -U`"$DelphiPath`" -N`"$PastaDcu`" -E`"$PastaSaida`" -NS`"$scopeNames`" -A`"$aliases`""
}

<#
.SYNOPSIS
    Compila projetos Delphi XE2 usando MSBuild
    
.DESCRIPTION
    Esta função utiliza o MSBuild para compilar projetos Delphi XE2 (.dproj),
    configurando automaticamente os caminhos de saída para DCUs, BPLs e executáveis
    
.PARAMETER Dproj
    Caminho completo para o arquivo de projeto Delphi (.dproj)
    
.PARAMETER Config
    Configuração de build (Release ou Debug). Padrão: "Release"
    
.PARAMETER Platform
    Plataforma de destino (Win32, Win64). Padrão: "Win32"
    
.PARAMETER DcuOut
    Pasta de saída para arquivos .dcu. Padrão: "../../dcu"
    
.PARAMETER BplOut
    Pasta de saída para arquivos .bpl. Padrão: "../../dcu"
    
.PARAMETER ExeOut
    Pasta de saída para executáveis. Padrão: "temp"
    
.PARAMETER AdditionalUnitPaths
    Caminhos adicionais para busca de units e forms (separados por ponto e vírgula). Opcional: ""
    
.PARAMETER IncludeDebugInfo
    Se $true, inclui informações de debug no executável. Se $false (padrão), gera executável otimizado sem debug
    
.PARAMETER VersionString
    String de versão no formato MAJOR.MINOR.RELEASE.BUILD (ex: "2.1.0.42"). Se fornecida, define a versão do executável
    
.EXAMPLE
    Invoke-XE2MSBuild -Dproj "C:\src\MyApp.dproj"
    Compila o projeto usando configurações padrão (sem informações de debug)
    
.EXAMPLE
    Invoke-XE2MSBuild -Dproj "C:\src\MyApp.dproj" -Config "Debug" -Platform "Win64" -ExeOut "output"
    Compila o projeto em modo Debug para plataforma Win64 com pasta de saída customizada (sem informações de debug)
    
.EXAMPLE
    Invoke-XE2MSBuild -Dproj "C:\src\MyApp.dproj" -IncludeDebugInfo $true
    Compila o projeto incluindo informações de debug no executável
    
.EXAMPLE
    Invoke-XE2MSBuild -Dproj "C:\src\MyApp.dproj" -VersionString "2.1.0.42"
    Compila o projeto definindo a versão do executável como 2.1.0.42
    
.NOTES
    Esta função requer que o RAD Studio 9.0 (XE2) esteja instalado em:
    C:\Program Files (x86)\Embarcadero\RAD Studio\9.0\bin\rsvars.bat
    
    A função automaticamente cria as pastas de saída se não existirem
#>
function Invoke-XE2MSBuild {
  param(
    [string]$Dproj,
    [string]$Config = "Release",
    [string]$Platform = "Win32",
    [string]$DcuOut = "../../dcu",
    [string]$BplOut = "../../dcu",
    [string]$ExeOut = "temp",
    [string]$AdditionalUnitPaths = "",
    [bool]$IncludeDebugInfo = $false,
    [string]$VersionString = ""
  )

  Write-Host "Iniciando a compilação..."

  if (-not (Test-Path $Dproj)) { 
    throw "Arquivo de projeto não encontrado: $Dproj" 
  }

  if (-not (Test-Path $DcuOut)) { 
    Write-Host "📂 Criando pasta de output para as DCUs » $([System.IO.Path]::GetFullPath($DcuOut))"
    New-Item -Path $DcuOut -ItemType Directory -Force | Out-Null
  }

  if (-not (Test-Path $BplOut)) { 
    Write-Host "📂 Criando pasta de output para as BPLs » $([System.IO.Path]::GetFullPath($BplOut))"
    New-Item -Path $BplOut -ItemType Directory -Force | Out-Null
  }

  if (-not (Test-Path $ExeOut)) { 
    Write-Host "📂 Criando pasta de output para os EXEs » $([System.IO.Path]::GetFullPath($ExeOut))"
    New-Item -Path $ExeOut -ItemType Directory -Force | Out-Null
  }

  $rs = "C:\Program Files (x86)\Embarcadero\RAD Studio\9.0\bin\rsvars.bat"
  $ms = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe"
  $dcuOutFull = [System.IO.Path]::GetFullPath($DcuOut)
  Write-Host "ℹ️ Usando MSBUILD » `"$ms`""
  
  # Constrói o UnitSearchPath básico
  $basicUnitSearchPath = "$dcuOutFull;D:/Vcl/Xe2lib;D:/Vcl/Xe2bpl"
  
  # Adiciona caminhos adicionais se fornecidos
  if (-not [string]::IsNullOrWhiteSpace($AdditionalUnitPaths)) {
    $basicUnitSearchPath += ";$AdditionalUnitPaths"
  }
  
  $unitSearchPath = "/p:DCC_UnitSearchPath=`"$basicUnitSearchPath`""
  $dcuOutputPath = "/p:DCC_DcuOutput=`"$DcuOut`""
  $bplOutputPath = "/p:DCC_BplOutput=`"$BplOut`""
  $exeOutputPath = "/p:DCC_ExeOutput=`"$ExeOut`""
  
  # Configura opções de debug baseado no parâmetro IncludeDebugInfo
  if ($IncludeDebugInfo) {
    $debugOptions = @(
      "/p:DCC_DebugInformation=true",
      "/p:DCC_LocalDebugSymbols=true"
    ) -join " "
    Write-Host "ℹ️ Informações de debug serão incluídas no executável"
  } else {
    $debugOptions = @(
      "/p:DCC_DebugInformation=false",
      "/p:DCC_RemoteDebug=false",
      "/p:DCC_DebugInfoInExe=false",
      "/p:DCC_LocalDebugSymbols=false", 
      "/p:DCC_MapFile=0",
      "/p:DCC_SymbolReferenceInfo=0",
      "/p:DCC_Optimize=true",
      "/p:DCC_Define=`"RELEASE`"",
      "/p:DCC_Assertions=false",
      "/p:DCC_IOChecking=false",
      "/p:DCC_RangeChecking=false",
      "/p:DCC_OverflowChecking=false",
      "/p:DCC_StackFrames=false"
    ) -join " "
    Write-Host "ℹ️ Informações de debug foram desabilitadas (executável menor)"
  }
  
  # Configura a versão do executável se fornecida
  $versionOptions = ""
  if (-not [string]::IsNullOrWhiteSpace($VersionString)) {
    $versionParts = $VersionString -split '\.' 
    if ($versionParts.Count -eq 4) {
      # Para Delphi XE2, as propriedades de versão devem ser definidas assim
      $versionOptions = @(
        "/p:VerInfo_MajorVer=`"$($versionParts[0])`"",
        "/p:VerInfo_MinorVer=`"$($versionParts[1])`"",
        "/p:VerInfo_Release=`"$($versionParts[2])`"",
        "/p:VerInfo_Build=`"$($versionParts[3])`"",
        "/p:VerInfo_Keys=`"FileVersion=$VersionString;ProductVersion=$VersionString`""
      ) -join " "
      Write-Host "ℹ️ Versão do executável definida: $VersionString"
    } else {
      Write-Output "::warning:: ⚠️ Formato de versão inválido: '$VersionString'. Esperado formato MAJOR.MINOR.RELEASE.BUILD (ex: 2.1.0.42)"
    }
  }
  
  $cmd = "call `"$rs`" && `"$ms`" `"$Dproj`" /t:Build /p:Config=$Config;Platform=$Platform $exeOutputPath $dcuOutputPath $bplOutputPath $unitSearchPath $debugOptions $versionOptions"
  Write-Host "🔧 Comando: $cmd"
  cmd /c $cmd

  if ($LASTEXITCODE) { 
    throw "Build falhou ($LASTEXITCODE)" 
  }
}

<#
.SYNOPSIS
    Copia arquivos .dfm para a pasta DCU a partir de um arquivo .dproj
    
.DESCRIPTION
    Esta função busca recursivamente por arquivos .dfm na pasta um nível acima 
    do diretório do arquivo .dproj e os copia para a pasta DCU especificada
    
.PARAMETER DprojPath
    Caminho completo para o arquivo .dproj
    
.PARAMETER DcuFolder
    Pasta de destino onde os arquivos .dfm serão copiados
    
.EXAMPLE
    Copy-DfmsToDcuFolder -DprojPath "C:\src\prj\MyApp.dproj" -DcuFolder "C:\dcu"
    Busca .dfm em "C:\src" e copia para "C:\dcu"
    
.NOTES
    - Busca recursivamente na pasta um nível acima do diretório do .dproj
    - Cria a pasta DCU se ela não existir
    - Retorna o número de arquivos copiados
#>
function Copy-DfmsToDcuFolder {
  param(
    [Parameter(Mandatory = $true)]
    [string]$DprojPath,
        
    [Parameter(Mandatory = $true)]
    [string]$DcuFolder
  )
    
  # Valida se o arquivo .dproj existe
  if (-not (Test-Path $DprojPath)) {
    Write-Output "::warning:: ⚠️ Arquivo DPROJ não encontrado: $DprojPath"
    return 0
  }
    
  # Calcula a pasta de busca (um nível acima do diretório do .dproj)
  $diretorioDproj = [System.IO.Path]::GetDirectoryName($DprojPath)
  $pastaUmNivelAcima = [System.IO.Path]::GetDirectoryName($diretorioDproj)
    
  Write-Host "📂 Arquivo DPROJ: $DprojPath"
  Write-Host "📂 Diretório do DPROJ: $diretorioDproj"
  Write-Host "📂 Pasta de busca (um nível acima): $pastaUmNivelAcima"
  Write-Host "📂 Pasta DCU de destino: $DcuFolder"
    
  # Verifica se a pasta de busca existe
  if (-not (Test-Path $pastaUmNivelAcima)) {
    Write-Output "::warning:: ⚠️ Pasta de busca não encontrada: $pastaUmNivelAcima"
    return 0
  }
    
  # Garante que a pasta DCU existe
  if (-not (Test-Path $DcuFolder)) {
    New-Item -ItemType Directory -Path $DcuFolder -Force | Out-Null
    Write-Host "📁 Pasta DCU criada: $DcuFolder"
  }
    
  # Busca recursivamente por arquivos .dfm
  $totalCopiados = 0
  try {
    $arquivosDfm = Get-ChildItem -Path $pastaUmNivelAcima -Filter "*.dfm" -Recurse -File
        
    if ($arquivosDfm.Count -eq 0) {
      Write-Host "ℹ️ Nenhum arquivo .dfm encontrado em: $pastaUmNivelAcima"
    } else {
      Write-Host "📋 Encontrados $($arquivosDfm.Count) arquivo(s) .dfm em: $pastaUmNivelAcima"
            
      foreach ($dfm in $arquivosDfm) {
        $destino = Join-Path $DcuFolder $dfm.Name
                
        try {
          Copy-Item -Path $dfm.FullName -Destination $destino -Force
          Write-Host "✅ Copiado: $($dfm.Name)"
          $totalCopiados++
        }
        catch {
          Write-Output "::warning:: ⚠️ Erro ao copiar $($dfm.Name): $($_.Exception.Message)"
        }
      }
    }
  }
  catch {
    Write-Output "::warning:: ⚠️ Erro ao buscar arquivos .dfm em $pastaUmNivelAcima : $($_.Exception.Message)"
  }
    
  Write-Host "📄 Total de arquivos .dfm copiados: $totalCopiados"
  return $totalCopiados
}

<#
.SYNOPSIS
    Copia arquivos .log.config para a pasta de saída a partir de um arquivo .dproj
    
.DESCRIPTION
    Esta função busca por arquivos .log.config na mesma pasta do arquivo .dproj
    e os copia para a pasta de saída especificada.
    Útil para incluir configurações de log junto com os executáveis para o instalador.
    
.PARAMETER DprojPath
    Caminho completo para o arquivo .dproj
    
.PARAMETER OutputFolder
    Pasta de destino onde os arquivos .log.config serão copiados
    
.EXAMPLE
    Copy-LogConfigToOutput -DprojPath "C:\src\prj\MyApp.dproj" -OutputFolder "C:\output"
    Busca .log.config em "C:\src\prj" e copia para "C:\output"
    
.NOTES
    - Busca na mesma pasta do arquivo .dproj
    - Cria a pasta de saída se ela não existir
    - Retorna o número de arquivos copiados
#>
function Copy-LogConfigToOutput {
  param(
    [Parameter(Mandatory = $true)]
    [string]$DprojPath,
        
    [Parameter(Mandatory = $true)]
    [string]$OutputFolder
  )
    
  # Valida se o arquivo .dproj existe
  if (-not (Test-Path $DprojPath)) {
    Write-Output "::warning:: ⚠️ Arquivo DPROJ não encontrado: $DprojPath"
    return 0
  }
    
  # Obtém a pasta onde o .dproj está localizado
  $diretorioDproj = [System.IO.Path]::GetDirectoryName($DprojPath)
    
  Write-Host "📂 Arquivo DPROJ: $DprojPath"
  Write-Host "📂 Pasta de busca (mesma pasta do DPROJ): $diretorioDproj"
  Write-Host "📂 Pasta de saída de destino: $OutputFolder"
    
  # Garante que a pasta de saída existe
  if (-not (Test-Path $OutputFolder)) {
    New-Item -ItemType Directory -Path $OutputFolder -Force | Out-Null
    Write-Host "📁 Pasta de saída criada: $OutputFolder"
  }
    
  # Busca arquivos .log.config na mesma pasta do .dproj
  $totalCopiados = 0
  try {
    $arquivosLogConfig = Get-ChildItem -Path $diretorioDproj -Filter "*.log.config" -File
        
    if ($arquivosLogConfig.Count -eq 0) {
      Write-Host "ℹ️ Nenhum arquivo .log.config encontrado em: $diretorioDproj"
    } else {
      Write-Host "📋 Encontrados $($arquivosLogConfig.Count) arquivo(s) .log.config em: $diretorioDproj"
            
      foreach ($logConfig in $arquivosLogConfig) {
        $destino = Join-Path $OutputFolder $logConfig.Name
                
        try {
          Copy-Item -Path $logConfig.FullName -Destination $destino -Force
          Write-Host "✅ Copiado: $($logConfig.Name)"
          $totalCopiados++
        }
        catch {
          Write-Output "::warning:: ⚠️ Erro ao copiar $($logConfig.Name): $($_.Exception.Message)"
        }
      }
    }
  }
  catch {
    Write-Output "::warning:: ⚠️ Erro ao buscar arquivos .log.config em $diretorioDproj : $($_.Exception.Message)"
  }
    
  Write-Host "📄 Total de arquivos .log.config copiados: $totalCopiados"
  return $totalCopiados
}

<#
.SYNOPSIS
    Obtém a versão de um arquivo executável
    
.DESCRIPTION
    Esta função lê as informações de versão de um arquivo executável (.exe, .dll, .bpl)
    e retorna a versão no formato MAJOR.MINOR.RELEASE.BUILD
    
.PARAMETER FilePath
    Caminho completo para o arquivo executável
    
.EXAMPLE
    Get-FileVersion -FilePath "C:\output\MyApp.exe"
    Retorna: "2.1.0.42"
    
.NOTES
    - Retorna $null se o arquivo não existir ou não tiver informações de versão
    - Usa a classe [System.Diagnostics.FileVersionInfo] do .NET
#>
function Get-FileVersion {
  param(
    [Parameter(Mandatory = $true)]
    [string]$FilePath
  )
    
  # Verifica se o arquivo existe
  if (-not (Test-Path $FilePath)) {
    Write-Output "::warning:: ⚠️ Arquivo não encontrado: $FilePath"
    return $null
  }
    
  try {
    # Obtém informações de versão usando .NET
    $versionInfo = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($FilePath)
        
    # Verifica se tem informações de versão
    if ($null -eq $versionInfo.FileMajorPart) {
      Write-Output "::warning:: ⚠️ Arquivo não contém informações de versão: $FilePath"
      return $null
    }
        
    # Monta a string de versão
    $version = "$($versionInfo.FileMajorPart).$($versionInfo.FileMinorPart).$($versionInfo.FileBuildPart).$($versionInfo.FilePrivatePart)"
    return $version
  }
  catch {
    Write-Output "::warning:: ⚠️ Erro ao ler versão do arquivo $FilePath : $($_.Exception.Message)"
    return $null
  }
}

<#
.SYNOPSIS
    Valida se a versão do executável gerado corresponde à versão esperada
    
.DESCRIPTION
    Esta função lê a versão de um arquivo executável e compara com a versão esperada,
    exibindo mensagens de sucesso ou erro
    
.PARAMETER ExePath
    Caminho completo para o arquivo executável
    
.PARAMETER ExpectedVersion
    Versão esperada no formato MAJOR.MINOR.RELEASE.BUILD
    
.EXAMPLE
    Test-ExecutableVersion -ExePath "C:\output\MyApp.exe" -ExpectedVersion "2.1.0.42"
    
.NOTES
    - Retorna $true se as versões correspondem, $false caso contrário
    - Gera warning se o arquivo não existir ou não tiver informações de versão
#>
function Test-ExecutableVersion {
  param(
    [Parameter(Mandatory = $true)]
    [string]$ExePath,
        
    [Parameter(Mandatory = $true)]
    [string]$ExpectedVersion
  )
    
  Write-Host ""
  Write-Host "🔍 Validando versão do executável..."
  Write-Host "   Arquivo: $ExePath"
  Write-Host "   Versão esperada: $ExpectedVersion"
    
  # Obtém a versão do arquivo
  $actualVersion = Get-FileVersion -FilePath $ExePath
    
  if ($null -eq $actualVersion) {
    Write-Host "❌ Não foi possível obter a versão do executável"
    return $false
  }
    
  Write-Host "   Versão encontrada: $actualVersion"
    
  # Compara as versões
  if ($actualVersion -eq $ExpectedVersion) {
    Write-Host "✅ As versões correspondem."
    return $true
  }
  else {
    Write-Host "❌ Validação de versão falhou!"
    return $false
  }
}

<#
.SYNOPSIS
    Gera um arquivo de recurso (.rc) com informações de versão para Delphi
    
.DESCRIPTION
    Esta função cria ou sobrescreve um arquivo de recurso (.rc) com informações de versão
    no formato compatível com o compilador de recursos do Delphi (brcc32.exe)
    
.PARAMETER DprPath
    Caminho completo para o arquivo .dpr do projeto
    
.PARAMETER VersionString
    String de versão no formato MAJOR.MINOR.RELEASE.BUILD (ex: "2.1.0.42")
    
.PARAMETER ProductName
    Nome do produto (opcional, padrão: nome do arquivo .dpr sem extensão)
    
.PARAMETER CompanyName
    Nome da empresa (opcional, padrão: vazio)
    
.EXAMPLE
    New-DelphiVersionResource -DprPath "C:\src\MyApp.dpr" -VersionString "2.1.0.42"
    Cria o arquivo "C:\src\MyApp.Version.rc" com informações de versão
    
.NOTES
    - O arquivo .rc gerado é compatível com brcc32.exe do Delphi XE2
    - O arquivo é criado no mesmo diretório do .dpr com o sufixo .Version.rc
    - Retorna o caminho completo do arquivo .rc criado
#>
function New-DelphiVersionResource {
  param(
    [Parameter(Mandatory = $true)]
    [string]$DprPath,
        
    [Parameter(Mandatory = $true)]
    [string]$VersionString,
        
    [Parameter(Mandatory = $false)]
    [string]$ProductName = "",
        
    [Parameter(Mandatory = $false)]
    [string]$CompanyName = ""
  )
    
  # Valida se o arquivo .dpr existe
  if (-not (Test-Path $DprPath)) {
    Write-Output "::error:: ❌ Arquivo DPR não encontrado: $DprPath"
    return $null
  }
    
  # Valida o formato da versão
  $versionParts = $VersionString -split '\.'
  if ($versionParts.Count -ne 4) {
    Write-Output "::error:: ❌ Formato de versão inválido: '$VersionString'. Esperado formato MAJOR.MINOR.RELEASE.BUILD (ex: 2.1.0.42)"
    return $null
  }
    
  # Valida que cada parte é um número
  foreach ($part in $versionParts) {
    $number = 0
    if (-not [int]::TryParse($part, [ref]$number)) {
      Write-Output "::error:: ❌ Formato de versão inválido: '$VersionString'. Todas as partes devem ser números"
      return $null
    }
  }
    
  # Define o nome do produto baseado no nome do .dpr se não fornecido
  if ([string]::IsNullOrWhiteSpace($ProductName)) {
    $ProductName = [System.IO.Path]::GetFileNameWithoutExtension($DprPath)
  }
    
  # Cria o caminho do arquivo .rc
  $dprDir = [System.IO.Path]::GetDirectoryName($DprPath)
  $dprBaseName = [System.IO.Path]::GetFileNameWithoutExtension($DprPath)
  $rcPath = Join-Path $dprDir "$dprBaseName.Version.rc"
    
  Write-Host "ℹ️ Gerando arquivo de recurso de versão..."
  Write-Host "   Arquivo DPR: $DprPath"
  Write-Host "   Versão: $VersionString"
  Write-Host "   Produto: $ProductName"
  Write-Host "   Arquivo RC: $rcPath"
    
  # Converte a versão para o formato do Windows (virgulas ao invés de pontos)
  $versionComma = $VersionString.Replace('.', ',')
    
  # Gera o conteúdo do arquivo .rc
  $rcContent = @"
1 VERSIONINFO
FILEVERSION $versionComma
PRODUCTVERSION $versionComma
FILEFLAGSMASK 0x3fL
FILEFLAGS 0x0L
FILEOS 0x40004L
FILETYPE 0x1L
FILESUBTYPE 0x0L
BEGIN
    BLOCK "StringFileInfo"
    BEGIN
        BLOCK "040904B0"
        BEGIN
            VALUE "CompanyName", "$CompanyName"
            VALUE "FileDescription", "$ProductName"
            VALUE "FileVersion", "$VersionString"
            VALUE "InternalName", "$dprBaseName"
            VALUE "LegalCopyright", ""
            VALUE "OriginalFilename", "$dprBaseName.exe"
            VALUE "ProductName", "$ProductName"
            VALUE "ProductVersion", "$VersionString"
        END
    END
    BLOCK "VarFileInfo"
    BEGIN
        VALUE "Translation", 0x409, 1200
    END
END
"@
    
  try {
    # Escreve o arquivo .rc
    Set-Content -Path $rcPath -Value $rcContent -Encoding ASCII
    Write-Host "✅ Arquivo de recurso criado com sucesso: $rcPath"
    return $rcPath
  }
  catch {
    Write-Output "::error:: ❌ Erro ao criar arquivo de recurso: $($_.Exception.Message)"
    return $null
  }
}

# Exporta as funções para uso externo
Export-ModuleMember -Function Split-CommandLineArgs, Invoke-DelphiCompiler, Set-DelphiEnvironment, Get-DelphiCompileOptions, Invoke-XE2MSBuild, Copy-DfmsToDcuFolder, Copy-LogConfigToOutput, Get-FileVersion, Test-ExecutableVersion, New-DelphiVersionResource
