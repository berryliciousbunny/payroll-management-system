# User stories

## Current functionality

| ID | Story | Acceptance criteria |
| --- | --- | --- |
| US-01 | As a person with a payroll account, I want to sign in with my email and password so I can open the companies I have access to. | The correct email and password open the app, with the screens my role allows. Wrong details are rejected without saying which part was wrong. Five wrong passwords lock the account for 15 minutes. A session ends after two hours without use, after 12 hours in total, or when I sign out. |
| US-02 | As a company administrator, I want to add a person and choose their role so they can use the workspace. | I enter their name and email and choose Employee, Employer or Administrator. The Employee role needs a linked employee record. A new account gets a temporary password, shown to me once, which I pass on privately. Adding someone who already has access is rejected. |
| US-03 | As a newly added person, I want to replace my temporary password so only I know it. | After signing in with the temporary password, I must choose a new one before I can see any company data. The new password needs at least 12 characters and must differ from the temporary one. |
| US-04 | As a company administrator, I want to see who can sign in to my company so I can manage their access. | Sign-in access lists each person's name, email, role, linked employee record, last sign-in and status. I can search the list. Employees and Employers cannot open it. |
| US-05 | As a company administrator, I want to change a person's role, reset their password or remove their access when things change. | Role changes and removal apply to my company only. I cannot change my own role or remove my own access. A password reset signs the person out everywhere and gives them a new temporary password. If they also have access to a company I do not administer, only a system administrator can reset it. Removing access keeps their employee and payroll records. |

Roles and sign-in rules are explained in [Sign-in, roles and workspaces](15-Workspace-Layouts.md).

## Planned workflows

| ID | Story | Proposed acceptance criteria |
| --- | --- | --- |
| US-06 | As an HR manager, I want to maintain employee profiles so records stay current. | Required fields are validated and employee numbers remain unique within the company. |
| US-07 | As an employee, I want to request leave so my manager can review it. | A valid request records dates and calculated working days. |
| US-08 | As a manager, I want to decide a leave request so the employee receives a clear outcome. | A decision records its outcome, reviewer and time. |
| US-09 | As a payroll operator, I want to review a pay run so I can reconcile amounts before finalisation. | Each line shows gross, deductions and net, with totals matching the lines. |
| US-10 | As an employee, I want to download a payslip so I can retain a copy. | A generated payslip is available to its intended employee. |
| US-11 | As a finance operator, I want to record invoice payments so outstanding balances are visible. | Recorded payments update the amount paid and invoice status. |

Planned acceptance criteria are proposals for stakeholder review.

## Leave balance adjustments

| ID | Story | Acceptance criteria |
| --- | --- | --- |
| US-12 | As a payroll operator, I want to add leave days to an employee’s balance so they can request leave. | Select an employee and leave type, enter positive days and a reason, and see the credit in the ledger. Credits cannot exceed the configured maximum balance. |
| US-13 | As a person requesting leave, I want to see why my request was declined by the balance check. | The message names the employee and leave type and shows requested, available and pending days. The form offers a way to add days and resume the request. |

## Unpaid leave rates

| ID | Story | Acceptance criteria |
| --- | --- | --- |
| US-14 | As a company administrator, I want to set a different unpaid leave rate for a department or country so each group's pay follows its own rule. | I can add, edit and remove a rate for one department or one payroll country (US or Vietnam). Payroll uses the department's rate first, then the country's, then the company's. A change applies only to pay runs calculated afterwards. Employers can see the rates but not change them. |

The steps are in [UC19](04-Use-Cases.md#uc19-set-unpaid-leave-rates).

## Accountant tax story

As an accountant, I want to calculate and review payroll taxes and company-paid gross-ups so that I can reconcile employee pay and tax liabilities. Acceptance requires itemised amounts, year-to-date thresholds, and payment references. See [UC16](13-US-Payroll-Taxes.md).

## Remote payroll story

As an accountant, I want to review each employee's country coverage and calculate separate local payrolls so that tax liabilities and currencies remain distinct. Acceptance requires explicit confirmation, separate USD and VND runs, and blocked cross-border cases. See [UC17](14-US-Vietnam-Remote-Payroll.md).
