# US and Vietnam remote payroll

## UC17 — Apply country payroll rules

**Actor** Accountant. **Goal** Prepare separate monthly payrolls for employees whose obligations have been reviewed as belonging to one country. **Trigger** The accountant prepares a pay period.

**Preconditions**

- Every eligible employee has a country payroll profile for the tax year.
- The accountant has reviewed work location, tax residence, citizenship or immigration status, employment arrangement, and possible obligations in both countries.
- Country policies, salary currencies, US W-4 profiles and Vietnam contribution coverage have been checked.

**Main flow**

1. The accountant sets the employee's payroll country, work country, tax country and currency. They record a review reference and confirm single-country coverage only after review.
2. The accountant enters US withholding settings or Vietnam residency, eligible dependents, progressive withholding eligibility and insurable salary and coverage.
3. The accountant configures the US or Vietnam tax policy, including whether the employer bears employee income taxes.
4. The accountant calculates a full calendar month for US or VN. Each run includes only that country's employees and uses USD or VND respectively.
5. The accountant reviews gross pay, gross-up, employee deductions, employer contributions and tax liabilities.
6. After approval and finalisation, the accountant pays agencies through the appropriate external channels and records payment references against liabilities.

**Exceptions**

- Missing profiles, mismatched currencies, unconfirmed coverage or cross-border flags stop the affected country's run.
- A worker moving countries, working in both countries, or potentially subject to both systems requires specialist review and a separate payroll process. This application does not calculate shadow payroll, foreign tax credits, treaty relief or split-year allocations.
- Cancel an unfinalised run before changing its profile. Country and currency changes after a finalised country run require a separate reviewed process. Update Vietnam coverage and dependent settings for future runs after cancelling pending runs. See [country corrections](16-Tax-Validation-and-Corrections.md) for supported adjustments.

## Set up the application

1. Open **Payroll → Country profiles**. Create a 2026 profile for every eligible employee. Set country, work country, tax country and currency. Record the accountant's review reference. Mark cross-border cases for review.
2. Under **Compensation**, set monthly base and currency. Use USD for US and VND for Vietnam. Any assigned pay components must also have the same explicit currency. For an existing latest compensation record without currency, submit the same effective date and amount with its currency.
3. For US employees, open **US tax policy** and **US tax profiles**. Enter the W-4 settings, verified FUTA credit, opening year-to-date wages and applicable state or local rules. See [US payroll taxes](13-US-Payroll-Taxes.md).
4. For Vietnam employees, open **Vietnam tax policy**. Enter accountant-verified contribution rates and monthly caps. In the country profile, enter residency, eligible dependents, insurance salary and the applicable contribution codes. Confirm progressive eligibility for a resident only when the withholding method applies.
5. Choose **Pay runs → Calculate pay run**. Select US or VN and enter a full calendar month and pay date in the same year. Repeat for the other country.
6. Open each run, review the employee breakdown, approve and finalise. View tax liabilities and record external agency payments. Payslip PDFs use the run currency.

## Vietnam calculation scope

The 2026 resident progressive monthly calculation subtracts mandatory employee insurance contributions, the VND 15,500,000 personal deduction and VND 6,200,000 per eligible dependent. Monthly brackets are 5%, 10%, 20%, 30% and 35% with taxable-income thresholds of VND 10m, 30m, 60m and 100m. Nonresident Vietnam-source wages use 20% without personal deductions.

Configured contributions support social insurance, health insurance, unemployment insurance and employer-only levies. Each rule has employee and employer rates and an optional monthly salary cap. Coverage is selected per employee. Rates, caps, salary bases, nationality and contract eligibility must be verified for the relevant month. Caps can change within a year. Create a new Vietnam policy with an effective date on the first day of the relevant month. Existing runs retain their snapshots. Changes affecting an already processed period require separate review.

When company-paid PIT is enabled, the application grosses up taxable pay until the additional pay covers PIT. Employee insurance remains deducted from pay. Insurance bases are entered separately and remain fixed during gross-up. The US policy can instead gross up all calculated employee taxes.

## Example for testing

The following Vietnam contribution configuration is illustrative. The caps are example values and require replacement with verified applicable caps. Rates and eligibility must also be checked.

    [
      {"code":"VN_SI","name":"Social insurance","employeeRate":0.08,"employerRate":0.175,"monthlyWageCap":50000000},
      {"code":"VN_HI","name":"Health insurance","employeeRate":0.015,"employerRate":0.03,"monthlyWageCap":50000000},
      {"code":"VN_UI","name":"Unemployment insurance","employeeRate":0.01,"employerRate":0.01,"monthlyWageCap":100000000}
    ]

For a reviewed resident with VND 40m taxable salary, VND 40m insurable salary, no dependents and all three example codes, employee contributions total VND 4.2m. With employer-paid PIT disabled, monthly PIT is VND 1.53m and net pay is VND 34.27m before other deductions. Employer contributions total VND 8.6m. Enable employer-paid PIT to see the gross-up and revised PIT.

For a US worker with USD 5,000 monthly taxable wages, a default single W-4 and no prior wages, federal withholding is USD 418.33, employee Social Security USD 310 and Medicare USD 72.50. State and local taxes depend on configuration. Employer taxes are shown separately.

## API

All paths are relative to /api/companies/{tenant}.

