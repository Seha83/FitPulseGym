$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$releaseDir = Join-Path $root "src\FitPulse.UI\bin\Release\net10.0-windows"
$payloadDir = Join-Path $PSScriptRoot "FitPulse.Setup\Payload"
$zipPath = Join-Path $payloadDir "FitPulseApp.zip"
$outDir = Join-Path $PSScriptRoot "output"

Write-Host "[1/3] FitPulseGym Release derleniyor..."
dotnet build (Join-Path $root "FitPulseGym.sln") -c Release
if ($LASTEXITCODE -ne 0) { throw "FitPulseGym Release derleme basarisiz!" }

Write-Host "[2/3] Release dosyalari sikistiriliyor -> $zipPath"
New-Item -ItemType Directory -Force -Path $payloadDir | Out-Null
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }

Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($releaseDir, $zipPath, [System.IO.Compression.CompressionLevel]::Optimal, $false)

Write-Host "[3/3] FitPulseGym_Setup.exe derleniyor..."
dotnet build (Join-Path $PSScriptRoot "FitPulse.Setup\FitPulse.Setup.csproj") -c Release

$setupExe = Join-Path $PSScriptRoot "FitPulse.Setup\bin\Release\net48\FitPulseGym_Setup.exe"
Copy-Item $setupExe (Join-Path $outDir "FitPulseGym_Setup.exe") -Force
Write-Host "TAMAMLANDI: $(Join-Path $outDir 'FitPulseGym_Setup.exe')"
