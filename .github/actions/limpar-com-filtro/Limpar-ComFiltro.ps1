param (
    [Parameter(Mandatory = $true)]
    [string]$PatternInput,
    [string]$BasePath = ".",
    [bool]$ContinueOnError = $true,
    [bool]$VerboseMode = $false
)

Write-Output "::group::🧹 Iniciando limpeza com filtros"

# Validar entrada
if ([string]::IsNullOrWhiteSpace($PatternInput)) {
    Write-Output "::error:: ❌ Nenhum padrão fornecido"
    exit 1
}

# Verificar se o caminho base existe
if (-not (Test-Path $BasePath)) {
    Write-Output "::error:: ❌ Caminho base não encontrado: $BasePath"
    exit 1
}

Write-Host "📂 Caminho base: $BasePath"
Write-Host "🎯 Padrões: $PatternInput"

# Separar os padrões com base em | ou nova linha
$rawPatterns = $PatternInput -split "[\|`n`r]+" | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }

if ($rawPatterns.Count -eq 0) {
    Write-Output "::error:: ❌ Nenhum padrão válido encontrado"
    exit 1
}

Write-Host "🔍 Processando $($rawPatterns.Count) padrão(s):"
$rawPatterns | ForEach-Object { Write-Host "  - $_" }

# Converter para regex no estilo do exemplo anterior
$regexPatterns = @()

foreach ($pattern in $rawPatterns) {
    # Normalize path separators
    $pattern = $pattern.Trim() -replace '/', '\\'

    # Transform glob into simple regex (rústico mas funcional)
    $pattern = [Regex]::Escape($pattern)
    $pattern = $pattern -replace '\\\*\\\*', '.*'
    $pattern = $pattern -replace '\\\*', '[^\\]*'
    $pattern = "^.*$pattern$"

    $regexPatterns += $pattern
    
    if ($VerboseMode) {
        Write-Host "🔍 Padrão regex: $pattern"
    }
}

Write-Output "::endgroup::"

$filesRemoved = 0
$foldersRemoved = 0
$hasErrors = $false

# 1. Remover arquivos que batem com os padrões
Write-Output "::group::🗑️ Removendo arquivos"

try {
    $filesToRemove = Get-ChildItem -Path $BasePath -Recurse -File -Force -ErrorAction SilentlyContinue | Where-Object {
        $relativePath = $_.FullName
        foreach ($regex in $regexPatterns) {
            if ($relativePath -match $regex) { 
                if ($VerboseMode) {
                    Write-Host "✅ Arquivo corresponde ao padrão '$regex': $relativePath"
                }
                return $true 
            }
        }
        return $false
    }

    Write-Host "🎯 Encontrados $($filesToRemove.Count) arquivo(s) para remoção"

    $filesToRemove | ForEach-Object {
        try {
            Remove-Item -Path $_.FullName -Force -ErrorAction Stop
            $filesRemoved++
            Write-Host "🗑️ Removido: $($_.FullName)"
        } catch {
            $hasErrors = $true
            $errorMsg = "❌ Falha ao remover $($_.FullName): $_"
            if ($ContinueOnError) {
                Write-Output "::warning:: $errorMsg"
            } else {
                Write-Output "::error:: $errorMsg"
                Write-Output "::endgroup::"
                exit 1
            }
        }
    }
} catch {
    $hasErrors = $true
    $errorMsg = "❌ Erro durante busca de arquivos: $_"
    if ($ContinueOnError) {
        Write-Output "::warning:: $errorMsg"
    } else {
        Write-Output "::error:: $errorMsg"
        Write-Output "::endgroup::"
        exit 1
    }
}

Write-Output "::endgroup::"

# 2. Remover pastas vazias recursivamente
Write-Output "::group::📁 Removendo pastas vazias"

try {
    do {
        $emptyDirs = Get-ChildItem -Path $BasePath -Directory -Recurse -Force -ErrorAction SilentlyContinue |
            Where-Object {
                ($_ | Get-ChildItem -Force -ErrorAction SilentlyContinue).Count -eq 0
            }

        if ($emptyDirs.Count -gt 0) {
            Write-Host "🎯 Encontradas $($emptyDirs.Count) pasta(s) vazia(s)"
        }

        foreach ($dir in $emptyDirs) {
            try {
                Remove-Item -Path $dir.FullName -Force -Recurse -ErrorAction Stop
                $foldersRemoved++
                Write-Host "🗑️ Pasta vazia removida: $($dir.FullName)"
            } catch {
                $hasErrors = $true
                $errorMsg = "⚠️ Falha ao remover pasta $($dir.FullName): $_"
                if ($ContinueOnError) {
                    Write-Output "::warning:: $errorMsg"
                } else {
                    Write-Output "::error:: $errorMsg"
                    Write-Output "::endgroup::"
                    exit 1
                }
            }
        }
    } while ($emptyDirs.Count -gt 0)
} catch {
    $hasErrors = $true
    $errorMsg = "❌ Erro durante remoção de pastas vazias: $_"
    if ($ContinueOnError) {
        Write-Output "::warning:: $errorMsg"
    } else {
        Write-Output "::error:: $errorMsg"
        Write-Output "::endgroup::"
        exit 1
    }
}

Write-Output "::endgroup::"

# Definir outputs para o GitHub Actions
Write-Output "files-removed=$filesRemoved" >> $env:GITHUB_OUTPUT
Write-Output "folders-removed=$foldersRemoved" >> $env:GITHUB_OUTPUT
Write-Output "success=$(-not $hasErrors)" >> $env:GITHUB_OUTPUT

# Resumo final
Write-Output "::group::📊 Resumo da operação"
Write-Host "✅ Arquivos removidos: $filesRemoved"
Write-Host "✅ Pastas vazias removidas: $foldersRemoved"
if ($hasErrors) {
    Write-Host "⚠️ Operação concluída com alguns erros"
} else {
    Write-Host "🎉 Operação concluída com sucesso!"
}
Write-Output "::endgroup::"

# Exit code baseado no resultado e configuração
if ($hasErrors -and -not $ContinueOnError) {
    exit 1
} else {
    exit 0
}
