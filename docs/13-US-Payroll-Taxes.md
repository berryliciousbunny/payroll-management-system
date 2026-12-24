# US payroll taxes and employer-paid withholding

## Scope

The 2026 and 2027 US modes support regular monthly W-2 payroll in USD. They calculate federal income withholding using the 2020-or-later W-4 percentage method, employee and employer Social Security and Medicare, employee Additional Medicare, and employer FUTA. Accountants can configure additional jurisdiction-specific employee and employer taxes. The company can gross up all employee taxes so that the employee receives the original gross less other deductions.

The application calculates liabilities and records payments made externally. It does not transfer money, file returns, calculate an employee's final personal income tax, or guarantee compliance in every state. Have a payroll professional validate the configuration and results before live use.

## UC16 Apply and pay payroll taxes

**Actor** Accountant. **Trigger** Prepare a monthly payroll run. **Preconditions** Compensation, the applicable US policy, each employee's W-4 profile, applicable jurisdiction rules and opening year-to-date wages are verified.

1. In Payroll, set the US tax policy. Select company-paid employee taxes if the company will bear those costs. Enter the verified FUTA credit and jurisdiction rules.
2. Set each employee's tax profile using their current W-4 and applicable exemptions. Enter opening wages from payroll processed before adopting this feature.
3. Calculate a full calendar month. The system calculates withholding and employer liabilities, including tax on the gross-up when enabled.
4. Review the employee breakdown and tax liabilities, then approve and finalise the run.
5. Pay the relevant agencies through the appropriate external payment channels on their required schedules. Record each payment from the finalised run using its tax code, amount, paid date and receipt reference.
6. Reconcile outstanding amounts and prepare required filings with the payroll professional.

**Alternatives** Missing profiles or unsupported years stop calculation. Payments exceeding the outstanding amount are rejected. Partial payments can be recorded. A payment record does not initiate a transfer. US corrections require a separately reviewed tax adjustment and are not implemented in the legacy correction workflow.

**Postcondition** The finalised run retains its itemised tax snapshot and recorded payments can be reconciled against each liability.

## Federal calculations

| Tax | Treatment |
| --- | --- |
| Federal income withholding | Publication 15-T worksheet 1A, monthly, using W-4 filing status, Step 2, credits, other income, deductions and extra withholding |
| Social Security | 6.2% employee and 6.2% employer on covered wages up to $184,500 in 2026 or $192,300 in 2027 |
| Medicare | 1.45% employee and 1.45% employer on covered wages, no cap |
| Additional Medicare | 0.9% employee on covered wages above $200,000 paid by this employer during the year |
| FUTA | 6% employer on the first $7,000, reduced by the verified credit entered by the accountant, up to 5.4% |

The FUTA credit depends on eligibility, state unemployment payments and credit reductions. The default is zero credit. No employer match applies to Additional Medicare. Employer-paid employee taxes are included in taxable wages through an iterative gross-up for the ordinary employees supported here.

## State and local configuration

Each additional rule has a unique code beginning with ADD_, a name, an exact jurisdiction code, employee and employer rates expressed as decimals, and an optional annual wage cap. Example configuration for a fictional jurisdiction

    [{"code":"ADD_EX_UI","name":"Example unemployment","jurisdiction":"EX","employeeRate":0,"employerRate":0.02,"annualWageCap":10000}]

Enter EX on the employee profile to apply that rule. A profile can include additionalOverrides keyed by tax code with employeeAmount and employerAmount fields. A null amount uses the calculated value. Overrides are fixed amounts per pay and must be reviewed when wages change, including the gross-up. Use them only when the accountant has independently calculated the correct amount.

Flat rates and common taxable wages cannot represent every state or local system. Progressive taxes, different wage definitions, multiple work or residence jurisdictions, reciprocal agreements, exemptions, disability and paid leave contributions may require external calculations. Use overrides where appropriate and reconcile independently. OpeningOtherWages is shared across additional rules, so rules requiring different historical bases need external handling. No automatic jurisdiction lookup or state tax tables are included.

## Operating limits

Only regular monthly wages are supported. The existing taxable earning flag is treated as common federal, FICA, FUTA and additional-tax wages. Other deductions are post-tax. Bonuses requiring supplemental withholding, pre-tax benefits, nonresident aliens, tips, household or agricultural employment, special exemptions, multiple states, amended returns and statutory adjustments require separate handling. Do not use this calculation for those cases without professional review.

Year-to-date values combine opening wages and previously finalised US runs, including signed country corrections. Enter uncapped historical covered wages for the relevant categories, excluding wages already in US runs. Process pay dates in order. The policy locks after the first finalised US run, and opening wages and jurisdiction lock after an employee's first finalised US run. See [country corrections](16-Tax-Validation-and-Corrections.md) for supported adjustments.

## Sources

- [IRS Publication 15-T, current edition](https://www.irs.gov/pub/irs-pdf/p15t.pdf)
- [SSA 2027 wage base](https://www.ssa.gov/cola/factsheets/2027.html)

- [IRS Publication 15, 2026](https://www.irs.gov/pub/irs-prior/p15--2026.pdf), sections 5, 9, 11 and 14
- [IRS Publication 15-T, 2026](https://www.irs.gov/pub/irs-prior/p15t--2026.pdf), worksheet 1A and annual percentage schedules
- [IRS employment tax deposits and reporting](https://www.irs.gov/businesses/small-businesses-self-employed/depositing-and-reporting-employment-taxes)

Deposit schedules and filing obligations depend on the employer. Recording a payment here does not satisfy those obligations.

## Example API requests

Paths are relative to /api/companies/{tenant}. These examples use fictional jurisdiction EX and must be replaced with verified settings.

POST /us-tax-policies

    {
      "year": 2026,
      "employerPaysEmployeeTaxes": true,
      "futaCreditRate": 0.054,
      "additionalRules": [
        {"code":"ADD_EX_UI","name":"Example unemployment","jurisdiction":"EX",
         "employeeRate":0,"employerRate":0.02,"annualWageCap":10000}
      ]
    }

POST /employee-tax-profiles

    {
      "employeeId": "00000000-0000-0000-0000-000000000001",
      "year": 2026,
      "filingStatus": "Single",
      "multipleJobs": false,
      "federalExempt": false,
      "socialSecurityExempt": false,
      "medicareExempt": false,
      "futaExempt": false,
      "annualOtherIncome": 0,
      "annualDeductions": 0,
      "annualCredits": 0,
      "extraWithholding": 0,
      "jurisdiction": "EX",
      "openingSocialSecurityWages": 0,
      "openingMedicareWages": 0,
      "openingFutaWages": 0,
      "openingOtherWages": 0,
      "additionalOverrides": {}
    }

POST /pay-runs/{id}/cancel with a reason to cancel a review or approved run before recalculating. The cancelled record remains in the history and does not count toward year-to-date wages.

POST /pay-runs/{id}/tax-remittances after an external payment

    {"taxCode":"US_SS","amount":100,"paidDate":"2026-02-05","reference":"agency-receipt-example"}

Tax codes are US_FIT, US_SS, US_MED, US_ADD_MED, US_FUTA and the configured ADD_ codes. Social Security and Medicare payment records combine the employee and employer portions for that code. Reconcile agency deposits spanning multiple runs against each run's outstanding amount.
