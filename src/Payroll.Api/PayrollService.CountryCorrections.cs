using System.Data;
using Microsoft.EntityFrameworkCore;
using static Payroll.Api.Rules;
using static Payroll.Api.UsPayrollTax2026;

namespace Payroll.Api;

public sealed record CountryTaxBasis(decimal BaseGross, decimal Taxable, decimal OtherDeductions,
    CountryPayrollProfile CountryProfile, EmployeeTaxProfile? UsProfile, UsTaxPolicy? UsPolicy,
    VietnamTaxPolicy? VietnamPolicy, TaxYtd Prior);

public sealed partial class PayrollService
{
    public async Task<PayRun> CorrectCountryRun(Guid tenant, Guid id, CountryCorrectionInput input)
    {
        string reason = Required(input.Reason, "Correction reason");
        if (input.Lines is null || input.Lines.Count == 0 ||
            input.Lines.Select(x => x.EmployeeId).Distinct().Count() != input.Lines.Count)
            throw new RuleViolation("Provide one correction per affected employee.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var original = await Find<PayRun>(tenant, id);
        if (original.Status != RunStatus.Finalised || original.CorrectionOfId != null || original.PayrollCountry is null)
            throw new RuleViolation("Select an original finalised country payroll run.");
        if (input.PayDate <= original.PayDate || input.PayDate.Year != original.PayDate.Year)
            throw new RuleViolation("Correction pay date must follow the original pay date in the same tax year.");
        if (await db.ForCompany<PayRun>(tenant).AnyAsync(x => x.CorrectionOfId == id && x.Status != RunStatus.Cancelled))
            throw new RuleViolation("This run already has a correction.");
        if (await db.ForCompany<PayRun>(tenant).AnyAsync(x => x.PayrollCountry == original.PayrollCountry &&
            x.Status != RunStatus.Cancelled && x.Id != id && x.PeriodStart >= original.PeriodStart))
            throw new RuleViolation("Resolve later country runs before correcting this payroll.");
        var lines = await db.ForCompany<PayLine>(tenant).Where(x => x.PayRunId == id).ToDictionaryAsync(x => x.EmployeeId);
        var run = new PayRun { TenantId = tenant, CorrectionOfId = id, CorrectionReason = reason,
            PayrollCountry = original.PayrollCountry, Currency = original.Currency, UsTaxYear = original.UsTaxYear,
            PeriodStart = original.PeriodStart, PeriodEnd = original.PeriodEnd, PayDate = input.PayDate, Status = RunStatus.Review };
        foreach (var change in input.Lines)
        {
            if (!lines.TryGetValue(change.EmployeeId, out var old) || old.TaxInputsJson is null || old.TaxDetailJson is null)
                throw new RuleViolation("The employee needs an original calculation snapshot. Older runs require external review.");
            var basis = Deserialize<CountryTaxBasis>(old.TaxInputsJson);
            var before = Deserialize<TaxSnapshot>(old.TaxDetailJson);
            decimal taxableDelta = Money(change.TaxableWageDelta);
            decimal nonTaxableDelta = Money(change.NonTaxableWageDelta);
            decimal deductionDelta = Money(change.OtherDeductionDelta);
            decimal taxable = basis.Taxable + taxableDelta;
            decimal baseGross = basis.BaseGross + taxableDelta + nonTaxableDelta;
            decimal other = basis.OtherDeductions + deductionDelta;
            if (taxable < 0 || baseGross < taxable || other < 0)
                throw new RuleViolation("Corrected wages and deductions must remain valid and nonnegative.");
            if (original.PayrollCountry == "VN" && new[] { taxableDelta, nonTaxableDelta, deductionDelta }.Any(x => x != decimal.Truncate(x)))
                throw new RuleViolation("Vietnam corrections must use whole VND amounts.");
            if (change.VietnamInsuranceSalary is decimal insuranceSalary)
            {
                if (original.PayrollCountry != "VN" || insuranceSalary < 0 || insuranceSalary != decimal.Truncate(insuranceSalary))
                    throw new RuleViolation("A corrected Vietnam insurance salary must be a nonnegative whole VND amount on a Vietnam run.");
                basis.CountryProfile.VietnamInsuranceSalary = insuranceSalary;
            }
            TaxSnapshot after = original.PayrollCountry == "US"
                ? CalculateUs(taxable, basis)
                : VietnamPayrollTax2026.Calculate(taxable, basis.CountryProfile,
                    basis.VietnamPolicy ?? throw new RuleViolation("Vietnam policy snapshot is missing."));
            var previous = before.Items.ToDictionary(x => x.Code);
            if (after.Items.Any(x => !previous.ContainsKey(x.Code)) || after.Items.Count != previous.Count)
                throw new RuleViolation("Tax codes differ from the original calculation.");
            var items = after.Items.Select(x => new TaxItem(x.Code, x.Name,
                x.Employee - previous[x.Code].Employee, x.Employer - previous[x.Code].Employer)).ToList();
            var delta = new TaxSnapshot(after.GrossUp - before.GrossUp,
                after.SocialSecurityWages - before.SocialSecurityWages, after.MedicareWages - before.MedicareWages,
                after.FutaWages - before.FutaWages, after.OtherWages - before.OtherWages, items);
            decimal gross = Money(taxableDelta + nonTaxableDelta + delta.GrossUp);
            decimal tax = original.PayrollCountry == "US" ? items.Sum(x => x.Employee) :
                items.Where(x => x.Code == "VN_PIT").Sum(x => x.Employee);
            decimal insurance = original.PayrollCountry == "VN" ? items.Where(x => x.Code != "VN_PIT").Sum(x => x.Employee) : 0;
            decimal deductions = Money(tax + insurance + deductionDelta);
            decimal net = Money(gross - deductions);
            if (old.Gross + gross < 0 || old.Tax + tax < 0 || old.Insurance + insurance < 0 ||
                old.Deductions + deductions < 0 || old.Net + net < 0)
                throw new RuleViolation("Correction would make a resulting payroll amount negative.");
            db.PayLines.Add(new PayLine { TenantId = tenant, PayRunId = run.Id, EmployeeId = change.EmployeeId,
                Earnings = gross, Gross = gross, Tax = tax, Insurance = insurance, Deductions = deductions, Net = net,
                TaxDetailJson = Serialize(delta), CountryReviewJson = old.CountryReviewJson });
            run.TotalGross += gross; run.TotalNet += net;
        }
        db.PayRuns.Add(run);
        await db.SaveChangesAsync(); await tx.CommitAsync(); return run;
    }

    private static TaxSnapshot CalculateUs(decimal taxable, CountryTaxBasis basis) =>
        UsPayrollTax2026.Calculate(taxable, basis.UsProfile ?? throw new RuleViolation("US profile snapshot is missing."),
            basis.UsPolicy ?? throw new RuleViolation("US policy snapshot is missing."), basis.Prior);
}
