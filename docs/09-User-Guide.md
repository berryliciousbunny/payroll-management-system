# User guide

The current frontend also supports payroll approval, corrections, PDF payslip downloads, reports, exports, notifications, a calendar and an employee view. See [Payroll workflows](11-Payroll-Workflows.md) for the steps and current limits.

## Getting started

Open the frontend at the app’s base address. To add leave days, go to Leave, select Balances, then select Add leave days. Choose an employee and leave type, enter the days and a reason, and save. The Ledger tab shows the credit.

If a request needs more days than are available, the message shows the requested, available and pending days. Select Add leave days in the message to credit the balance and return to the request. The leave type’s maximum balance still applies.

To switch between light and dark mode, select the moon or sun button at the top right. The app follows your device’s setting until you choose, then remembers your choice in that browser. Printed payslips always use dark text on white.

## Manage who can sign in

Administrators open **Sign-in access** to add people, choose roles, reset passwords and remove access. The [roles guide](15-Workspace-Layouts.md#add-a-person) has the steps.

## Set unpaid leave rates

Administrators open **Workspace** and find **Unpaid leave rate**. Select **Change rate** for the whole company, or **Add rate** for one department or country. If a person's department and country both have a rate, the department rate is used. Anyone without either gets the company rate. A change applies to pay runs calculated afterwards. See [Payroll workflows](11-Payroll-Workflows.md#unpaid-leave) for the choices.

## Planned employee tasks

Employee profiles, leave requests, payroll processing, payslip downloads and invoicing are planned. Their detailed workflows are listed in the [use cases](04-Use-Cases.md). These tasks do not yet have API screens in this release.

## Accountant payroll taxes

Open Payroll, then US tax policy and set the verified 2026 settings. Use Tax profiles to enter each employee's W-4, jurisdiction and opening wages. Calculate a full monthly run, review the employee breakdown and finalise after approval. Open a finalised run to view tax liabilities or record an external agency payment. See [US payroll taxes](13-US-Payroll-Taxes.md) for configuration and limitations.

If a review or approved run needs changes, open the run and choose Cancel run with a reason. Update the tax profile or policy and calculate the period again.

## Set up remote payroll

Use Payroll → Country profiles, US tax policy, US tax profiles and Vietnam tax policy. Calculate each country separately. Follow the [step-by-step guide and examples](14-US-Vietnam-Remote-Payroll.md), including the cross-border review limits.

## Quick demo seed

In development, select **Northstar Remote Payroll Demo** from the company selector. It contains three US and three Vietnam employees with fictional 2026 and 2027 tax profiles, currency-matched compensation and allowances, leave balances and a sample invoice.

Open **Payroll → Pay runs → Calculate pay run**. Select US and enter a full 2026 or 2027 calendar month, then repeat for VN. No runs are seeded, so the same month is available immediately. Review the employee breakdown and approve and finalise each run to generate payslips.

Both policies enable employer-paid income tax gross-up. US gross-up covers all employee taxes. Vietnam gross-up covers PIT and leaves employee insurance deducted. The sample US state rule and Vietnam contribution caps are illustrative. Replace all settings with verified rules before real payroll.

The seed creates a separate company once and preserves existing companies and edits. On later startups it only adds 2027 tax settings that are missing, copied from the 2026 ones. It does not reset or overwrite previous demo data. For a different test month after finalisation, process months in chronological order. See [UC17](14-US-Vietnam-Remote-Payroll.md) for country payroll limits.

## Sign-in and roles

Open the app and sign in with your email and password. Your role decides which screens you see. Select your initials at the top right to change your password or sign out. See [sign-in, roles and workspaces](15-Workspace-Layouts.md).

## 2027 and country corrections

Create policies and employee profiles for 2027. To adjust the latest finalised country run, select **Correct country run**, then review and finalise the correction separately. See [correction instructions](16-Tax-Validation-and-Corrections.md).
