param([switch]$RegenerateIcons)

$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    if ($RegenerateIcons) {
        dotnet build tools/MakeIcons/MakeIcons.csproj -c Release
        if ($LASTEXITCODE -ne 0) { throw 'Icon generator build failed.' }
        & .\tools\MakeIcons\bin\Release\net48\MakeIcons.exe .\src\MouseXbox\Assets
        if ($LASTEXITCODE -ne 0) { throw 'Icon generation failed.' }
    }

    dotnet build MouseXbox.sln -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Solution build failed.' }
    & .\tests\MouseXbox.Tests\bin\Release\net48\MouseXbox.Tests.exe
    if ($LASTEXITCODE -ne 0) { throw 'Controller tests failed.' }
    New-Item -ItemType Directory -Path build -Force | Out-Null
    Copy-Item -LiteralPath .\src\MouseXbox\bin\Release\net48\MouseXbox.exe -Destination .\build\MouseXbox.exe -Force
    Copy-Item -LiteralPath .\installer\bin\Release\MouseXbox.msi -Destination .\build\MouseXbox.msi -Force
    Get-FileHash -LiteralPath .\build\MouseXbox.msi -Algorithm SHA256
}
finally {
    Pop-Location
}
