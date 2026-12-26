# Opens and closes the single-file release executable. Extracts only to a disposable folder.
param([Parameter(Mandatory=$true)][string]$ExePath, [Parameter(Mandatory=$true)][string]$Commit)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$exe = (Resolve-Path -LiteralPath $ExePath).ProviderPath
if ((Split-Path -Leaf $exe) -notmatch '^BordadoLab-(\d+\.\d+\.\d+)-win-x64\.exe$') { throw "Unexpected name: $exe" }
$version = $Matches[1]
$info = (Get-Item -LiteralPath $exe).VersionInfo
if ($info.ProductVersion -ne "$version+$Commit") { throw "Unexpected product version: $($info.ProductVersion)" }

$extract = Join-Path ([IO.Path]::GetTempPath()) ('BordadoLab-exe-' + [guid]::NewGuid())
$start = New-Object System.Diagnostics.ProcessStartInfo
$start.FileName = $exe
$start.UseShellExecute = $false
# Apply only to the child process: hide any installed .NET.
$start.EnvironmentVariables['PATH'] = "$env:SystemRoot\System32;$env:SystemRoot"
$start.EnvironmentVariables['DOTNET_ROOT'] = Join-Path $extract 'no-shared-dotnet'
$start.EnvironmentVariables['DOTNET_ROOT_X64'] = $start.EnvironmentVariables['DOTNET_ROOT']
$start.EnvironmentVariables['DOTNET_BUNDLE_EXTRACT_BASE_DIR'] = $extract
$process = [System.Diagnostics.Process]::Start($start)
try {
    $timer = [Diagnostics.Stopwatch]::StartNew()
    do {
        Start-Sleep -Milliseconds 250
        $process.Refresh()
        if ($process.HasExited) { throw "Early exit: $($process.ExitCode)" }
        $ready = $process.MainWindowHandle -ne [IntPtr]::Zero -and
                 $process.MainWindowTitle -like "BordadoLab $version *" -and $process.Responding
    } until ($ready -or $timer.Elapsed.TotalSeconds -ge 60)
    if (-not $ready) { throw "No responsive window for version $version. Title: '$($process.MainWindowTitle)'" }
    $sample = @(Get-ChildItem -LiteralPath $extract -Recurse -File -Filter 'example.plt')
    if ($sample.Count -ne 1) { throw 'The bundled example was not extracted.' }
    Write-Host "Release startup OK: $($process.MainWindowTitle.Split(' ')[0..1] -join ' '), $($timer.ElapsedMilliseconds) ms"
    # The updater renames the running executable before putting the new one in its place.
    Move-Item -LiteralPath $exe -Destination "$exe.anterior"
    Copy-Item -LiteralPath "$exe.anterior" -Destination $exe
    $process.Refresh()
    if ($process.HasExited) { throw 'Replacing the executable stopped the program.' }
    Write-Host 'Executable replaced while running: OK'
    if (-not $process.CloseMainWindow() -or -not $process.WaitForExit(10000)) {
        throw 'Could not close the main window normally.'
    }
    if ($process.ExitCode -ne 0) { throw "Unexpected exit: $($process.ExitCode)" }
} finally {
    if (-not $process.HasExited) { $process.Kill(); $process.WaitForExit() }
    $process.Dispose()
    if (Test-Path -LiteralPath "$exe.anterior") { Move-Item -LiteralPath "$exe.anterior" -Destination $exe -Force }
    if (Test-Path -LiteralPath $extract) { Remove-Item -LiteralPath $extract -Recurse -Force -ErrorAction SilentlyContinue }
}
