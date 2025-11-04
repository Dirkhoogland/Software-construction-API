# Mobypark API v2 – Database and Migrations

This project uses Entity Framework Core with SQLite. Databases must be created and updated via EF Core migrations only.

No code should call `Database.EnsureCreated()` or `Database.EnsureDeleted()`.

## Prerequisites

- .NET SDK 8.0+
- EF Core CLI as a local tool (already configured in this repo)

## Connection string

Configured in `appsettings.json` and `appsettings.Development.json`:

```
"ConnectionStrings": {
  "DefaultConnection": "Data Source=MobyparkDatabase.db"
}
```

`Program.cs` registers the DbContext using that connection string and applies migrations at startup:

- Single `AddDbContext<AppDbContext>(...)`
- `db.Database.Migrate()` at startup (no EnsureCreated)

## One-time setup

```powershell
# from the project folder: Mobypark api v2
dotnet tool restore
```

## Clean rebuild of database

```powershell
# Drop local DB if it exists
 dotnet ef database drop --force

# Apply migrations to create schema
 dotnet ef database update

# Run the API
 dotnet run
```

## Regenerating migrations (only if necessary)

If model changes require new schema, add a migration and update the DB:

```powershell
 dotnet ef migrations add AddSomething
 dotnet ef database update
```

If you hit errors about duplicate tables or mismatched history, reset local state:

```powershell
 dotnet ef database drop --force
 # Optionally remove the last migration if it was created locally and pushed by mistake
 dotnet ef migrations remove --force
 dotnet ef database update
```

## Troubleshooting

- Pending model changes: create a new migration (see above).
- Duplicate table or wrong SQL types: ensure you’re on SQLite and pull the latest migrations; don’t use EnsureCreated.
- If migrations still fail locally, run the script in `scripts/dev-reset.ps1`.

## Scripts

A PowerShell helper is available at `scripts/dev-reset.ps1` to reset and run the API.
