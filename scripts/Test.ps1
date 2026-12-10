$ErrorActionPreference = "Stop"

if ($env:GITHUB_ACTIONS -ne "true") {
    throw "Tests must run on GitHub Actions."
}

Set-Location (Split-Path $PSScriptRoot -Parent)

dotnet test tests/AlterEgo.Tests/AlterEgo.Tests.csproj `
    -c Release `
    --logger "trx;LogFileName=AlterEgo.Tests.trx" `
    --results-directory artifacts/TestResults

if ($LASTEXITCODE -ne 0) { throw "Tests failed." }