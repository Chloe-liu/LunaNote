$ErrorActionPreference = "Stop"
$projectRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot "..\.."))
$projectPath = Join-Path $projectRoot "LunaNote.csproj"

$env:DOTNET_CLI_HOME = Join-Path $projectRoot ".dotnet-home"
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = "1"

$connectionString = if ([string]::IsNullOrWhiteSpace($env:LUNANOTE_SQLSERVER_CONNECTION)) {
    "Server=(localdb)\MSSQLLocalDB;Database=LunaNoteDb;Trusted_Connection=True;MultipleActiveResultSets=True;TrustServerCertificate=True"
}
else {
    $env:LUNANOTE_SQLSERVER_CONNECTION
}

$initialMigration = Get-ChildItem (Join-Path $projectRoot "Database\Migrations") -File |
    Where-Object { $_.Name -match '^\d+_.+\.cs$' -and $_.Name -notlike '*.Designer.cs' } |
    Sort-Object Name |
    Select-Object -First 1

if ($null -ne $initialMigration) {
    $migrationId = [System.IO.Path]::GetFileNameWithoutExtension($initialMigration.Name)

    $bootstrapSql = @"
IF OBJECT_ID(N'[__EFMigrationsHistory]', N'U') IS NULL
   AND OBJECT_ID(N'[Tasks]', N'U') IS NOT NULL
   AND OBJECT_ID(N'[AppSettings]', N'U') IS NOT NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory](
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;

IF OBJECT_ID(N'[__EFMigrationsHistory]', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = @MigrationId)
   AND OBJECT_ID(N'[Tasks]', N'U') IS NOT NULL
   AND OBJECT_ID(N'[AppSettings]', N'U') IS NOT NULL
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion]) VALUES (@MigrationId, @ProductVersion);
END;
"@

    try {
        $connection = New-Object System.Data.SqlClient.SqlConnection($connectionString)
        $connection.Open()
        $command = $connection.CreateCommand()
        $command.CommandText = $bootstrapSql
        [void]$command.Parameters.Add("@MigrationId", [System.Data.SqlDbType]::NVarChar, 150)
        [void]$command.Parameters.Add("@ProductVersion", [System.Data.SqlDbType]::NVarChar, 32)
        $command.Parameters["@MigrationId"].Value = $migrationId
        $command.Parameters["@ProductVersion"].Value = "8.0.12"
        [void]$command.ExecuteNonQuery()
        $connection.Close()
    }
    catch {
        Write-Host "Legacy baseline pre-check skipped: $($_.Exception.Message)"
    }
}

Push-Location $projectRoot
try {
    dotnet tool restore
    dotnet dotnet-ef database update --project $projectPath --startup-project $projectPath
}
finally {
    Pop-Location
}
