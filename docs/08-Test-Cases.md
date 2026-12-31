# Test cases

These are functional acceptance cases. Existing automated tests are in `PayrollApi/tests/Payroll.Tests`. Run them with `./dev.ps1 test` from `PayrollApi`. The proposed cases need implementation and verification.

| ID | Scenario and steps | Expected result | Coverage |
| --- | --- | --- | --- |
| TC-01 | Sign in with an active user and correct company details. | Session returned. | AuthTests |
| TC-02 | Sign in with an incorrect password. | Login rejected. | AuthTests |
| TC-03 | Refresh a valid session, then retry the previous refresh value. | New session returned once; old value rejected. | AuthTests |
| TC-04 | Log out twice using the same session details. | Both logout operations complete; refresh is rejected. | AuthTests |
| TC-05 | Invite a new colleague with an allowed role. | User is invited and a message is passed to the email sender. | UsersTests |
| TC-06 | Invite an existing email. | Conflict returned. | UsersTests |
| TC-07 | Activate an invitation with a valid code and acceptable password, then repeat. | First activation succeeds; second is rejected. | UsersTests |
| TC-08 | Filter users by role and request a page of two items. | Matching users are returned within the page limit. | UsersTests |
| TC-09 | Change an eligible user’s role. | Updated role is returned. | UsersTests |
| TC-10 | Attempt to deactivate the current user or last active administrator. | Conflict returned. | UsersTests |
| TC-11 | Make a tracked change in a test workspace. | An audit record is created. | TenantIsolationTests |
| TC-12 | Submit a leave request spanning a weekend and public holiday. | Only eligible working days count. | Proposed |
| TC-13 | Calculate a pay run with agreed sample inputs. | Employee amounts and run totals reconcile to approved examples. | Proposed |
| TC-14 | Record a partial invoice payment. | Outstanding amount and status reflect payment. | Proposed |
| TC-15 | Add 2 sick leave days with a reason to an employee with no sick balance. | Balance becomes 2 and a credit ledger entry records the reason. | Acceptance case |
| TC-16 | Add zero days or exceed the leave type’s maximum. | Request is rejected with a specific explanation. | Acceptance case |
| TC-17 | Request 3 days with a balance of 4 and 2 pending days. | Response explains that 2 days are available and 1 more is needed. | Acceptance case |
| TC-18 | Add days from the insufficient balance message. | The credit form uses the selected employee and type, then restores the request after saving. | Acceptance case |

Automated tests use an in-memory provider. Add PostgreSQL integration tests when validating migrations and database-specific behavior. No test execution results are asserted in this document.

## UC16 acceptance tests

- Monthly federal withholding for a single employee earning 5,000 USD with a default W-4 is 418.33 USD.
- Social Security stops at its annual wage base, and Additional Medicare starts above the employer threshold.
- Gross-up equals the sum of employee taxes, with the supplement included in taxable wages.
- Configured jurisdiction taxes and overrides appear in the snapshot.
- Missing profiles block calculation. Payments require a finalised run and cannot exceed the outstanding liability.
- Legacy corrections cannot modify US tax runs.

Automated coverage is in tests/Payroll.Tests/UsPayrollTaxTests.cs.

## UC17 acceptance tests

- US and Vietnam runs for the same month contain only their respective employees.
- Unconfirmed or cross-border profiles block the affected country run.
- Vietnam resident PIT uses the 2026 progressive schedule and eligible deductions.
- Vietnam nonresident PIT uses the supported Vietnam-source rate.
- Contributions and employer-paid PIT gross-up are itemised.
- Reports and payslips retain the run currency.

See tests/Payroll.Tests/CountryPayrollTests.cs.

## UC18 country corrections and 2027

- Verify all six 2027 IRS withholding schedules and the Social Security wage cap.
- Check Vietnam progressive boundaries and dependent deductions.
- Recalculate US and Vietnam corrections with saved inputs, including corrected Vietnam insurance salary.
- Reject duplicate corrections and pending runs. See UsPayrollTaxTests.cs and CountryPayrollTests.cs.

## UC19 acceptance tests

- A person whose department and country both have a rate gets the department rate.
- A person with only a country rate gets the country rate. Everyone else gets the company rate.
- Saving a rate for the same department again replaces it. Removing it falls back to the next rate in the order.
- A department nobody belongs to, an unsupported country, both or neither chosen, or a number of days outside 1 to 31 is rejected.
- Employers can read the rates but cannot add, change or remove them.

Automated coverage is in tests/Payroll.Tests/UnpaidLeaveTests.cs, tests/Payroll.Tests/AccessTests.cs and tests/frontend.test.cjs.
