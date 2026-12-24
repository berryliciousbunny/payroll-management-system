using System.Text.Json;
using System.Text.Json.Serialization;
using static Payroll.Api.Rules;

namespace Payroll.Api;

public sealed record TaxItem(string Code, string Name, decimal Employee, decimal Employer);
public sealed record TaxSnapshot(decimal GrossUp, decimal SocialSecurityWages, decimal MedicareWages,
    decimal FutaWages, decimal OtherWages, List<TaxItem> Items);
public sealed record TaxYtd(decimal SocialSecurity, decimal Medicare, decimal Futa, decimal Other);

public static class UsPayrollTax2026
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() } };
    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Json);
    public static T Deserialize<T>(string value) => JsonSerializer.Deserialize<T>(value, Json)
        ?? throw new RuleViolation("Tax data is missing.");

    // Publication 15-T, 2026, annual percentage method, worksheet 1A.
    private static readonly decimal[] Rates = [0m, .10m, .12m, .22m, .24m, .32m, .35m, .37m];
    private static decimal[] Bases(FilingStatus status, bool multiple) => (status, multiple) switch
    {
        (FilingStatus.MarriedJointly, false) => [0,0,2480,11600,35932,82048,116896,206583.50m],
        (FilingStatus.MarriedJointly, true) => [0,0,1240,5800,17966,41024,58448,103291.75m],
        (FilingStatus.Single, false) => [0,0,1240,5800,17966,41024,58448,192979.25m],
        (FilingStatus.Single, true) => [0,0,620,2900,8983,20512,29224,96489.63m],
        (FilingStatus.HeadOfHousehold, false) => [0,0,1770,7740,16155,39207,56631,191171],
        (FilingStatus.HeadOfHousehold, true) => [0,0,885,3870,8077.50m,19603.50m,28315.50m,95585.50m],
        _ => throw new RuleViolation("Unknown W-4 filing status.")
    };
    private static decimal[] Thresholds(FilingStatus status, bool multiple) => (status, multiple) switch
    {
        (FilingStatus.MarriedJointly, false) => [0,19300,44100,120100,230700,422850,531750,788000],
        (FilingStatus.MarriedJointly, true) => [0,16100,28500,66500,121800,217875,272325,400450],
        (FilingStatus.Single, false) => [0,7500,19900,57900,113200,209275,263725,648100],
        (FilingStatus.Single, true) => [0,8050,14250,33250,60900,108938,136163,328350],
        (FilingStatus.HeadOfHousehold, false) => [0,15550,33250,83000,121250,217300,271750,656150],
        (FilingStatus.HeadOfHousehold, true) => [0,12075,20925,45800,64925,112950,140175,332375],
        _ => throw new RuleViolation("Unknown W-4 filing status.")
    };
    public static decimal FederalMonthly(decimal wages, EmployeeTaxProfile profile, int year = 2026)
    {
        if (year is not (2026 or 2027)) throw new RuleViolation("Unsupported US tax year.");
        if (profile.FederalExempt) return 0;
        var schedule = year == 2027 ? UsWithholdingTables2027.Schedule(profile.FilingStatus, profile.MultipleJobs)
            : (Thresholds(profile.FilingStatus, profile.MultipleJobs), Bases(profile.FilingStatus, profile.MultipleJobs));
        var (thresholds, bases) = schedule;
        decimal adjustment = profile.MultipleJobs ? 0 : profile.FilingStatus == FilingStatus.MarriedJointly ? 12900 : 8600;
        decimal annual = Math.Max(0, wages * 12 + profile.AnnualOtherIncome - profile.AnnualDeductions - adjustment);
        int row = Array.FindLastIndex(thresholds, x => annual >= x);
        decimal tax = bases[row] + (annual - thresholds[row]) * Rates[row];
        return Money(Math.Max(0, tax / 12 - profile.AnnualCredits / 12) + profile.ExtraWithholding);
    }

    public static void ValidateRules(IReadOnlyList<AdditionalTaxRule> rules)
    {
        var codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in rules)
        {
            if (string.IsNullOrWhiteSpace(r.Code) || !r.Code.All(c => char.IsAsciiLetterOrDigit(c) || c == '_') ||
                !r.Code.StartsWith("ADD_", StringComparison.Ordinal) || !codes.Add(r.Code) ||
                string.IsNullOrWhiteSpace(r.Name) || string.IsNullOrWhiteSpace(r.Jurisdiction) ||
                r.EmployeeRate is < 0 or > 1 || r.EmployerRate is < 0 or > 1 || r.AnnualWageCap is < 0)
                throw new RuleViolation("Additional taxes need unique ADD_ codes, a jurisdiction, valid rates and a nonnegative cap.");
        }
    }

    public static TaxSnapshot Calculate(decimal taxable, EmployeeTaxProfile profile, UsTaxPolicy policy, TaxYtd prior)
    {
        if (policy.Year is not (2026 or 2027)) throw new RuleViolation("Only US tax years 2026 and 2027 are implemented.");
        decimal socialSecurityCap = policy.Year == 2027 ? 192300 : 184500;
        var rules = Deserialize<List<AdditionalTaxRule>>(policy.AdditionalRulesJson);
        ValidateRules(rules);
        var overrides = Deserialize<Dictionary<string, AdditionalTaxOverride>>(profile.AdditionalOverridesJson);
        if (overrides.Any(x => !rules.Any(r => r.Code == x.Key && r.Jurisdiction == profile.Jurisdiction) ||
            x.Value.EmployeeAmount is < 0 || x.Value.EmployerAmount is < 0))
            throw new RuleViolation("Additional tax overrides must match the employee jurisdiction and contain nonnegative amounts.");
        if (taxable < 0) throw new RuleViolation("Taxable wages cannot be negative.");
        TaxSnapshot Compute(decimal supplement)
        {
            decimal wage = Money(taxable + supplement);
            decimal ss = profile.SocialSecurityExempt ? 0 : wage;
            decimal med = profile.MedicareExempt ? 0 : wage;
            decimal futa = profile.FutaExempt ? 0 : wage;
            decimal ssTax = Money(Math.Min(ss, Math.Max(0, socialSecurityCap - prior.SocialSecurity)) * .062m);
            decimal medTax = Money(med * .0145m);
            decimal addMed = Money((Math.Max(0, prior.Medicare + med - 200000) -
                Math.Max(0, prior.Medicare - 200000)) * .009m);
            decimal futaTax = Money(Math.Min(futa, Math.Max(0, 7000 - prior.Futa)) * (.06m - policy.FutaCreditRate));
            var items = new List<TaxItem> {
                new("US_FIT", "Federal income withholding", FederalMonthly(wage, profile, policy.Year), 0),
                new("US_SS", "Social Security", ssTax, ssTax),
                new("US_MED", "Medicare", medTax, medTax),
                new("US_ADD_MED", "Additional Medicare", addMed, 0),
                new("US_FUTA", "Federal unemployment", 0, futaTax)
            };
            foreach (var r in rules.Where(r => r.Jurisdiction == profile.Jurisdiction))
            {
                decimal baseWage = r.AnnualWageCap is decimal cap
                    ? Math.Min(wage, Math.Max(0, cap - prior.Other)) : wage;
                overrides.TryGetValue(r.Code, out var manual);
                items.Add(new(r.Code, r.Name, manual?.EmployeeAmount ?? Money(baseWage * r.EmployeeRate),
                    manual?.EmployerAmount ?? Money(baseWage * r.EmployerRate)));
            }
            return new(supplement, ss, med, futa, wage, items);
        }
        if (!policy.EmployerPaysEmployeeTaxes) return Compute(0);
        decimal grossUp = 0;
        for (int i = 0; i < 200; i++)
        {
            var result = Compute(grossUp);
            decimal next = Money(result.Items.Sum(x => x.Employee));
            if (next == grossUp) return result;
            grossUp = next;
            if (grossUp > Math.Max(10000000m, taxable * 100))
                break;
        }
        throw new RuleViolation("Employer tax gross-up did not converge. Review the tax rates and overrides.");
    }
}
