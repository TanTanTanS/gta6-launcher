# tools/check-l10n.ps1 - fail when a UI string has no translation in src/l10n.cs
# Usage: powershell -File tools/check-l10n.ps1  (exit code 1 if any key is missing)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$srcPath = Join-Path $root 'src\GtaLauncher.cs'
$l10nPath = Join-Path $root 'src\l10n.cs'
if(-not (Test-Path $srcPath)){ throw ('missing ' + $srcPath) }
if(-not (Test-Path $l10nPath)){ throw ('missing ' + $l10nPath) }
$src = [IO.File]::ReadAllText($srcPath, [Text.Encoding]::UTF8)
$l10 = [IO.File]::ReadAllText($l10nPath, [Text.Encoding]::UTF8)
$used = New-Object System.Collections.Generic.List[string]
$seen = New-Object System.Collections.Generic.HashSet[string]
foreach($m in [regex]::Matches($src, 'L\.T\("([^"]*)"\)')) {
  $k = $m.Groups[1].Value
  if($seen.Add($k)){ $used.Add($k) }
}
$known = New-Object System.Collections.Generic.HashSet[string]
foreach($m in [regex]::Matches($l10, 'd\["([^"]*)"\]')) { [void]$known.Add($m.Groups[1].Value) }
$missing = @($used | Where-Object { -not $known.Contains($_) } | Sort-Object)
Write-Output ('UI strings: ' + $used.Count + '  translated: ' + ($used.Count - $missing.Count) + '  missing: ' + $missing.Count)
if($missing.Count -gt 0){
  $missing | ForEach-Object { Write-Output ('  missing: ' + $_) }
  exit 1
}
Write-Output 'OK: every L.T() string has a translation.'