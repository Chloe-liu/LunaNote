# Database Module Layout

This project's database-related files are grouped under `Database/`:

- `Database/Core/`
: EF Core context, factory, connection options, migration bootstrapper.
- `Database/Migrations/`
: EF Core migration files and snapshot.
- `Database/Scripts/`
: PowerShell helper scripts for add/update/script migration workflow.
- `Database/Docs/`
: Migration and upgrade documentation.

## Common Commands

- Add migration:
`powershell -File ./Database/Scripts/db-add-migration.ps1 -Name AddXxx`
- Update local DB:
`powershell -File ./Database/Scripts/db-update.ps1`
- Generate idempotent SQL:
`powershell -File ./Database/Scripts/db-script.ps1`
