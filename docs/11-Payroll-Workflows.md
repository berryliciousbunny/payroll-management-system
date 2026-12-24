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

## Reports and calendar

Reports show finalised payroll by month and department and approved leave by month. Department totals use the employee’s current department. Exports are available as CSV and Excel for employees, payroll lines and invoices. Calendar shows leave dates, holidays and pay dates.

## Notifications and employee portal

Notifications show pending leave and finalised payroll within the workspace. The employee portal displays the selected employee’s requests, balances and payslips and supports submitting leave. Employee selection is available to anyone using this local application. Individual employee sign in and private access are outside the current implementation.

## Calculation limits

The payroll calculation uses monthly base pay at the start of the period without proration. Tax rules are supplied by the operator. Jurisdiction specific rules and approval responsibilities require business review before real payroll use. Older payslips may show aggregate earnings and deductions when component details were not recorded.
