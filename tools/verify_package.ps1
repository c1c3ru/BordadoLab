# Compares an extracted QA package with its manifest. Reads files only; changes nothing.
param([string]$PackageRoot = $PSScriptRoot)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = (Resolve-Path -LiteralPath $PackageRoot).ProviderPath
$manifestPath = Join-Path $root 'MANIFESTO.json'
$manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
if ($manifest.commit -notmatch '^[0-9a-f]{40}$' -or @($manifest.files).Count -eq 0) {
    throw 'Invalid manifest.'
}

$expected = @{}
foreach ($file in $manifest.files) { $expected[$file.path] = $file.sha256 }
$problems = @()
$checked = 0
foreach ($file in Get-ChildItem -LiteralPath $root -Recurse -File -Force) {
    if ($file.FullName -eq $manifestPath) { continue }
    $path = $file.FullName.Substring($root.TrimEnd('\', '/').Length + 1).Replace('\', '/')
    if (-not $expected.ContainsKey($path)) { $problems += "Unexpected file: $path"; continue }
    $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    if ($hash -ne $expected[$path]) { $problems += "Changed file: $path" }
    $expected.Remove($path)
    $checked++
}
foreach ($path in $expected.Keys) { $problems += "Missing file: $path" }
if ($problems.Count -gt 0) { throw ("Package refused.`n" + ($problems -join "`n")) }

Write-Host "Commit $($manifest.commit)"
Write-Host "Package files OK: $checked"
