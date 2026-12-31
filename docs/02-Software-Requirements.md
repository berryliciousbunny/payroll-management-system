# Software requirements specification

## Scope and status

The ASP.NET API provides account and user operations. The data model also contains employee, leave, pay-run and invoice concepts. The requirements below distinguish current API behavior from proposed workflows.

| ID | Requirement | Status |
| --- | --- | --- |
| SR-01 | Return a health response at `GET /health`. | Implemented |
| SR-02 | Accept company slug, email and password for login. | Implemented |
| SR-03 | Support session refresh and logout. | Implemented |
| SR-04 | Allow tenant administrators to list users with search, role, status and pagination. | Implemented |
| SR-05 | Allow tenant administrators to invite users and accept invitations through the activation operation. | Implemented, email delivery uses a logging sender |
| SR-06 | Allow tenant administrators to change roles and deactivate users while retaining at least one active tenant administrator. | Implemented |
| SR-07 | Maintain employee profiles and effective compensation records. | Domain model only |
| SR-08 | Track leave types, requests, decisions, balances and ledger entries. Allow adding days with a reason. Show requested, available and pending days when a balance is insufficient. | Implemented in the current app |
| SR-09 | Calculate and review pay runs and generate payslips. | Domain model only |
| SR-10 | Record clients, invoices and payments. | Domain model only |
| SR-11 | Record changes to tracked entities with timestamps. | Infrastructure implemented |
| SR-12 | Associate tenant-owned records with their company. | Infrastructure implemented |
| SR-13 | Let administrators set an unpaid leave rate for the company, a department or a payroll country. Use the department rate first, then the country rate, then the company rate. | Implemented in the current app |

## Data rules

User email addresses are unique per tenant. Employee numbers and work emails are unique per tenant. User lists default to page 1 with 20 items and cap page size at 100. Invitation codes expire after 72 hours. A user cannot deactivate their own account. The application rejects changes that would leave a company without an active tenant administrator.

## Interfaces and quality

The API uses JSON over HTTP. PostgreSQL stores application records through Entity Framework Core. Development Swagger UI is available at `/swagger`. Changes should include automated tests for normal and error outcomes. Performance, availability, retention and jurisdiction-specific payroll acceptance targets remain to be agreed.

## US payroll tax requirements

For configured 2026 US companies, calculate monthly federal withholding, Social Security, Medicare, Additional Medicare and FUTA. Support accountant-defined additional taxes, optional employer-paid employee tax gross-up, year-to-date wage caps, itemised snapshots and external payment records. Reject missing profiles and unsupported tax years. See [tax scope](13-US-Payroll-Taxes.md) for exclusions.

## Country payroll requirements

For 2026, support separate US and Vietnam monthly payroll runs, explicit country and currency profiles, Vietnam PIT and configurable contributions, employer-paid PIT gross-up, and country-specific liability records. Stop unconfirmed and cross-border cases for external review. See [UC17](14-US-Vietnam-Remote-Payroll.md).
