$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
dotnet run --project Tests -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet build Desktop -c Release
exit $LASTEXITCODE
