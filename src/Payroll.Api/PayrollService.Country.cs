using System.Data;
using Microsoft.EntityFrameworkCore;
using static Payroll.Api.Rules;
using static Payroll.Api.UsPayrollTax2026;

namespace Payroll.Api;

public sealed partial class PayrollService
{
    public static string? CurrencyCode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var code = value.Trim().ToUpperInvariant();
        if (code.Length != 3 || !code.All(char.IsAsciiLetter)) throw new RuleViolation("Currency must be a three-letter code.");
        return code;
    }

    public static string? CountryCode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var code = value.Trim().ToUpperInvariant();
        if (code is not ("US" or "VN")) throw new RuleViolation("Payroll country must be US or VN.");
        return code;
    }

    public static string CountryCurrency(string country) => country == "US" ? "USD" : "VND";

    public async Task<CountryPayrollProfile> SetCountryProfile(Guid tenant, CountryPayrollProfileInput input)
    {
        await Find<Employee>(tenant, input.EmployeeId);
        string country = CountryCode(input.Country) ?? throw new RuleViolation("Payroll country is required.");
        string currency = CurrencyCode(input.Currency) ?? throw new RuleViolation("Currency is required.");
        if (input.Year is not (2026 or 2027) || currency != CountryCurrency(country))
            throw new RuleViolation("Use year 2026 or 2027 and the payroll country's currency.");
        string work = (input.WorkCountry ?? "").Trim().ToUpperInvariant();
        string tax = (input.TaxCountry ?? "").Trim().ToUpperInvariant();
        if (work.Length != 2 || tax.Length != 2 || !work.All(char.IsAsciiLetter) || !tax.All(char.IsAsciiLetter))
            throw new RuleViolation("Enter two-letter work and tax country codes.");
        if (input.SingleJurisdictionConfirmed && (input.CrossBorder || work != country || tax != country))
            throw new RuleViolation("Cross-border or mismatched countries require external review.");
        if (input.VietnamDependents is < 0 or > 100 || input.VietnamInsuranceSalary < 0 ||
            input.VietnamInsuranceSalary != decimal.Truncate(input.VietnamInsuranceSalary) || input.VietnamCoveredCodes is null ||
            input.VietnamCoveredCodes.Any(string.IsNullOrWhiteSpace))
            throw new RuleViolation("Enter valid Vietnam dependents, whole VND insurance salary and coverage codes.");
        string reference = input.SingleJurisdictionConfirmed ? Required(input.ReviewReference, "Accountant review reference") : (input.ReviewReference ?? "").Trim();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await (from line in db.ForCompany<PayLine>(tenant)
                   join run in db.ForCompany<PayRun>(tenant) on line.PayRunId equals run.Id
                   where line.EmployeeId == input.EmployeeId && run.PayDate.Year == input.Year &&
                       (run.Status == RunStatus.Review || run.Status == RunStatus.Approved) select line.Id).AnyAsync())
            throw new RuleViolation("Cancel pending runs before changing the country profile.");
        var p = await db.ForCompany<CountryPayrollProfile>(tenant).SingleOrDefaultAsync(x => x.EmployeeId == input.EmployeeId && x.Year == input.Year);
        if (p is not null && (p.Country != country || p.WorkCountry != work || p.TaxCountry != tax || p.Currency != currency) &&
            await (from line in db.ForCompany<PayLine>(tenant)
                   join run in db.ForCompany<PayRun>(tenant) on line.PayRunId equals run.Id
                   where line.EmployeeId == input.EmployeeId && run.PayDate.Year == input.Year &&
                       run.Status == RunStatus.Finalised && run.PayrollCountry != null select line.Id).AnyAsync())
            throw new RuleViolation("Country and currency changes after finalisation require a separate reviewed process.");
        if (p is null) { p = new CountryPayrollProfile { TenantId = tenant, EmployeeId = input.EmployeeId, Year = input.Year }; db.CountryPayrollProfiles.Add(p); }
        p.Country = country; p.Currency = currency; p.WorkCountry = work; p.TaxCountry = tax;
        p.SingleJurisdictionConfirmed = input.SingleJurisdictionConfirmed; p.CrossBorder = input.CrossBorder;
        p.ReviewReference = reference; p.VietnamResident = input.VietnamResident; p.VietnamDependents = input.VietnamDependents;
        p.VietnamProgressiveEligible = input.VietnamProgressiveEligible;
        p.VietnamInsuranceSalary = input.VietnamInsuranceSalary; p.VietnamCoveredCodesJson = Serialize(input.VietnamCoveredCodes);
        await db.SaveChangesAsync(); await tx.CommitAsync(); return p;
    }

    public async Task<VietnamTaxPolicy> SetVietnamPolicy(Guid tenant, VietnamTaxPolicyInput input)
    {
        await Company(tenant);
        if (input.Year is not (2026 or 2027) || input.Contributions is null)
            throw new RuleViolation("Use year 2026 or 2027 and provide contribution rules.");
        var effective = input.EffectiveFrom ?? new DateOnly(input.Year, 1, 1);
        if (effective.Year != input.Year || effective.Day != 1)
            throw new RuleViolation("Vietnam policy must start on the first day of a month in the tax year.");
        VietnamPayrollTax2026.ValidateContributions(input.Contributions);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await db.ForCompany<PayRun>(tenant).AnyAsync(x => x.PayrollCountry == "VN" && x.PeriodStart >= effective && x.Status != RunStatus.Cancelled))
            throw new RuleViolation("A Vietnam run already covers this period or later. Cancel pending runs first and review finalised runs externally.");
        var p = await db.ForCompany<VietnamTaxPolicy>(tenant).SingleOrDefaultAsync(x => x.Year == input.Year && x.EffectiveFrom == effective);
        if (p is null) { p = new VietnamTaxPolicy { TenantId = tenant, Year = input.Year, EffectiveFrom = effective }; db.VietnamTaxPolicies.Add(p); }
        p.EmployerPaysIncomeTax = input.EmployerPaysIncomeTax; p.ContributionsJson = Serialize(input.Contributions);
        await db.SaveChangesAsync(); await tx.CommitAsync(); return p;
    }
}
