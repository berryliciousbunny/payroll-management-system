# User guide

The current frontend also supports payroll approval, corrections, PDF payslip downloads, reports, exports, notifications, a calendar and an employee view. See [Payroll workflows](11-Payroll-Workflows.md) for the steps and current limits.

## Getting started

Open the frontend at the app’s base address. To add leave days, go to Leave, select Balances, then select Add leave days. Choose an employee and leave type, enter the days and a reason, and save. The Ledger tab shows the credit.

If a request needs more days than are available, the message shows the requested, available and pending days. Select Add leave days in the message to credit the balance and return to the request. The leave type’s maximum balance still applies.

This release exposes an API and development Swagger interface. A separate employee web interface is not included in the source. Ask your workspace administrator for your company slug and account invitation.

## Activate an account

1. Obtain the activation code from the invitation message. In the development setup, the email sender writes messages to application logs.
2. Open `/swagger` on the development API and find `POST /api/users/activate`.
3. Enter the code and your chosen password, then submit. The password must have at least 12 characters with uppercase and lowercase letters, a digit and a symbol.
4. After a successful response, sign in with your company slug, email and password using `POST /api/auth/login`.

## Manage users as a tenant administrator

1. Sign in to the company workspace through the API.
2. Use `GET /api/users` to find members. You can filter by email, role or status.
3. Use `POST /api/users/invitations` to invite a colleague with an appropriate role.
4. Use `PUT /api/users/{id}/role` to change a role or `POST /api/users/{id}/deactivate` to deactivate a member.
5. Keep at least one active tenant administrator. You cannot deactivate your own account.

Use the logout operation when finished. If an invitation expires after 72 hours, contact your administrator for assistance. A resend operation is not currently exposed.

## Planned employee tasks

Employee profiles, leave requests, payroll processing, payslip downloads and invoicing are planned. Their detailed workflows are listed in the [use cases](04-Use-Cases.md). These tasks do not yet have API screens in this release.

## Accountant payroll taxes

Open Payroll, then US tax policy and set the verified 2026 settings. Use Tax profiles to enter each employee's W-4, jurisdiction and opening wages. Calculate a full monthly run, review the employee breakdown and finalise after approval. Open a finalised run to view tax liabilities or record an external agency payment. See [US payroll taxes](13-US-Payroll-Taxes.md) for configuration and limitations.

If a review or approved run needs changes, open the run and choose Cancel run with a reason. Update the tax profile or policy and calculate the period again.

## Set up remote payroll

Use Payroll → Country profiles, US tax policy, US tax profiles and Vietnam tax policy. Calculate each country separately. Follow the [step-by-step guide and examples](14-US-Vietnam-Remote-Payroll.md), including the cross-border review limits.

## Quick demo seed

In development, select **Northstar Remote Payroll Demo** from the company selector. It contains three US and three Vietnam employees with fictional 2026 tax profiles, currency-matched compensation and allowances, leave balances and a sample invoice.

Open **Payroll → Pay runs → Calculate pay run**. Select US and enter a full 2026 calendar month, then repeat for VN. No runs are seeded, so the same month is available immediately. Review the employee breakdown and approve and finalise each run to generate payslips.

Both policies enable employer-paid income tax gross-up. US gross-up covers all employee taxes. Vietnam gross-up covers PIT and leaves employee insurance deducted. The sample US state rule and Vietnam contribution caps are illustrative. Replace all settings with verified rules before real payroll.

The seed creates a separate company once and preserves existing companies and edits. It does not reset or overwrite previous demo data. For a different test month after finalisation, process months in chronological order. See [UC17](14-US-Vietnam-Remote-Payroll.md) for country payroll limits.

## Workspace layout previews

Open Employee workspace, Employer dashboard or Administration in the sidebar. These views use the current workspace data. Login, logout and account-specific access are not implemented. See [workspace layouts](15-Workspace-Layouts.md).

## 2027 and country corrections

Create policies and employee profiles for 2027. To adjust the latest finalised country run, select **Correct country run**, then review and finalise the correction separately. See [correction instructions](16-Tax-Validation-and-Corrections.md).
