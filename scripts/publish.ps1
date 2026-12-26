param(
    [switch] $CreateInstaller
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$projectFile = Join-Path $projectRoot 'StageSidebar.csproj'
$publishDir = Join-Path $projectRoot 'artifacts\publish'

Push-Location $projectRoot
try {
    dotnet publish $projectFile -c Release -r win-x64 --self-contained true -o $publishDir
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed with exit code $LASTEXITCODE"
    }

    if ($CreateInstaller) {
        $compiler = Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'
        if (-not (Test-Path -LiteralPath $compiler)) {
            throw 'Inno Setup 6 is required. Install it or run without -CreateInstaller.'
        }

        & $compiler (Join-Path $projectRoot 'installer.iss')
        if ($LASTEXITCODE -ne 0) {
            throw "Inno Setup failed with exit code $LASTEXITCODE"
        }
    }
}
finally {
    Pop-Location
}
