param(
    [string]$OutputPath = "artifacts\sql\db-upgrade.sql",
    [string]$From = "0",
    [string]$To
)

$ErrorActionPreference = "Stop"
$projectRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot "..\.."))
$projectPath = Join-Path $projectRoot "LunaNote.csproj"

$env:DOTNET_CLI_HOME = Join-Path $projectRoot ".dotnet-home"
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = "1"

$resolvedOutput = [System.IO.Path]::GetFullPath((Join-Path $projectRoot $OutputPath))
$outputDir = Split-Path -Parent $resolvedOutput
if (-not (Test-Path $outputDir)) {
    New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
}

Push-Location $projectRoot
try {
    dotnet tool restore

    if ([string]::IsNullOrWhiteSpace($To)) {
        dotnet dotnet-ef migrations script $From --idempotent --project $projectPath --startup-project $projectPath --output $resolvedOutput
    }
    else {
        dotnet dotnet-ef migrations script $From $To --idempotent --project $projectPath --startup-project $projectPath --output $resolvedOutput
    }

    Write-Host "Generated SQL script: $resolvedOutput"
}
finally {
    Pop-Location
}
