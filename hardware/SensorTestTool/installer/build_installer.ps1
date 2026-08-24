# Build AuraSensorTestTool Windows installer (KO/EN/ZH)
$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
$Stage = Join-Path $PSScriptRoot "stage"
$Output = Join-Path $PSScriptRoot "output"
$Iss = Join-Path $PSScriptRoot "AuraSensorTestTool.iss"
$SamplesSrc = Join-Path (Split-Path -Parent $Root) "samples"
$Utf8Bom = New-Object System.Text.UTF8Encoding $true

function Write-Utf8BomFile([string]$Path, [string]$Text) {
    [System.IO.File]::WriteAllText($Path, $Text.TrimEnd() + "`r`n", $Utf8Bom)
}

Write-Host "=== AuraSensorTestTool Installer Build ===" -ForegroundColor Cyan

# Ensure info files exist with UTF-8 BOM (Inno Setup requirement)
Write-Host "[0/4] Ensuring UTF-8 BOM info files..."
$infoKo = Join-Path $PSScriptRoot "info_ko.txt"
$infoEn = Join-Path $PSScriptRoot "info_en.txt"
$infoZh = Join-Path $PSScriptRoot "info_zh.txt"
if (-not (Test-Path $infoKo)) { throw "Missing info_ko.txt" }
if (-not (Test-Path $infoEn)) { throw "Missing info_en.txt" }
if (-not (Test-Path $infoZh)) { throw "Missing info_zh.txt" }
foreach ($f in @($infoKo, $infoEn, $infoZh, $Iss)) {
    $bytes = [IO.File]::ReadAllBytes($f)
    $hasBom = ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF)
    if (-not $hasBom) {
        $text = [IO.File]::ReadAllText($f)
        [IO.File]::WriteAllText($f, $text, $Utf8Bom)
        Write-Host "  Added BOM: $(Split-Path $f -Leaf)"
    }
}

$zhIsl = Join-Path $PSScriptRoot "ChineseSimplified.isl"
if (-not (Test-Path $zhIsl)) {
    throw "Missing ChineseSimplified.isl next to the .iss file"
}

# 1) Publish self-contained single-file
Write-Host "[1/4] Publishing self-contained app..."
if (Test-Path $Stage) { Remove-Item $Stage -Recurse -Force }
New-Item -ItemType Directory -Path $Stage -Force | Out-Null

dotnet publish (Join-Path $Root "SensorTestTool.csproj") `
    -c Release `
    -r win-x86 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -o $Stage `
    --nologo -v q

if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }
Get-ChildItem $Stage -Filter "*.pdb" -ErrorAction SilentlyContinue | Remove-Item -Force

# 2) Samples only (info texts come from installer folder with BOM)
Write-Host "[2/4] Copying samples..."
$SamplesDst = Join-Path $Stage "samples"
New-Item -ItemType Directory -Path $SamplesDst -Force | Out-Null
if (Test-Path $SamplesSrc) {
    Copy-Item (Join-Path $SamplesSrc "*") $SamplesDst -Recurse -Force
}

# 3) Find Inno Setup
Write-Host "[3/4] Locating Inno Setup..."
$Iscc = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $Iscc) {
    throw "Inno Setup 6 not found."
}

# 4) Compile
Write-Host "[4/4] Compiling installer with: $Iscc"
if (Test-Path $Output) { Remove-Item $Output -Recurse -Force }
New-Item -ItemType Directory -Path $Output -Force | Out-Null

Push-Location $PSScriptRoot
try {
    & $Iscc $Iss
    if ($LASTEXITCODE -ne 0) { throw "ISCC compile failed" }
}
finally {
    Pop-Location
}

$setup = Get-ChildItem $Output -Filter "*.exe" | Select-Object -First 1
$hw = Split-Path -Parent $Root
Copy-Item $setup.FullName (Join-Path $hw $setup.Name) -Force
Write-Host ""
Write-Host "SUCCESS: $($setup.FullName)" -ForegroundColor Green
Write-Host "Copied to: $(Join-Path $hw $setup.Name)"
Write-Host "Size: $([math]::Round($setup.Length/1MB, 2)) MB"
