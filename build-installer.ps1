<#
.SYNOPSIS
    Builds and packages ProLyric into both:
    1) A full self-contained package (dist\ProLyric-Full.exe & dist\ProLyric-Setup.exe)
    2) A small framework-dependent .exe (dist\ProLyric-Lite.exe & dist\ProLyric-Lite-Setup.exe)
       that prompts to download .NET 8.0 Desktop Runtime if absent.
#>
param(
    [switch]$SkipPublish = $false,
    [switch]$SkipInstaller = $false
)

$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $scriptDir

Write-Host "====================================================" -ForegroundColor Cyan
Write-Host "    Building ProLyric (Small + Full Packages)       " -ForegroundColor Cyan
Write-Host "====================================================" -ForegroundColor Cyan

$distDir    = Join-Path $scriptDir "dist"
$publishDir = Join-Path $distDir "publish"
$smallDir   = Join-Path $distDir "small"

if (-not (Test-Path $distDir)) {
    New-Item -ItemType Directory -Path $distDir | Out-Null
}

function Publish-ProLyricVariant {
    param(
        [string]$OutDir,
        [bool]$SelfContained,
        [string]$Label,
        [string]$StandaloneDest
    )

    Write-Host "`nPublishing ProLyric ($Label)..." -ForegroundColor Yellow

    if (Test-Path $OutDir) {
        Remove-Item $OutDir -Recurse -Force
    }

    $scFlag = if ($SelfContained) { "true" } else { "false" }
    $buildArgs = @(
        "build", "ProLyric\ProLyric.csproj",
        "-c", "Release",
        "-r", "win-x64",
        "-p:SelfContained=$scFlag"
    )

    & dotnet @buildArgs
    if ($LASTEXITCODE -ne 0) {
        Write-Error "dotnet build ($Label) failed with exit code $LASTEXITCODE."
        exit $LASTEXITCODE
    }

    $publishArgs = @(
        "publish", "ProLyric\ProLyric.csproj",
        "-c", "Release",
        "-r", "win-x64",
        "-p:SelfContained=$scFlag",
        "-p:PublishSingleFile=true",
        "-p:IncludeNativeLibrariesForSelfExtract=true",
        "-p:DebugType=none",
        "--no-build",
        "-o", $OutDir
    )
    if ($SelfContained) {
        $publishArgs += "-p:EnableCompressionInSingleFile=true"
    }

    & dotnet @publishArgs
    if ($LASTEXITCODE -ne 0) {
        Write-Error "dotnet publish ($Label) failed with exit code $LASTEXITCODE."
        exit $LASTEXITCODE
    }

    $builtExe = Join-Path $OutDir "ProLyric.exe"
    if (Test-Path $builtExe) {
        Copy-Item $builtExe $StandaloneDest -Force
        $sizeMb = [math]::Round((Get-Item $StandaloneDest).Length / 1MB, 2)
        Write-Host "Standalone EXE: $StandaloneDest ($sizeMb MB)" -ForegroundColor Green
    }
}

# 1. Publish Full (Self-Contained) & Small (Framework-Dependent) Single-File EXEs
if (-not $SkipPublish) {
    Publish-ProLyricVariant -OutDir $publishDir -SelfContained $true  -Label "Full / All Packages (Self-Contained)" -StandaloneDest (Join-Path $distDir "ProLyric-Full.exe")
    Publish-ProLyricVariant -OutDir $smallDir   -SelfContained $false -Label "Small EXE (Requires .NET 8 Desktop Runtime)" -StandaloneDest (Join-Path $distDir "ProLyric-Lite.exe")
} else {
    Write-Host "`nSkipping publish step as requested." -ForegroundColor Gray
}

if ($SkipInstaller) {
    Write-Host "`nSkipping installer compilation as requested." -ForegroundColor Gray
    exit 0
}

# 2. Locate Inno Setup Compiler (ISCC.exe)
Write-Host "`nLocating Inno Setup Compiler (ISCC.exe)..." -ForegroundColor Yellow

$isccPath = $null
$possiblePaths = @(
    (Get-Command ISCC.exe -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source -ErrorAction SilentlyContinue),
    "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
    "C:\Program Files\Inno Setup 6\ISCC.exe",
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    (Join-Path $env:ProgramFiles "Inno Setup 6\ISCC.exe"),
    (Join-Path ${env:ProgramFiles(x86)} "Inno Setup 6\ISCC.exe")
)

foreach ($path in $possiblePaths) {
    if ($path -and (Test-Path $path)) {
        $isccPath = $path
        break
    }
}

if (-not $isccPath) {
    Write-Warning "Inno Setup 6 (ISCC.exe) is not installed on this machine."
    Write-Host "Standalone EXEs are ready in: $distDir" -ForegroundColor Cyan
    Write-Host "Download Inno Setup 6: https://jrsoftware.org/isdl.php" -ForegroundColor Cyan
    Write-Host "Or install via winget: winget install --id JRSoftware.InnoSetup" -ForegroundColor Cyan
    exit 1
}

Write-Host "Found Inno Setup at: $isccPath" -ForegroundColor Green

# 3. Compile Full & Lite Installers
$issFile = Join-Path $scriptDir "installer.iss"
if (-not (Test-Path $issFile)) {
    Write-Error "Installer script '$issFile' not found!"
    exit 1
}

Write-Host "`nCompiling Full Installer (ProLyric-Setup.exe)..." -ForegroundColor Yellow
& $isccPath $issFile
if ($LASTEXITCODE -ne 0) {
    Write-Error "Full installer compilation failed with exit code $LASTEXITCODE."
    exit $LASTEXITCODE
}

Write-Host "`nCompiling Lite Installer (ProLyric-Lite-Setup.exe)..." -ForegroundColor Yellow
& $isccPath "/DLiteMode" $issFile
if ($LASTEXITCODE -ne 0) {
    Write-Error "Lite installer compilation failed with exit code $LASTEXITCODE."
    exit $LASTEXITCODE
}

Write-Host "`n====================================================" -ForegroundColor Green
Write-Host " Build & Packaging Complete!" -ForegroundColor Green
foreach ($artifact in @("ProLyric-Lite.exe", "ProLyric-Full.exe", "ProLyric-Lite-Setup.exe", "ProLyric-Setup.exe")) {
    $fullPath = Join-Path $distDir $artifact
    if (Test-Path $fullPath) {
        $sizeMb = [math]::Round((Get-Item $fullPath).Length / 1MB, 2)
        Write-Host "  - $artifact ($sizeMb MB)" -ForegroundColor White
    }
}
Write-Host "====================================================" -ForegroundColor Green
