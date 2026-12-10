$ErrorActionPreference = "Stop"

if ($env:GITHUB_ACTIONS -ne "true") {
    throw "Publish must run on GitHub Actions."
}

Set-Location (Split-Path $PSScriptRoot -Parent)

dotnet publish src/AlterEgo.App/AlterEgo.App.csproj `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:PublishTrimmed=false `
    -p:DebugType=embedded `
    -o publish

if ($LASTEXITCODE -ne 0) {
    throw "Publish failed."
}

if (-not (Test-Path "publish/AlterEgo.exe")) {
    throw "EXE not found."
}

Get-Item "publish/AlterEgo.exe"
Get-FileHash "publish/AlterEgo.exe" -Algorithm SHA256