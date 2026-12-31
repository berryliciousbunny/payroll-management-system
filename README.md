# Payroll Management App

A .NET 11 and PostgreSQL payroll workspace for managing employees, leave, payroll and invoicing. It includes a responsive browser interface and separate 2026 and 2027 US and Vietnam monthly payroll calculations.

## What works

- Employee records, reporting lines, employment history and end dates
- Leave types, balances, accruals, requests, decisions and a leave ledger
- Compensation, pay components, payroll review, approval, cancellation and finalisation
- US federal withholding, Social Security, Medicare, FUTA and configurable state or local taxes
- Vietnam personal income tax and configurable social, health and unemployment contributions
- Employer-paid tax gross-up, itemised tax liabilities and records of external agency payments
- Country payroll corrections using saved calculation inputs
- Payslip PDFs, CSV and Excel exports, payroll reports and a calendar
- Clients, invoices and payment records
- Sign-in with Employee, Employer and Administrator roles for each company

## Quick start with Docker Compose

1. Install Docker with Compose.
2. Provide POSTGRES_PASSWORD and PAYROLL_CONNECTION_STRING in your Compose environment. The connection string must point to the db service, database payroll and user payroll.
3. From this folder, run

~~~powershell
docker compose up --build -d
~~~

4. Open [Payroll Workspace](http://localhost:5154).
5. Create the first administrator when asked. This account manages every company.
6. Select **Northstar Remote Payroll Demo** in the company selector.
7. Open **Payroll → Pay runs → Calculate pay run**. Choose US or VN and enter a full calendar month in 2026. Repeat for the other country.
8. Review the run, approve it and finalise it to generate payslips.

Development startup applies database migrations and creates the fictional demo company once. The seed leaves payroll periods available for testing. Later startups add any 2027 tax settings the demo company is missing. Existing companies and edits are preserved.

Stop the services with

~~~powershell
docker compose down
~~~

The named database volume remains in place.

## Run with .NET

Install the .NET 11 SDK and PostgreSQL 16. Create a PostgreSQL database and provide its connection string through the ConnectionStrings__Payroll environment variable.

~~~powershell
$env:ConnectionStrings__Payroll = "<PostgreSQL connection string>"
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project src/Payroll.Api
~~~

Open the address printed by the application. In Development, the /swagger route shows the API documentation. The /health route returns the application health response.

## Using the workspace

| Screen | Purpose |
| --- | --- |
| Employees | Maintain employee and employment records |
| Leave | Request, review and adjust leave |
| Payroll | Configure compensation and tax policies, calculate runs and review payslips |
| Reports | Review payroll by month and department, and export records |
| Calendar | View leave, holidays and payroll dates |
| Invoicing | Maintain clients and record invoice payments |
| Employee workspace | View personal leave and payslips, and request leave |
| Employer dashboard | Review payroll and leave decisions |
| Administration | Open company and payroll configuration |
| Sign-in access | Choose who can sign in and what they can do |

For country payroll, set a reviewed country profile for every eligible employee. Use USD compensation and components for US runs and VND for Vietnam runs. Configure the relevant tax policy and US employee tax profiles before calculating.

## Current limits

- Country calculations support regular monthly wages for 2026 and 2027. The demo tax settings are illustrative and need professional validation.
- Cross-border workers, partial months, special withholding cases and country changes after finalisation require a separate reviewed process.
- The application records agency payments made externally. It does not transfer funds or file tax returns.
- Country corrections support the latest finalised run within the same tax year. Older runs without snapshots and amended filings require external review.
- Accounts use an email and password. Single sign-on, two-step sign-in and email delivery are not implemented, so administrators pass on temporary passwords themselves.
- Use fictional data for local evaluation.

## Tests

~~~powershell
dotnet test Payroll.slnx
node --test tests/frontend.test.cjs
~~~

Backend tests use the EF Core in-memory provider. PostgreSQL integration tests are still needed to verify database behavior.

## What to do next

1. **Complete payroll acceptance.** Have US and Vietnam payroll advisers compare representative calculations against approved payroll worksheets. Include wage caps, dependents, gross-up and contribution eligibility.
2. **Configure 2027.** Create 2027 policies and employee profiles, and verify Vietnam contribution caps and local rules before processing.
3. **Reconcile corrections.** Review agency credits and filing requirements for each correction with the payroll adviser.
4. **Plan cross-border payroll.** Document residency decisions, workday allocation and the external review process for employees with obligations in both countries.
5. **Add PostgreSQL integration tests.** Exercise migrations, month-by-month calculations, finalisation and payment reconciliation against a disposable database.
6. **Design agency reporting.** Agree on filing and deposit requirements with payroll advisers and define reconciliation outputs.
7. **Decide the product scope.** Finish payroll acceptance before starting the proposed banking module.

## Project files

~~~text
src/Payroll.Api/          API, payroll services, models and migrations
src/Payroll.Api/wwwroot/  Browser interface
tests/Payroll.Tests/     Backend tests
tests/frontend.test.cjs Frontend tests
docs/                    Requirements, guides and use cases
~~~

## Documentation

- [Documentation index](docs/README.md)
- [Payroll workflows](docs/11-Payroll-Workflows.md)
- [US payroll taxes](docs/13-US-Payroll-Taxes.md)
- [US and Vietnam remote payroll](docs/14-US-Vietnam-Remote-Payroll.md)
- [Sign-in, roles and workspaces](docs/15-Workspace-Layouts.md)
- [Tax validation and country corrections](docs/16-Tax-Validation-and-Corrections.md)
- [Deployment guide](docs/10-Deployment-Guide.md)
- [Banking module plan](docs/12-Banking-Module-Plan.md)
