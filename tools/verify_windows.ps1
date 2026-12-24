# Runs against a trusted local QA build. Does not invoke dotnet or change machine settings.
param([Parameter(Mandatory=$true)][string]$PackagePath)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$package = (Resolve-Path -LiteralPath $PackagePath).ProviderPath
if (-not [Environment]::Is64BitProcess) { throw 'Use 64-bit PowerShell.' }
foreach ($file in @('BordadoLab.exe','BordadoLab.dll','Core.dll','coreclr.dll','hostfxr.dll',
                    'hostpolicy.dll','System.Windows.Forms.dll','samples/example.plt')) {
    if (-not (Test-Path -LiteralPath (Join-Path $package $file) -PathType Leaf)) {
        throw "Missing QA file: $file"
    }
}
$config = Get-Content -LiteralPath (Join-Path $package 'BordadoLab.runtimeconfig.json') -Raw | ConvertFrom-Json
$options = $config.runtimeOptions
if ($options.tfm -ne 'net10.0') { throw "Unexpected TFM: $($options.tfm)" }
foreach ($name in @('Microsoft.NETCore.App','Microsoft.WindowsDesktop.App')) {
    $matchesForName = @($options.includedFrameworks | Where-Object { $_.name -eq $name })
    if ($matchesForName.Count -ne 1 -or $matchesForName[0].version -notmatch '^10\.0\.\d+$') {
        throw "Missing or unexpected local runtime: $name"
    }
    Write-Host "Bundled $name $($matchesForName[0].version)"
}

$start = New-Object System.Diagnostics.ProcessStartInfo
$start.FileName = Join-Path $package 'BordadoLab.exe'
$start.WorkingDirectory = $package
$start.UseShellExecute = $false
# Apply only to the child process. The CI host itself still has an SDK.
$start.EnvironmentVariables['PATH'] = "$env:SystemRoot\System32;$env:SystemRoot"
$start.EnvironmentVariables['DOTNET_ROOT'] = Join-Path $package 'no-shared-dotnet'
$start.EnvironmentVariables['DOTNET_ROOT_X64'] = $start.EnvironmentVariables['DOTNET_ROOT']
$start.EnvironmentVariables['DOTNET_MULTILEVEL_LOOKUP'] = '0'
$process = [System.Diagnostics.Process]::Start($start)
try {
    $timer = [Diagnostics.Stopwatch]::StartNew()
    do {
        Start-Sleep -Milliseconds 250
        $process.Refresh()
        if ($process.HasExited) { throw "Early exit: $($process.ExitCode)" }
        $ready = $process.MainWindowHandle -ne [IntPtr]::Zero -and
                 $process.MainWindowTitle -like 'BordadoLab*' -and $process.Responding
    } until ($ready -or $timer.Elapsed.TotalSeconds -ge 30)
    if (-not $ready) { throw 'The main window did not respond in 30 seconds.' }
    $runtime = @($process.Modules | Where-Object { $_.ModuleName -eq 'coreclr.dll' })
    if ($runtime.Count -ne 1 -or $runtime[0].FileName -ne (Join-Path $package 'coreclr.dll')) {
        throw 'The CLR was not loaded from the QA folder.'
    }
    Write-Host "OS $([Environment]::OSVersion.VersionString), $env:PROCESSOR_ARCHITECTURE"
    Write-Host "QA startup OK: responsive window, local CLR, $($timer.ElapsedMilliseconds) ms"
    if (-not $process.CloseMainWindow() -or -not $process.WaitForExit(10000)) {
        throw 'Could not close the main window normally.'
    }
    if ($process.ExitCode -ne 0) { throw "Unexpected exit: $($process.ExitCode)" }
} finally {
    if (-not $process.HasExited) { $process.Kill() }
    $process.Dispose()
}
