# Use cases

The [detailed use-case documents](docs-use-cases/) describe the intended scope. The following index records implementation status against the current controllers.

| ID | Use case | Status |
| --- | --- | --- |
| UC01 | Register tenant | Planned |
| UC02 | Authenticate and refresh session | API available |
| UC03 | Manage users and roles | API available |
| UC04 | Manage employees | Planned |
| UC05 | Configure pay components | Planned |
| UC06 | Manage leave policies | Planned |
| UC07 | Submit leave request | Available in the current app |
| UC08 | Approve or reject leave request | Available in the current app |
| UC09 | Run payroll cycle | Planned |
| UC10 | Generate payslips | Planned |
| UC11 | View and download payslip | Planned |
| UC12 | Manage invoices | Planned |
| UC13 | View audit log | Planned, recording infrastructure exists |
| UC14 | Accrue leave balances | Available in the current app |
| UC15 | Add leave days manually | Available in the current app |
| UC19 | Set unpaid leave rates | Available in the current app |

## UC15 add leave days

1. Open Leave, then Balances, and select Add leave days.
2. Select the employee and leave type, enter the number of days and a reason.
3. Save. The balance increases and a credit appears in the leave ledger.

The amount must be positive and the resulting balance must fit within the leave type’s maximum. If a leave request exceeds the available balance, the request form can open the credit form with the employee and leave type already selected. Saving the credit returns to the request.

## UC02 session access

Actor is a workspace member. The company and user account must exist.

1. The member supplies the company slug, email and password.
2. The application returns session details when the credentials are accepted.
3. The client can request a refreshed session when needed.
4. The member can log out using the current session.

Invalid credentials are rejected. A suspended company or locked account can prevent login.

## UC03 invite a user

Actor is a tenant administrator. The administrator has access to user management.

1. Enter the colleague’s email and choose a role.
2. Submit the invitation. The system creates an invited user and sends an activation code through the configured email sender.
3. The colleague submits the code and chooses a password.
4. The account becomes active and the colleague can sign in.

An existing email or invalid role prevents invitation. An expired or previously used code cannot activate an account. The development sender writes messages to logs.

## UC09 payroll cycle

Proposed workflow for a payroll operator. The pay period, employee compensation and applicable rules must be defined.

1. Select the period and pay date.
2. Calculate employee lines and review gross, deductions and net.
3. Resolve discrepancies and approve the run.
4. Finalise the run and request payslip generation.

The calculation rules and approval responsibilities require business sign-off before implementation.

## UC16 apply and pay payroll taxes

The accountant configures the US policy and employee profiles, calculates payroll, reviews liabilities and records external agency payments after finalisation. Full steps, exceptions and limits are in [US payroll taxes](13-US-Payroll-Taxes.md).

## UC17 apply country payroll rules

The accountant reviews country coverage, configures local tax policies, calculates separate US and Vietnam runs, and records external tax payments. Cross-border cases require specialist review. See the [complete use case and setup guide](14-US-Vietnam-Remote-Payroll.md).

## UC19 set unpaid leave rates

Actor is a company administrator. A department must have at least one employee before it can have a rate.

1. Open Workspace and find Unpaid leave rate. The company rate is shown first.
2. Select Add rate and choose a department or a country.
3. Choose the number of days to divide monthly pay by, and whether to use base pay only or base pay plus allowances.
4. Save. The rate appears in the list, where it can be edited or removed.

When a pay run is calculated, each person on unpaid leave gets the first rate that exists in this order:

1. Their department's rate
2. The rate for the run's payroll country
3. The company rate

For example, if Design and Vietnam both have a rate, a designer paid in Vietnam gets the Design rate. Existing pay runs keep their amounts. Employers can see the rates but not change them. The setting choices and limits are in [Payroll workflows](11-Payroll-Workflows.md#unpaid-leave).
