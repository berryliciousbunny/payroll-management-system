# Deployment guide

## Local development

The Compose setup requires Docker with Compose support. The development image uses .NET SDK 11.0 and PostgreSQL 16. The project targets `net11.0`. Run the following commands from `payroll-skeleton/PayrollApi` in PowerShell.

```powershell
docker compose build
./dev.ps1 migrate
./dev.ps1 up
```

The existing migration is in `src/Payroll.Infrastructure/Migrations`. It creates the initial tenant, user, refresh token and audit tables. The current model also includes invitation and other tables that are absent from this migration. Before using those features, create and review a migration for the current model in the development environment, then apply it. First startup may take time while images and packages are downloaded.

```powershell
./dev.ps1 migrate-add CurrentModel
./dev.ps1 migrate
```

Generate the migration only once and review it before committing or applying it to a shared database. If the project already has a current migration in your checkout, apply that migration instead.

Open `http://localhost:5154/health` for the health response and `http://localhost:5154/swagger` for the development API interface.

## Common operations

| Command | Purpose |
| --- | --- |
| `./dev.ps1 logs` | Follow API container logs. |
| `./dev.ps1 test` | Run the automated tests in the tools container. |
| `./dev.ps1 tables` | List development database tables. |
| `./dev.ps1 migrate-add <Name>` | Create a migration after a model change. |
| `./dev.ps1 down` | Stop the Compose services. |

The database uses a named volume. Stopping services with the helper leaves that volume in place. The Compose file defines development connection settings and mounts the source for automatic restarts. The API listens on container port 8080 and is exposed on local port 5154.

## Initial workspace

Tenant registration is described in UC01 but has no controller in the current source. A valid tenant and initial administrator must be provisioned through an approved development data process before login can be used. No provisioning command is supplied here.

## Production readiness

This guide covers the provided development environment. A production deployment plan, hosting environment, operational ownership, backup and recovery process, and payroll acceptance criteria have not been supplied. Confirm these with the project owner before deployment.

## Development demo seed

When development seeding is enabled, startup creates the fictional Northstar Remote Payroll Demo company once. On later startups it only adds 2027 tax settings that are missing, copied from the 2026 ones. Existing data remains unchanged. Select the company and calculate a full 2026 or 2027 month for each country. The seed does not create pay runs or send payments. See [the quick demo guide](09-User-Guide.md#quick-demo-seed).
