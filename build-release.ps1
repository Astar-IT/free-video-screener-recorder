# ============================================================================
# Free Screen Recorder — Release Build Script
# Developed by ASTAR IT (https://astar-it.com)
# ============================================================================
#
# Использование:
#   .\build-release.ps1              — собрать portable exe
#   .\build-release.ps1 -Installer   — собрать portable + инсталлятор
#
# Требования:
#   - .NET 8.0 SDK
#   - Inno Setup 6+ (для -Installer), ISCC.exe в PATH или стандартный путь
# ============================================================================

param(
    [switch]$Installer
)

$ErrorActionPreference = "Stop"

$rootDir = $PSScriptRoot
$projectDir = "$rootDir\src\FreeScreenRecorder"
$publishDir = "$rootDir\publish"
$releaseDir = "$rootDir\release"
$version = "1.1.0"

Write-Host ""
Write-Host "============================================" -ForegroundColor Cyan
Write-Host " Free Screen Recorder v$version"  -ForegroundColor Cyan
Write-Host " Build by ASTAR IT (astar-it.com)" -ForegroundColor Cyan
Write-Host "============================================" -ForegroundColor Cyan
Write-Host ""

# --- Шаг 1: Очистка ---
Write-Host "[1/4] Cleaning..." -ForegroundColor Yellow
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
if (Test-Path $releaseDir) { Remove-Item $releaseDir -Recurse -Force }
New-Item -ItemType Directory -Path $releaseDir -Force | Out-Null

# --- Шаг 2: Генерация иконки (если нет) ---
$iconPath = "$projectDir\app.ico"
if (-not (Test-Path $iconPath)) {
    Write-Host "[2/4] Generating icon..." -ForegroundColor Yellow
    dotnet run --project "$rootDir\tools\GenerateIcon.csproj" -- $iconPath
    if ($LASTEXITCODE -ne 0) { throw "Icon generation failed" }
} else {
    Write-Host "[2/4] Icon exists, skipping." -ForegroundColor Green
}

# --- Шаг 3: Publish (self-contained single file) ---
Write-Host "[3/4] Publishing self-contained exe..." -ForegroundColor Yellow
dotnet publish $projectDir `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -o $publishDir

if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

$exePath = "$publishDir\FreeScreenRecorder.exe"
$exeSize = (Get-Item $exePath).Length / 1MB
Write-Host "  Published: $exePath ($([math]::Round($exeSize, 1)) MB)" -ForegroundColor Green

# Копируем portable exe в release
Copy-Item $exePath "$releaseDir\FreeScreenRecorder.exe"
Write-Host "  Portable: $releaseDir\FreeScreenRecorder.exe" -ForegroundColor Green

# --- Шаг 4: Installer (опционально) ---
if ($Installer) {
    Write-Host "[4/4] Building installer (Inno Setup)..." -ForegroundColor Yellow

    # Ищем ISCC.exe
    $iscc = $null
    $isccPaths = @(
        "ISCC.exe",
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "${env:ProgramFiles}\Inno Setup 6\ISCC.exe",
        "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
        "C:\Program Files\Inno Setup 6\ISCC.exe"
    )

    foreach ($p in $isccPaths) {
        if (Get-Command $p -ErrorAction SilentlyContinue) {
            $iscc = $p
            break
        }
        if (Test-Path $p) {
            $iscc = $p
            break
        }
    }

    if (-not $iscc) {
        Write-Host "  WARNING: Inno Setup (ISCC.exe) not found!" -ForegroundColor Red
        Write-Host "  Download from: https://jrsoftware.org/isinfo.php" -ForegroundColor Yellow
        Write-Host "  Skipping installer build." -ForegroundColor Yellow
    } else {
        Write-Host "  Using: $iscc" -ForegroundColor Gray
        & $iscc "$rootDir\installer\setup.iss"
        if ($LASTEXITCODE -ne 0) { throw "Inno Setup failed" }

        $setupExe = Get-ChildItem "$releaseDir\FreeScreenRecorder-Setup-*.exe" | Select-Object -First 1
        if ($setupExe) {
            $setupSize = $setupExe.Length / 1MB
            Write-Host "  Installer: $($setupExe.FullName) ($([math]::Round($setupSize, 1)) MB)" -ForegroundColor Green
        }
    }
} else {
    Write-Host "[4/4] Installer skipped (use -Installer flag to build)." -ForegroundColor Gray
}

# --- Результат ---
Write-Host ""
Write-Host "============================================" -ForegroundColor Green
Write-Host " BUILD COMPLETE" -ForegroundColor Green
Write-Host "============================================" -ForegroundColor Green
Write-Host ""
Write-Host " Output:" -ForegroundColor White
Get-ChildItem $releaseDir | ForEach-Object {
    $size = $_.Length / 1MB
    Write-Host "   $($_.Name) ($([math]::Round($size, 1)) MB)" -ForegroundColor White
}
Write-Host ""
Write-Host " Developed by ASTAR IT - astar-it.com" -ForegroundColor Cyan
Write-Host ""
