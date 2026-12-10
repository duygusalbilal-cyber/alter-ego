$ErrorActionPreference = "Stop"

Set-Location (Split-Path $PSScriptRoot -Parent)

git status --short

if ($LASTEXITCODE -ne 0) {
    throw "Git status failed."
}

git add -- src tests scripts docs .github README.md CHANGELOG.md CONTRIBUTING.md .gitignore

if ($LASTEXITCODE -ne 0) {
    throw "Git add failed."
}

git diff --cached --stat