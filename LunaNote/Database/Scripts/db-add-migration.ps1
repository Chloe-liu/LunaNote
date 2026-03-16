param(
    [Parameter(Mandatory = $true)]
    [string]$Name
)

$ErrorActionPreference = "Stop"
$projectRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot "..\.."))
$projectPath = Join-Path $projectRoot "LunaNote.csproj"

$env:DOTNET_CLI_HOME = Join-Path $projectRoot ".dotnet-home"
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = "1"

Push-Location $projectRoot
try {
    dotnet tool restore
    dotnet dotnet-ef migrations add $Name --project $projectPath --startup-project $projectPath --output-dir Database\Migrations
}
finally {
    Pop-Location
}
