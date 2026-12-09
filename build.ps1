#requires -Version 5.1
<#
  Builds Larp-Launcher.exe from src/ + assets/ with the .NET Framework C# compiler.
  Usage:  powershell -ExecutionPolicy Bypass -File build.ps1 [-Out dist\Larp-Launcher.exe]
#>
param([string]$Out = "dist\Larp-Launcher.exe")

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSCommandPath

function ToBase64([string]$path) {
    if (-not (Test-Path $path)) { return '' }
    return [Convert]::ToBase64String([IO.File]::ReadAllBytes($path))
}

Write-Host "Building from $root"
$src = Get-Content (Join-Path $root 'src\GtaLauncher.cs') -Raw -Encoding UTF8
$map = @{
    '__B64_BG__'       = Join-Path $root 'assets\bg.jpg'
    '__B64_SETTINGS__' = Join-Path $root 'assets\settings.ini'
    '__B64_CONTROLS__' = Join-Path $root 'assets\controls.ini'
    '__B64_LOGO__'     = Join-Path $root 'assets\logo.png'
}
foreach ($k in $map.Keys) {
    $b64 = ToBase64 $map[$k]
    if (-not $b64) { Write-Warning "missing $($map[$k]) - placeholder left (launcher still builds)" }
    $src = $src.Replace($k, $b64)
}

# 背景轮播图打包成 zip 再 base64 注入
$bgDir = Join-Path $root 'assets\backgrounds'
if (Test-Path $bgDir) {
    $zipPath = Join-Path $env:TEMP ("larp-bgs-" + [guid]::NewGuid().ToString('N') + ".zip")
    if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::CreateFromDirectory($bgDir, $zipPath, [IO.Compression.CompressionLevel]::NoCompression, $false)
    $src = $src.Replace('__B64_BGS__', [Convert]::ToBase64String([IO.File]::ReadAllBytes($zipPath)))
    Remove-Item $zipPath -Force
} else {
    Write-Warning 'assets/backgrounds not found - slideshow disabled'
    $src = $src.Replace('__B64_BGS__', '')
}
$tmp = Join-Path $env:TEMP ("larp-launcher-build-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force $tmp | Out-Null
$tmpCs = Join-Path $tmp 'GtaLauncher.cs'
# With a BOM: csc (the .NET Framework one) reads a BOM-less file as the ANSI code page and the
# Chinese strings break it. pwsh 7's -Encoding UTF8 writes no BOM, so write it here by hand.
[IO.File]::WriteAllText($tmpCs, $src, (New-Object System.Text.UTF8Encoding($true)))

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'csc.exe (.NET Framework 4) not found' }

$outDir = Join-Path $root (Split-Path -Parent $Out)
if (-not (Test-Path $outDir)) { New-Item -ItemType Directory -Force $outDir | Out-Null }
$exe = Join-Path $root $Out

& $csc /nologo /target:winexe /platform:anycpu /codepage:65001 `
    /win32icon:"$(Join-Path $root 'assets\larp.ico')" `
    /win32manifest:"$(Join-Path $root 'assets\app.manifest')" `
    /out:"$exe" `
    /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll `
    /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
    "$tmpCs" (Join-Path $root 'src\l10n.cs')
if ($LASTEXITCODE -ne 0) { throw "csc failed with exit code $LASTEXITCODE" }
Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue

$size = [math]::Round((Get-Item $exe).Length / 1KB)
Write-Host "Built $exe ($size KB)" -ForegroundColor Green