# Tax validation and country payroll corrections

## Supported years

Regular monthly US and Vietnam payroll supports 2026 and 2027. Select the policy and employee profiles for the pay date year. The application rejects unsupported years. The demo seed is a fictional scenario with settings for both years.

The US implementation uses IRS Publication 15-T Worksheet 1A, including the standard and Step 2 schedules for single, married jointly and head of household. Social Security uses the annual wage base of $184,500 for 2026 and $192,300 for 2027. Medicare, Additional Medicare and FUTA follow the rates and thresholds described in [US payroll taxes](13-US-Payroll-Taxes.md). State and local rules and the FUTA credit require accountant configuration.

Vietnam uses the five-band resident monthly schedule and personal and dependent deductions described in [US and Vietnam remote payroll](14-US-Vietnam-Remote-Payroll.md). Nonresident Vietnam-source wages use 20%. Contribution rates, caps, eligibility and insurable salary are entered by the accountant for the applicable month. Review 2027 implementing guidance and any changes to statutory caps before processing that year.

## Validation

Automated tests cover 2026 and 2027 US withholding, Social Security caps, Medicare, FUTA, gross-up, Vietnam progressive boundaries, contribution calculations and correction workflows. These are calculation checks for the supported scenarios. Obtain local payroll adviser approval using independent worksheets before live processing. Include actual state rules, wage bases, contribution eligibility, rounding and employer-paid tax treatment in acceptance tests.

## UC18 Correct a finalised country run

1. Select the latest finalised original US or VN run and choose **Correct country run**.
2. Enter the reason, correction pay date and one row per affected employee. Enter signed changes to taxable wages, non-taxable wages and other deductions. For VN, optionally enter the corrected monthly insurance salary. A blank value retains the original salary.
3. The system recalculates taxes and gross-up using the original saved policy, profile and prior US wage balances. The new run contains the difference in each tax and payroll amount. The original remains unchanged.
4. Review the correction, approve and finalise it. Reconcile any additional liabilities or credits with the relevant agency and record applicable external payments.

The correction must be dated after the original pay date in the same year. Only one correction is supported per original run and later country runs must not exist. Finalise or cancel pending corrections before calculating the next run. Runs created before calculation snapshots were introduced require external review. Changes to tax residency, coverage codes, withholding elections, tax policies or prior-year filings require a separately reviewed process. Negative liabilities represent credits for reconciliation and cannot be recorded as positive payments. The application does not submit amended filings or move funds.

## API

POST /api/companies/{tenant}/pay-runs/{id}/country-corrections

~~~json
{
  "reason": "Correct January taxable wages",
  "payDate": "2027-02-01",
  "lines": [
    {
      "employeeId": "00000000-0000-0000-0000-000000000001",
      "taxableWageDelta": 1000,
      "nonTaxableWageDelta": 0,
      "otherDeductionDelta": 0,
      "vietnamInsuranceSalary": null
    }
  ]
}
~~~

## References

- [IRS Publication 15-T](https://www.irs.gov/pub/irs-pdf/p15t.pdf) and [2026 archive](https://www.irs.gov/pub/irs-prior/p15t--2026.pdf)
- [IRS Publication 15](https://www.irs.gov/pub/irs-pdf/p15.pdf) and [2026 archive](https://www.irs.gov/pub/irs-prior/p15--2026.pdf)
- [Social Security Administration 2027 changes](https://www.ssa.gov/cola/factsheets/2027.html)
- [Vietnam personal income tax law](https://en.baochinhphu.vn/viet-nams-law-on-personal-income-tax-111261126151213405.htm)
- [Vietnam insurance and payroll references](14-US-Vietnam-Remote-Payroll.md#sources)

IRS current-year links change when a new edition is published. Check the publication year when comparing tables.
