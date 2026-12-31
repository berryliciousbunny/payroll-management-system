# Project updates

A catch-up for the Payroll Management App. This summarizes work completed so far and the proposed next phase.

## 1. Project foundation

The project began as a payroll application under the banking-app name. It was renamed to payroll-management-app to reflect its current purpose. The application uses .NET, PostgreSQL and a browser workspace. Docker Compose supports local startup.

The documentation covers business requirements, software requirements, user stories, use cases, architecture, database design, API routes, test cases, user guidance and deployment. The project README is the starting point.

## 2. Employee and leave management

- Employee records include reporting lines and employment history.
- Compensation and pay components can be maintained over time.
- Leave types, requests, decisions and balances are supported.
- Leave balances support adjustments, accruals and year-end carryover.
- Approved unpaid leave reduces pay at a rate each company sets. Departments and countries can have their own rate, and the department rate is used first.
- The leave workflow gives more specific balance errors and provides a way to add days when appropriate.

## 3. Payroll and workspace

- Monthly payroll runs can be calculated, reviewed, approved, finalised or cancelled before finalisation.
- Finalisation creates payslips that can be downloaded as PDFs.
- Reports, CSV and Excel exports, a calendar and workspace notifications are available.
- Client invoices and payment records are supported.
- Employee, employer and administration workspace layouts are previews. Individual login and logout and account-specific access remain unimplemented.
- Development seed data provides fictional employees and company settings for local testing.

## 4. US and Vietnam payroll

- Separate US and Vietnam runs use USD and VND respectively.
- US calculations cover federal withholding, Social Security, Medicare, Additional Medicare and FUTA. Accountants can configure additional jurisdiction rules.
- Vietnam calculations cover supported resident and nonresident income tax and configurable insurance contributions.
- Employer-paid tax options calculate gross-ups. Payroll shows itemised liabilities and records payments made externally.
- Country profiles require a reviewed single-country decision. Cross-border cases need specialist handling.
- The application supports regular monthly calculations for 2026 and 2027. The US tables and wage base are year-specific. Vietnam contribution rates, caps and eligibility require local confirmation.
- Country corrections recalculate supported wage and deduction changes from saved inputs. Vietnam corrections can also adjust the insurance salary. Corrections follow review and finalisation and retain the original run.

See [US payroll taxes](13-US-Payroll-Taxes.md), [US and Vietnam remote payroll](14-US-Vietnam-Remote-Payroll.md) and [tax validation and corrections](16-Tax-Validation-and-Corrections.md).

## 5. Current limits and checks

- Corrections are limited to the latest original country run in the same tax year. Older runs without calculation snapshots and amended filings need external review.
- The application records external agency payments. It does not transfer funds or file tax returns.
- Partial months, complex tax situations and cross-border payroll need separate review.
- The latest recorded verification passed 38 backend tests and 6 frontend tests. PostgreSQL migration execution and end-to-end database behavior still need verification.
- Payroll advisers should validate representative cases and local rules before production use.

## 6. Proposed next phase

The suggested direction is Enterprise Payroll Management. These items are planned and have not been implemented as a group-management feature.

| Priority | Proposed work | Purpose |
| --- | --- | --- |
| 1 | Company groups and legal entities | Organize parent companies and subsidiaries while retaining the single-company experience. |
| 2 | Departments and cost centers | Attribute staffing and payroll costs to the appropriate unit. |
| 3 | Employment assignments | Track legal employer, department, transfers and effective dates. |
| 4 | Payroll groups and calendars | Support different pay schedules and entity-specific payroll rules. |
| 5 | Multi-stage approvals | Let subsidiaries configure review and approval stages. |
| 6 | Consolidated reporting | Compare subsidiaries and retain original currencies with documented conversion rates for group totals. |
| 7 | Accounting and intercompany allocation | Prepare cost-center exports and track shared costs. |

Start with the group and legal-entity data model, then plan migration of existing companies. Keep payroll calculations tied to the correct legal employer and jurisdiction. Confirm statutory reporting arrangements with payroll advisers before grouping entities for filings.

## 7. Where to go next

1. Read the [README](../README.md) for startup and testing.
2. Use the [user guide](09-User-Guide.md) and [payroll workflows](11-Payroll-Workflows.md) for day-to-day steps.
3. Review [API documentation](07-API-Documentation.md) and [database design](06-Database-Design.md) when planning enterprise changes.
4. Complete payroll acceptance and database integration testing before extending the organization model.
