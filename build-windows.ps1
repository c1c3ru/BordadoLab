$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
dotnet run --project Tests -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet publish Desktop -c Release -r win-x64 --self-contained true -o publish
exit $LASTEXITCODE
