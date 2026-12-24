using static Payroll.Api.Rules;

namespace Payroll.Api;

public static class VietnamPayrollTax2026
{
    private static decimal Dong(decimal value) => Math.Round(value, 0, MidpointRounding.AwayFromZero);

    public static void ValidateContributions(IReadOnlyList<VietnamContributionRule> rules)
    {
        if (rules.Any(r => r is null || string.IsNullOrWhiteSpace(r.Code) || r.Code == "VN_PIT" || !r.Code.StartsWith("VN_", StringComparison.Ordinal) ||
            !r.Code.All(c => char.IsAsciiLetterOrDigit(c) || c == '_') || string.IsNullOrWhiteSpace(r.Name) ||
            r.EmployeeRate is < 0 or > 1 || r.EmployerRate is < 0 or > 1 || r.MonthlyWageCap is <= 0) ||
            rules.Select(r => r.Code).Distinct(StringComparer.Ordinal).Count() != rules.Count)
            throw new RuleViolation("Vietnam contributions require unique VN_ codes, names, rates from 0 to 1 and positive caps when supplied.");
    }

    public static decimal IncomeTax(decimal taxableIncome, bool resident, int dependents)
    {
        if (dependents < 0 || dependents > 100) throw new RuleViolation("Invalid dependent count.");
        if (!resident) return Dong(Math.Max(0, taxableIncome) * .20m);
        decimal income = Math.Max(0, taxableIncome - 15500000m - 6200000m * dependents);
        decimal[] limits = [10000000m, 30000000m, 60000000m, 100000000m, decimal.MaxValue];
        decimal[] rates = [.05m, .10m, .20m, .30m, .35m];
        decimal previous = 0, tax = 0;
        for (int i = 0; i < limits.Length; i++)
        {
            tax += Math.Max(0, Math.Min(income, limits[i]) - previous) * rates[i];
            previous = limits[i];
        }
        return Dong(tax);
    }

    public static TaxSnapshot Calculate(decimal taxable, CountryPayrollProfile profile, VietnamTaxPolicy policy)
    {
        if (policy.Year is not (2026 or 2027)) throw new RuleViolation("Only Vietnam tax years 2026 and 2027 are implemented.");
        if (profile.VietnamResident && !profile.VietnamProgressiveEligible)
            throw new RuleViolation("Vietnam resident payroll requires accountant confirmation of progressive withholding eligibility.");
        if (taxable < 0 || profile.VietnamInsuranceSalary < 0 || taxable != decimal.Truncate(taxable) ||
            profile.VietnamInsuranceSalary != decimal.Truncate(profile.VietnamInsuranceSalary))
            throw new RuleViolation("Vietnam wages and insurance salary must be whole VND amounts.");
        var rules = UsPayrollTax2026.Deserialize<List<VietnamContributionRule>>(policy.ContributionsJson);
        ValidateContributions(rules);
        var covered = UsPayrollTax2026.Deserialize<List<string>>(profile.VietnamCoveredCodesJson);
        if (covered.Distinct().Count() != covered.Count || covered.Any(c => !rules.Any(r => r.Code == c)))
            throw new RuleViolation("Vietnam coverage codes must match the configured contribution rules.");
        if (covered.Count > 0 && profile.VietnamInsuranceSalary <= 0)
            throw new RuleViolation("Covered Vietnam contributions require a positive insurable salary.");
        var contributions = rules.Where(r => covered.Contains(r.Code)).Select(r => {
            var basis = Math.Min(profile.VietnamInsuranceSalary, r.MonthlyWageCap ?? decimal.MaxValue);
            return new TaxItem(r.Code, r.Name, Dong(basis * r.EmployeeRate), Dong(basis * r.EmployerRate));
        }).ToList();
        decimal employeeInsurance = contributions.Sum(x => x.Employee);
        decimal Pit(decimal supplement) => IncomeTax(taxable + supplement - (profile.VietnamResident ? employeeInsurance : 0),
            profile.VietnamResident, profile.VietnamDependents);
        decimal grossUp = 0;
        if (policy.EmployerPaysIncomeTax)
        {
            bool converged = false;
            for (int i = 0; i < 200; i++)
            {
                decimal next = Pit(grossUp);
                if (next == grossUp) { converged = true; break; }
                grossUp = next;
            }
            if (!converged) throw new RuleViolation("Vietnam income tax gross-up did not converge.");
        }
        contributions.Insert(0, new TaxItem("VN_PIT", "Vietnam personal income tax", Pit(grossUp), 0));
        return new TaxSnapshot(grossUp, 0, 0, 0, taxable + grossUp, contributions);
    }
}
