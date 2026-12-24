using System.Data;
using Microsoft.EntityFrameworkCore;
using static Payroll.Api.Rules;
using static Payroll.Api.UsPayrollTax2026;

namespace Payroll.Api;

public sealed partial class PayrollService
{
    public async Task<UsTaxPolicy> SetUsTaxPolicy(Guid tenant, UsTaxPolicyInput input)
    {
        await Company(tenant);
        if (input.Year is not (2026 or 2027) || input.FutaCreditRate is < 0 or > .054m)
            throw new RuleViolation("Use tax year 2026 or 2027 and a verified FUTA credit rate from 0 to 0.054.");
        if (input.AdditionalRules is null) throw new RuleViolation("Provide an additional rules list, even if empty.");
        ValidateRules(input.AdditionalRules);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await db.ForCompany<PayRun>(tenant).AnyAsync(x => x.Status == RunStatus.Review || x.Status == RunStatus.Approved))
            throw new RuleViolation("Resolve pending payroll runs before changing the US tax policy.");
        if (await db.ForCompany<PayRun>(tenant).AnyAsync(x => x.UsTaxYear == input.Year && x.Status == RunStatus.Finalised))
            throw new RuleViolation("The US tax policy is locked after the first finalised run for this year.");
        if (await db.ForCompany<PayRun>(tenant).AnyAsync(x => x.UsTaxYear == input.Year && x.Status == RunStatus.Review))
            throw new RuleViolation("Resolve pending US payroll runs before changing the tax policy.");
        if (await db.ForCompany<PayRun>(tenant).AnyAsync(x => x.UsTaxYear == input.Year && x.Status == RunStatus.Approved))
            throw new RuleViolation("Resolve approved US payroll runs before changing the tax policy.");
        var policy = await db.ForCompany<UsTaxPolicy>(tenant).SingleOrDefaultAsync(x => x.Year == input.Year);
        if (policy is null) { policy = new UsTaxPolicy { TenantId = tenant, Year = input.Year }; db.UsTaxPolicies.Add(policy); }
        policy.EmployerPaysEmployeeTaxes = input.EmployerPaysEmployeeTaxes;
        policy.FutaCreditRate = input.FutaCreditRate;
        policy.AdditionalRulesJson = Serialize(input.AdditionalRules);
        await db.SaveChangesAsync(); await tx.CommitAsync(); return policy;
    }

    public async Task<EmployeeTaxProfile> SetEmployeeTaxProfile(Guid tenant, EmployeeTaxProfileInput input)
    {
        await Find<Employee>(tenant, input.EmployeeId);
        if (input.Year is not (2026 or 2027) || !Enum.IsDefined(input.FilingStatus))
            throw new RuleViolation("Use a supported filing status and tax year 2026 or 2027.");
        if (new[] { input.AnnualOtherIncome, input.AnnualDeductions, input.AnnualCredits, input.ExtraWithholding,
            input.OpeningSocialSecurityWages, input.OpeningMedicareWages, input.OpeningFutaWages, input.OpeningOtherWages }.Any(x => x < 0))
            throw new RuleViolation("Tax profile amounts cannot be negative.");
        var overrides = input.AdditionalOverrides ?? new();
        if (overrides.Values.Any(x => x.EmployeeAmount is < 0 || x.EmployerAmount is < 0))
            throw new RuleViolation("Tax overrides cannot be negative.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await (from line in db.ForCompany<PayLine>(tenant)
                   join run in db.ForCompany<PayRun>(tenant) on line.PayRunId equals run.Id
                   where line.EmployeeId == input.EmployeeId && run.UsTaxYear == input.Year &&
                       (run.Status == RunStatus.Review || run.Status == RunStatus.Approved) select line.Id).AnyAsync())
            throw new RuleViolation("Resolve pending payroll for this employee before changing the tax profile.");
        var p = await db.ForCompany<EmployeeTaxProfile>(tenant)
            .SingleOrDefaultAsync(x => x.EmployeeId == input.EmployeeId && x.Year == input.Year);
        if (p is null) { p = new EmployeeTaxProfile { TenantId = tenant, EmployeeId = input.EmployeeId, Year = input.Year }; db.EmployeeTaxProfiles.Add(p); }
        else if (p.OpeningSocialSecurityWages != Money(input.OpeningSocialSecurityWages) ||
            p.OpeningMedicareWages != Money(input.OpeningMedicareWages) || p.OpeningFutaWages != Money(input.OpeningFutaWages) ||
            p.OpeningOtherWages != Money(input.OpeningOtherWages) || p.Jurisdiction != (input.Jurisdiction ?? "").Trim())
        {
            if (await (from line in db.ForCompany<PayLine>(tenant)
                       join run in db.ForCompany<PayRun>(tenant) on line.PayRunId equals run.Id
                       where line.EmployeeId == input.EmployeeId && run.UsTaxYear == input.Year &&
                           run.Status == RunStatus.Finalised select line.Id).AnyAsync())
                throw new RuleViolation("Opening wages and jurisdiction cannot change after finalisation in this implementation.");
        }
        p.FilingStatus = input.FilingStatus; p.MultipleJobs = input.MultipleJobs; p.FederalExempt = input.FederalExempt;
        p.SocialSecurityExempt = input.SocialSecurityExempt; p.MedicareExempt = input.MedicareExempt; p.FutaExempt = input.FutaExempt;
        p.AnnualOtherIncome = Money(input.AnnualOtherIncome); p.AnnualDeductions = Money(input.AnnualDeductions);
        p.AnnualCredits = Money(input.AnnualCredits); p.ExtraWithholding = Money(input.ExtraWithholding);
        p.Jurisdiction = (input.Jurisdiction ?? "").Trim();
        p.OpeningSocialSecurityWages = Money(input.OpeningSocialSecurityWages);
        p.OpeningMedicareWages = Money(input.OpeningMedicareWages); p.OpeningFutaWages = Money(input.OpeningFutaWages);
        p.OpeningOtherWages = Money(input.OpeningOtherWages); p.AdditionalOverridesJson = Serialize(overrides);
        await db.SaveChangesAsync(); await tx.CommitAsync(); return p;
    }

    private async Task<Dictionary<Guid, TaxYtd>> UsYearToDate(Guid tenant, DateOnly payDate)
    {
        var runs = await db.ForCompany<PayRun>(tenant).Where(x => x.UsTaxYear == payDate.Year && x.Status != RunStatus.Cancelled).ToListAsync();
        if (runs.Any(x => x.Status != RunStatus.Finalised || x.PayDate >= payDate))
            throw new RuleViolation("Finalise earlier US runs first. US pay dates must be processed in order.");
        var ids = runs.Select(x => x.Id).ToList();
        var lines = await db.ForCompany<PayLine>(tenant).Where(x => ids.Contains(x.PayRunId)).ToListAsync();
        var result = new Dictionary<Guid, TaxYtd>();
        foreach (var line in lines)
        {
            var s = Deserialize<TaxSnapshot>(line.TaxDetailJson ?? throw new RuleViolation("A prior US tax snapshot is missing."));
            var y = result.GetValueOrDefault(line.EmployeeId) ?? new TaxYtd(0,0,0,0);
            result[line.EmployeeId] = new(y.SocialSecurity + s.SocialSecurityWages, y.Medicare + s.MedicareWages,
                y.Futa + s.FutaWages, y.Other + s.OtherWages);
        }
        return result;
    }

    public async Task<object> TaxLiabilities(Guid tenant, Guid runId)
    {
        var run = await Find<PayRun>(tenant, runId);
        if (run.UsTaxYear is null && run.PayrollCountry != "VN") throw new RuleViolation("This run has no country tax breakdown.");
        var lines = await db.ForCompany<PayLine>(tenant).Where(x => x.PayRunId == runId).ToListAsync();
        var items = lines.SelectMany(x => Deserialize<TaxSnapshot>(x.TaxDetailJson!).Items);
        var paid = await db.ForCompany<TaxRemittance>(tenant).Where(x => x.PayRunId == runId).ToListAsync();
        return items.GroupBy(x => new { x.Code, x.Name }).Select(g => new {
            taxCode = g.Key.Code, name = g.Key.Name, employee = g.Sum(x => x.Employee), employer = g.Sum(x => x.Employer),
            paid = paid.Where(x => x.TaxCode == g.Key.Code).Sum(x => x.Amount),
            outstanding = g.Sum(x => x.Employee + x.Employer) - paid.Where(x => x.TaxCode == g.Key.Code).Sum(x => x.Amount)
        }).OrderBy(x => x.taxCode).ToList();
    }

    public async Task<TaxRemittance> RecordTaxRemittance(Guid tenant, Guid runId, TaxRemittanceInput input)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var run = await Find<PayRun>(tenant, runId);
        if (run.Status != RunStatus.Finalised || (run.UsTaxYear is null && run.PayrollCountry != "VN"))
            throw new RuleViolation("Only finalised country payroll has payable tax liabilities.");
        var lines = await db.ForCompany<PayLine>(tenant).Where(x => x.PayRunId == runId).ToListAsync();
        var due = lines.SelectMany(x => Deserialize<TaxSnapshot>(x.TaxDetailJson!).Items)
            .Where(x => x.Code == input.TaxCode).Sum(x => x.Employee + x.Employer);
        var paid = await db.ForCompany<TaxRemittance>(tenant).Where(x => x.PayRunId == runId && x.TaxCode == input.TaxCode)
            .SumAsync(x => x.Amount);
        var amount = Money(input.Amount);
        if (amount <= 0 || amount > due - paid || input.PaidDate < run.PayDate)
            throw new RuleViolation("Payment must be positive, no greater than the outstanding liability, and dated on or after payday.");
        var item = new TaxRemittance { TenantId = tenant, PayRunId = runId, TaxCode = input.TaxCode,
            Amount = amount, PaidDate = input.PaidDate, Reference = Required(input.Reference, "Payment reference") };
        db.TaxRemittances.Add(item); await db.SaveChangesAsync(); await tx.CommitAsync(); return item;
    }
}
