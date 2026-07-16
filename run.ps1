$ErrorActionPreference = "Stop"

$projectDir = if ($PSScriptRoot) { $PSScriptRoot } else { (Get-Location).Path }

wsl.exe --cd "$projectDir" bash ./run.sh
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}
