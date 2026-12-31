# Database design and ERD

PostgreSQL is accessed through `AppDbContext`. Entity IDs are GUIDs. Tenant-owned records include `TenantId`. The diagram shows logical relationships based on identifier properties. Review migrations for physical constraints before relying on database-enforced foreign keys.

```mermaid
erDiagram
  TENANT ||--o{ USER : contains
  TENANT ||--o{ EMPLOYEE : contains
  TENANT ||--o{ AUDIT_LOG : records
  USER ||--o{ REFRESH_TOKEN : has
  USER ||--o{ INVITATION_TOKEN : has
  EMPLOYEE o|--o{ USER : linked_to
  EMPLOYEE o|--o{ EMPLOYEE : manages
  LEAVE_TYPE ||--o{ LEAVE_POLICY : versions
  EMPLOYEE ||--o{ LEAVE_REQUEST : submits
  LEAVE_TYPE ||--o{ LEAVE_REQUEST : categorizes
  EMPLOYEE ||--o{ LEAVE_BALANCE : holds
  LEAVE_TYPE ||--o{ LEAVE_BALANCE : categorizes
  EMPLOYEE ||--o{ LEAVE_LEDGER : records
  EMPLOYEE ||--o{ EMPLOYEE_COMPENSATION : receives
  EMPLOYEE ||--o{ EMPLOYEE_COMPONENT : receives
  PAY_COMPONENT ||--o{ EMPLOYEE_COMPONENT : defines
  PAY_RUN ||--o{ PAY_RUN_LINE : contains
  EMPLOYEE ||--o{ PAY_RUN_LINE : appears_in
  PAY_RUN ||--o{ PAY_RUN_ADJUSTMENT : contains
  PAY_RUN ||--o{ PAYSLIP : produces
  EMPLOYEE ||--o{ PAYSLIP : receives
  CLIENT ||--o{ INVOICE : receives
  INVOICE ||--o{ INVOICE_LINE : contains
  INVOICE ||--o{ INVOICE_PAYMENT : receives
  TENANT {
    uuid Id PK
    string Slug
    string Currency
  }
  USER {
    uuid Id PK
    uuid TenantId
    uuid EmployeeId
    string Email
    string Role
    string Status
  }
  EMPLOYEE {
    uuid Id PK
    uuid TenantId
    int Number
    string FullName
    uuid ManagerId
  }
  PAY_RUN {
    uuid Id PK
    uuid TenantId
    date PeriodStart
    date PeriodEnd
    decimal TotalGross
    decimal TotalNet
  }
```

## Entity groups

| Group | Entities and purpose |
| --- | --- |
| Workspace | Tenant, User, RefreshToken, InvitationToken and AuditLog hold company, membership and change records. |
| Employees | Employee holds identity, employment and reporting information. |
| Leave | LeaveType, LeavePolicy, PublicHoliday, LeaveRequest, LeaveBalance and LeaveLedgerEntry describe leave. |
| Compensation | PayComponent, TaxRule, EmployeeCompensation and EmployeeComponent describe pay inputs. |
| Payroll | PayRun, PayRunLine, PayRunAdjustment and Payslip represent processing and outputs. |
| Invoicing | Client, Invoice, InvoiceLine, InvoicePayment and InvoiceSequence represent billing. |

The model uses decimal precision 18,2. Unique indexes cover tenant slugs, user email per tenant, employee number and work email per tenant, leave balance per employee and type, and invoice sequence per tenant and year. Several records carry a version field for concurrency handling.

The existing [Graphviz diagram](er.dot) and [image](sprint1-er.png) show an earlier foundation view. Entity definitions and `AppDbContext` provide the current field and index details.

The checked-in `Init` migration creates only `Tenants`, `Users`, `RefreshTokens` and `AuditLogs`. The other model tables require a subsequent migration before they can be used in PostgreSQL.

## Current app leave ledger

The current app stores each manual credit in `LeaveLedger` with the employee, leave type, positive `Delta`, a unique `credit:` reference, a `Reason` and a timestamp. The balance and ledger entry are saved together. The `LeaveCredits` migration adds the nullable reason column.

## US tax data

UsTaxPolicy stores the tax year, gross-up choice, FUTA credit and additional rules. EmployeeTaxProfile links an employee and year to W-4 settings, jurisdiction and opening wages. PayRun.UsTaxYear identifies US runs. PayLine.TaxDetailJson retains the calculation snapshot. TaxRemittance links a finalised run and tax code to an external payment record. See [tax scope](13-US-Payroll-Taxes.md).

## Country payroll data

CountryPayrollProfile links an employee and year to the reviewed country, currency, Vietnam residency and coverage. VietnamTaxPolicy holds contribution rules. PayRun stores PayrollCountry and Currency. Compensation and PayComponent store explicit currencies for country runs. See [UC17](14-US-Vietnam-Remote-Payroll.md).

## Unpaid leave rate data

Tenant stores the company rate in UnpaidLeaveDayDivisor and UnpaidLeaveIncludesAllowances. An empty divisor means the working days in the pay period. UnpaidLeaveException stores the rate for one department or one payroll country, and the other of the two is left empty. A company can have one rate for each department and each country. Departments are matched by the name on the employee record, ignoring upper and lower case. See [UC19](04-Use-Cases.md#uc19-set-unpaid-leave-rates).