| Method | Path | Purpose |
| --- | --- | --- |
| POST / GET | /country-payroll-profiles | Set or list employee country decisions |
| POST / GET | /vietnam-tax-policies | Set or list Vietnam contribution policies |
| POST | /pay-runs | Calculate with payrollCountry set to US or VN |
| GET | /pay-runs/{id}/tax-liabilities | Review employee and employer liabilities |
| POST | /pay-runs/{id}/tax-remittances | Record an external payment |

Example country profile request for a reviewed Vietnam resident

    {
      "employeeId":"00000000-0000-0000-0000-000000000001",
      "year":2026,"country":"VN","workCountry":"VN","taxCountry":"VN","currency":"VND",
      "singleJurisdictionConfirmed":true,"crossBorder":false,"reviewReference":"review-example",
      "vietnamResident":true,"vietnamProgressiveEligible":true,"vietnamDependents":0,
      "vietnamInsuranceSalary":40000000,"vietnamCoveredCodes":["VN_SI","VN_HI","VN_UI"]
    }

Example run request

    {"periodStart":"2026-01-01","periodEnd":"2026-01-31","payDate":"2026-01-31","payrollCountry":"VN"}

## Limits and review

The application supports regular monthly wages for 2026 and 2027. It does not determine legal tax residence or eligibility, handle partial months, split payroll, international assignments, US nonresident W-4 adjustments, Vietnam short-contract withholding, annual reconciliation, tax returns or currency conversion. Taxable earnings use one common tax base. Vietnam contributions use one entered insurable salary with a separate cap per rule. Different statutory bases, changing caps, benefits, special exemptions and other tax treatments need professional review.

US citizens and resident aliens abroad can have US tax obligations. Foreign tax withholding and social insurance coverage require separate assessment. Confirm current treaty and social security agreement status with advisers. Review employer registration, local employment or employer-of-record arrangements and filing obligations in each country. The application records agency payments made elsewhere and does not send funds.

Vietnam payroll periods must be processed in chronological order. Each country pay line retains the reviewed country profile and policy identifier. Reports group amounts by currency. Do not add USD and VND totals without a separately documented exchange-rate conversion.

## Sources

- [IRS Publication 15 for 2026](https://www.irs.gov/pub/irs-prior/p15--2026.pdf) and [Publication 15-T for 2026](https://www.irs.gov/pub/irs-prior/p15t--2026.pdf)
- [IRS guidance on US citizens and resident aliens abroad](https://www.irs.gov/individuals/international-taxpayers/us-citizens-and-resident-aliens-abroad)
- [IRS Publication 54](https://www.irs.gov/publications/p54) and [Publication 515](https://www.irs.gov/publications/p515)
- [SSA status of totalization agreements](https://www.ssa.gov/international/status.html)
- [Vietnam Law on Personal Income Tax 109/2025/QH15](https://en.baochinhphu.vn/viet-nams-law-on-personal-income-tax-111261126151213405.htm), especially Articles 8–10, 21 and 29
- [Vietnam Social Insurance Law 41/2024/QH15](https://xaydungchinhsach.chinhphu.vn/toan-van-luat-so-41-2024-qh15-bao-hiem-xa-hoi-119240723163650489.htm)
- [Vietnam Health Insurance Law amendment 51/2024/QH15](https://congbao.chinhphu.vn/van-ban/luat-so-51-2024-qh15-43559.htm)
- [Vietnam unemployment insurance Decree 374/2025/ND-CP](https://congbao.chinhphu.vn/van-ban/nghi-dinh-so-374-2025-nd-cp-468724.htm)

Sources for the 2027 demo contributions

- [Reference level under Decree 161/2026/ND-CP](https://xaydungchinhsach.chinhphu.vn/tu-1-7-nhieu-khoan-tro-cap-bhxh-thay-doi-the-nao-khi-luong-co-so-tang-119260523163024829.htm)
- [Minimum wages under Decree 399/2026/ND-CP](https://xaydungchinhsach.chinhphu.vn/nghi-dinh-so-399-2026-nd-cp-quy-dinh-muc-luong-toi-thieu-tu-01-01-2027-11926110315241276.htm) and [the resulting insurance caps](https://xaydungchinhsach.chinhphu.vn/tu-01-01-2027-luong-toi-thieu-vung-tang-muc-dong-bhxh-bhyt-bhtn-thay-doi-the-nao-11926122517354808.htm)
- [Accident insurance rate under Decree 424/2026/ND-CP](https://media.chinhphu.vn/video/muc-dong-bao-hiem-xa-hoi-bat-buoc-vao-quy-bao-hiem-tai-nan-lao-dong-benh-nghe-nghiep-27640.htm)

Verify current implementing rules and rates with local payroll advisers before production use.


## Demo data

For a quick test, select Northstar Remote Payroll Demo in development and calculate separate US and VN runs for a full 2026 or 2027 month. The seed uses fictional tax settings and leaves the month available for calculation.

The 2027 demo contributions use a VND 50,600,000 cap for social and health insurance, which is 20 times the VND 2,530,000 reference level, and a VND 114,000,000 cap for unemployment insurance, which is 20 times the Region I minimum wage. The employer social insurance rate is 17.5% in January and 17.3% from February 2027, when the accident insurance share falls from 0.5% to 0.3%. Other regions have a lower unemployment insurance cap. The 2026 demo caps remain illustrative.

 See [the user guide](09-User-Guide.md#quick-demo-seed).
