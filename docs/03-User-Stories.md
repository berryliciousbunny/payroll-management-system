# User stories

## Current functionality

| ID | Story | Acceptance criteria |
| --- | --- | --- |
| US-01 | As a workspace member, I want to sign in to my company so I can access my account. | Valid details return a session. Invalid details are rejected. |
| US-02 | As a tenant administrator, I want to invite a colleague so they can join the workspace. | A valid new email and role create an invited user. A duplicate email is rejected. |
| US-03 | As an invited colleague, I want to activate my account so I can sign in. | A valid unexpired invitation and acceptable password activate the account. |
| US-04 | As a tenant administrator, I want to find users so I can manage membership. | Search, role and status filters work with pagination. |
| US-05 | As a tenant administrator, I want to change a role or deactivate an account when responsibilities change. | Changes succeed for eligible users. The last active administrator cannot be removed. |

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

## Accountant tax story

As an accountant, I want to calculate and review payroll taxes and company-paid gross-ups so that I can reconcile employee pay and tax liabilities. Acceptance requires itemised amounts, year-to-date thresholds, and payment references. See [UC16](13-US-Payroll-Taxes.md).

## Remote payroll story

As an accountant, I want to review each employee's country coverage and calculate separate local payrolls so that tax liabilities and currencies remain distinct. Acceptance requires explicit confirmation, separate USD and VND runs, and blocked cross-border cases. See [UC17](14-US-Vietnam-Remote-Payroll.md).
