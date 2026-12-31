# CLAUDE.md

Guidance for Claude Code when working in this repository.

## Project

Payroll Management App: a payroll workspace that serves several companies from one installation. It covers employees, leave, US and Vietnam payroll, payslips, reports and client invoicing, with sign-in and roles.

The app should suit companies of any size, from small businesses to large enterprises. When a pay rule differs between companies, make it a company setting with a sensible default instead of a fixed rule.

**Stack:** .NET 11 minimal API, EF Core with PostgreSQL 16, plain JavaScript frontend (no framework, no build step, no npm packages), xUnit and the Node test runner.

## Commands

Run from this folder. Examples use PowerShell.

```powershell
# Run everything in Docker, then open http://localhost:5154
docker compose up --build -d
docker compose down                # keeps the database volume

# Run without Docker (needs the .NET 11 SDK and PostgreSQL 16)
$env:ConnectionStrings__Payroll = "<PostgreSQL connection string>"
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project src/Payroll.Api

# Tests
dotnet test Payroll.slnx
dotnet test Payroll.slnx --filter "FullyQualifiedName~UnpaidLeaveTests"
node --test tests/frontend.test.cjs

# Add a migration after changing a model (needs the dotnet-ef tool)
dotnet ef migrations add <Name> --project src/Payroll.Api

# Get back in when no administrator can sign in
docker compose exec api dotnet Payroll.Api.dll reset-password you@example.com
```

Compose reads `POSTGRES_PASSWORD` and `PAYROLL_CONNECTION_STRING` from `.env`, which git ignores. Never commit it or print its values.

Migrations run on every startup. In Development, startup also adds the fictional company "Northstar Remote Payroll Demo" once (turn off with `SeedDemoData=false`), and `/swagger` lists the API.

## Where things are

| Path | Contents |
| --- | --- |
| `src/Payroll.Api/Program.cs` | Startup, error handling, and all routes except accounts |
| `src/Payroll.Api/PayrollService*.cs` | Business logic, one partial class split by area: employees and leave (`PayrollService.cs`), `.Pay`, `.Workflows` (approve, cancel, correct), `.Country`, `.CountryCorrections`, `.UsTax`, `.Billing`, `.Reports` |
| `src/Payroll.Api/Rules.cs` | Shared calculations and input checks: `Money`, `WorkingDays`, `UnpaidLeaveDeduction`, `Tax`, `Required` |
| `src/Payroll.Api/UsPayrollTax2026.cs`, `UsWithholdingTables2027.cs`, `VietnamPayrollTax2026.cs` | Tax calculations. Both `2026` classes also handle 2027 |
| `src/Payroll.Api/AccessControl.cs`, `Account*.cs` | Sign-in, sessions, roles and the access check on each request |
| `src/Payroll.Api/Models.cs`, `Accounts.cs`, `Contracts.cs` | Entities, account entities, request bodies |
| `src/Payroll.Api/PayrollDb.cs`, `Migrations/` | EF Core context and migrations |
| `src/Payroll.Api/DocumentExports.cs`, `PayslipDocument.cs` | CSV, Excel and payslip PDF |
| `src/Payroll.Api/wwwroot/` | Frontend: `app.js`, `styles.css`, `theme.js`, `index.html` |
| `tests/` | Backend tests in `Payroll.Tests/`, frontend tests in `frontend.test.cjs` |

## Rules to follow

### Company data and access

- Records that belong to a company inherit `CompanyRecord`. Always read them through `db.ForCompany<T>(tenant)` or `service.Find<T>(tenant, id)`, because there is no automatic company filter.
- Every `/api` route needs an access level. Put company routes in the `self` (Employee), `api` (Employer) or `admin` (Administrator) group in `Program.cs`, or call `.Allow(...)`. A route without one returns 403 and fails `AccessTests`.
- `self` routes must also check ownership with `current.RequireSelfOrEmployer(employeeId)`.
- The frontend lists `employeeActions` and `adminActions` in `app.js` only hide buttons. The server check is the real protection, so keep both in step.

### Backend

- Throw `RuleViolation` for a broken business rule (returned as 400) and `AccessDenied` for access problems. Write messages the person using the app can act on.
- Use `decimal` for money and round with `Rules.Money`. VND amounts are whole numbers.
- Wrap changes that depend on existing records in a serializable transaction, as the existing service methods do.
- A new entity needs a `DbSet`, an entry in the `records` list in `PayrollDb.OnModelCreating`, and a migration. If the frontend loads it, add a `MapList` route and an entry in `collections` in `app.js`.
- Commit a migration's `.Designer.cs` file and the updated model snapshot with it. Do not edit a migration that has already been applied.

### Payroll

- A run goes Review → Approved → Finalised, and can be cancelled before it is finalised. Finalised runs never change. Corrections are separate runs that hold the difference.
- Pay lines store the inputs and tax breakdown used at the time (`TaxInputsJson`, `TaxDetailJson`). Keep older saved data readable when changing these shapes.
- Tax rates and thresholds must come from an official source. Update the matching doc and tests with them.
- Unpaid leave uses the first rate that exists: department, then payroll country, then company.

### Frontend

- Put any value from data through `esc()` before adding it to HTML.
- Use the color variables at the top of `styles.css` so light and dark mode both work. Text on `--accent` uses `--on-accent`.
- Dialogs are defined in `forms`, table columns in `columns`, and pages in `nav` and `sections`.

### Dependencies

- Keep PDFsharp on 6.2.x, which is MIT licensed. Versions from 6.5 use AGPL and need a license key.
- Payslips use the embedded Noto Sans font so Vietnamese names print correctly.
- Keep the Compose project name `banking-app`. Changing it makes Compose start with a new, empty database volume.

## Tests

- Add or update tests with every behavior change. Backend tests use the EF Core in-memory provider, so they do not check migrations, transactions or PostgreSQL behavior.
- `AccessTests` sends real requests through the app. Use it for routes and roles.
- `frontend.test.cjs` runs `app.js` against a small fake page, so new browser features used at load may need a stub there.
- Use fictional names and `example.test` emails in tests and demo data.

## Documentation

The code is the reference for current behavior. The root `README.md` and `docs/11` and `docs/13` to `docs/16` describe this app. `docs/01` to `docs/10` and the documents in `docs/docs-use-cases/` still contain parts of an earlier design (JWT refresh tokens, email invitations, audit log, layered projects, `dev.ps1`) that this code does not have. `docs/12` is a plan only.

When behavior changes, update the matching doc in the same change, including user stories in `docs/03` and use cases in `docs/04`.

## Known limits

- Country payroll covers full calendar months in 2026 and 2027 only, and the pay date must fall in the same year as the period.
- Part-month employment and cross-border employees stop a country run.
- Leave approved after a run is calculated does not change that run.
- Not built: single sign-on, two-step sign-in, sending email, approvals by line managers, audit log, money transfers and tax filing.
