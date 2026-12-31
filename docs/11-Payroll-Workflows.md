# Payroll workflows

## Employee records

Create or edit an employee under Employees. Open a record to see recorded changes. Compensation is maintained under Payroll, Compensation. Each new effective date closes the preceding compensation period.

## Payroll review and corrections

1. Calculate a pay run after setting compensation and tax rules.
2. Open the run and review employee lines.
3. Approve the run, then finalise it. Finalisation creates payslip records.
4. Open a payslip and download its PDF. New runs retain component amounts for the PDF.

For a finalised original run, select Create correction. Enter the reason and the signed changes to gross, tax, insurance and other deductions for each affected employee. The correction goes through review and approval. The original run remains unchanged. This implementation permits one correction per original run.

## Leave

Use Leave, Balances to add days, adjust days in either direction, record monthly accrual or apply a year end carryover cap. Each adjustment records its reason in the ledger. Carryover retains the smaller of the balance and the entered cap, once per employee, type and year. Pending requests must remain covered.

## Unpaid leave

Approved leave of a type that is not marked as paid reduces base pay when a run is calculated. Each company sets its own daily rate under Workspace, Unpaid leave rate. Half days count as half. Leave spanning two periods is split between them. The reduction lowers taxable wages and appears as a line on the payslip.

| Setting | Choices |
| --- | --- |
| Divide monthly pay by | Working days in the pay period (default, excluding weekends and company holidays), 26, 22, or another number from 1 to 31 with up to two decimals |
| Pay to use | Base pay only (default), or base pay plus allowances |

A department or payroll country can have its own rate, which replaces the company rate. When a run is calculated, each person gets the first rate that exists in this order:

1. Their department's rate, using the department on their employee record at that moment
2. The rate for the run's payroll country
3. The company rate

Department names match whatever their upper or lower case. If a department is renamed on employee records, add a rate for the new name and remove the old one.

When allowances are included, only the taxable share of the deduction lowers taxable wages. An employee on unpaid leave for every working day in the period loses the full amount, whichever number of days is set. A fixed number smaller than the month's working days can reduce pay to zero before that. A changed setting applies to runs calculated afterwards. Existing runs keep their amounts.

Decide pending unpaid leave before calculating the period. Leave approved after a run is calculated does not change that run. Cancel and recalculate an unfinalised run, or correct a finalised one. Vietnam insurance salary and coverage codes are not changed by leave, so review them when an employee takes 14 or more unpaid working days in a month.

## Reports and calendar

Reports show finalised payroll by month and department and approved leave by month. Department totals use the employee’s current department. Exports are available as CSV and Excel for employees, payroll lines and invoices. Calendar shows leave dates, holidays and pay dates.

## Notifications and employee portal

Notifications show pending leave and finalised payroll within the workspace. The employee portal displays the selected employee’s requests, balances and payslips and supports submitting leave. Employee selection is available to anyone using this local application. Individual employee sign in and private access are outside the current implementation.

## Calculation limits

The payroll calculation uses monthly base pay at the start of the period without proration for partial employment. Tax rules are supplied by the operator. Jurisdiction specific rules and approval responsibilities require business review before real payroll use. Older payslips may show aggregate earnings and deductions when component details were not recorded.
