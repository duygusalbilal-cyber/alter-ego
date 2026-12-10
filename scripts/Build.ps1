$ErrorActionPreference = "Stop"

if ($env:GITHUB_ACTIONS -ne "true") {
    throw "Build must run on GitHub Actions."
}

Set-Location (Split-Path $PSScriptRoot -Parent)

dotnet restore src/AlterEgo.App/AlterEgo.App.csproj
if ($LASTEXITCODE -ne 0) { throw "Restore failed." }

dotnet build src/AlterEgo.App/AlterEgo.App.csproj `
    -c Release --no-restore
if ($LASTEXITCODE -ne 0) { throw "Build failed." }