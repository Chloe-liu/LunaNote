# EF Core Migrations and Database Upgrade Workflow

This project now uses EF Core migrations with SQL Server.

## One-time setup

1. Restore local tools:
   - `dotnet tool restore`
2. Verify migration tooling:
   - `dotnet dotnet-ef --version`

## Daily development flow

1. Change entity model or `OnModelCreating`.
2. Create a migration:
   - `powershell -File ./Database/Scripts/db-add-migration.ps1 -Name AddXxx`
3. Apply migration to local database:
   - `powershell -File ./Database/Scripts/db-update.ps1`
4. Run the app. Startup calls `Database.Migrate()` and applies pending migrations.

## Deployment / upgrade flow

1. Generate idempotent SQL script:
   - `powershell -File ./Database/Scripts/db-script.ps1`
2. Review SQL in `artifacts/sql/db-upgrade.sql`.
3. Apply SQL to test/prod SQL Server.
4. Deploy app binaries.

## Useful direct commands

- Add migration:
  - `dotnet dotnet-ef migrations add <MigrationName> --project LunaNote.csproj --startup-project LunaNote.csproj --output-dir Database/Migrations`
- Update database:
  - `dotnet dotnet-ef database update --project LunaNote.csproj --startup-project LunaNote.csproj`
- Generate idempotent SQL:
  - `dotnet dotnet-ef migrations script 0 --idempotent --project LunaNote.csproj --startup-project LunaNote.csproj --output artifacts/sql/db-upgrade.sql`

## Notes

- Connection string comes from `LUNANOTE_SQLSERVER_CONNECTION` env var, fallback is LocalDB.
- `Database/Scripts/db-update.ps1` and app startup both contain a legacy baseline step: if tables exist but `__EFMigrationsHistory` does not, they register the first migration and then continue with normal upgrades.
