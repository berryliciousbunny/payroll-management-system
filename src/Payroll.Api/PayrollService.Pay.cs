using System.Data;
using Microsoft.EntityFrameworkCore;
using static Payroll.Api.Rules;

namespace Payroll.Api;

public sealed partial class PayrollService
{
    public async Task<Compensation> SetCompensation(Guid tenant, CompensationInput input)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await Find<Employee>(tenant, input.EmployeeId);
        var amount = Nonnegative(input.MonthlyBase, "Monthly base");
        var currency = CurrencyCode(input.Currency);
        var history = await db.ForCompany<Compensation>(tenant).Where(x => x.EmployeeId == input.EmployeeId)
            .OrderByDescending(x => x.EffectiveFrom).ToListAsync();
        if (history.Count > 0)
        {
            var latest = history[0];
            if (input.EffectiveFrom == latest.EffectiveFrom && latest.Currency is null && currency is not null && latest.MonthlyBase == amount)
            {
                latest.Currency = currency;
                await db.SaveChangesAsync(); await tx.CommitAsync(); return latest;
            }
            if (input.EffectiveFrom <= latest.EffectiveFrom)
                throw new RuleViolation("New compensation must start after the latest record.");
            latest.EffectiveTo = input.EffectiveFrom.AddDays(-1);
        }
        var item = new Compensation { TenantId = tenant, EmployeeId = input.EmployeeId,
            MonthlyBase = amount, EffectiveFrom = input.EffectiveFrom, Currency = currency };
        db.Compensations.Add(item);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return item;
    }

    public async Task<EmployeeComponent> Assign(Guid tenant, AssignmentInput input)
    {
        await Find<Employee>(tenant, input.EmployeeId);
        await Find<PayComponent>(tenant, input.PayComponentId);
        if (await db.ForCompany<EmployeeComponent>(tenant).AnyAsync(x => x.EmployeeId == input.EmployeeId &&
            x.PayComponentId == input.PayComponentId && x.EffectiveTo == null))
            throw new RuleViolation("This component is already assigned.");
        return await Save(tenant, new EmployeeComponent { EmployeeId = input.EmployeeId,
            PayComponentId = input.PayComponentId, EffectiveFrom = input.EffectiveFrom });
    }

    public async Task<TaxRule> SetTax(Guid tenant, TaxInput input)
    {
        if (input.InsuranceRate is < 0 or > 1) throw new RuleViolation("Insurance rate must be between zero and one.");
        if (input.Brackets is null) throw new RuleViolation("Tax brackets are required.");
        Tax(0, input.Brackets);
        if (await db.ForCompany<TaxRule>(tenant).AnyAsync(x => x.EffectiveFrom == input.EffectiveFrom))
            throw new RuleViolation("A tax rule already starts on this date.");
        return await Save(tenant, new TaxRule { EffectiveFrom = input.EffectiveFrom,
            InsuranceRate = input.InsuranceRate,
            BracketsJson = System.Text.Json.JsonSerializer.Serialize(input.Brackets) });
    }

    public async Task<PayRun> Calculate(Guid tenant, RunInput input)
    {
        if (input.PeriodEnd < input.PeriodStart || input.PayDate < input.PeriodEnd)
            throw new RuleViolation("The pay period and pay date are invalid.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var company = await Company(tenant);
        var country = CountryCode(input.PayrollCountry);
        var profiles = await db.ForCompany<CountryPayrollProfile>(tenant).Where(x => x.Year == input.PayDate.Year)
            .ToDictionaryAsync(x => x.EmployeeId);
        if (country is null && await db.ForCompany<CountryPayrollProfile>(tenant).AnyAsync())
            throw new RuleViolation("Select US or VN for country payroll runs.");
        if (await db.ForCompany<PayRun>(tenant).AnyAsync(x =>
            x.Status != RunStatus.Cancelled && x.CorrectionOfId == null &&
            (x.PayrollCountry == country || x.PayrollCountry == null || country == null) &&
            x.PeriodStart <= input.PeriodEnd && x.PeriodEnd >= input.PeriodStart))
            throw new RuleViolation("A pay run already covers part of this period.");
        var usPolicy = country != "VN" ? await db.ForCompany<UsTaxPolicy>(tenant).SingleOrDefaultAsync(x => x.Year == input.PayDate.Year) : null;
        var vnPolicy = country == "VN" ? await db.ForCompany<VietnamTaxPolicy>(tenant)
            .Where(x => x.Year == input.PayDate.Year && x.EffectiveFrom <= input.PeriodStart)
            .OrderByDescending(x => x.EffectiveFrom).FirstOrDefaultAsync()
            ?? throw new RuleViolation("Configure the Vietnam tax policy first.") : null;
        if (country == "US" && usPolicy is null)
            throw new RuleViolation("Configure the US tax policy first.");
        if (country is not null && await db.ForCompany<PayRun>(tenant).AnyAsync(x =>
            x.PayrollCountry == country && x.Status != RunStatus.Cancelled &&
            (x.PeriodStart >= input.PeriodStart || x.PayDate >= input.PayDate)))
            throw new RuleViolation("Process each country's payroll periods in chronological order.");
        if (country is not null && await db.ForCompany<PayRun>(tenant).AnyAsync(x =>
            x.PayrollCountry == country && (x.Status == RunStatus.Review || x.Status == RunStatus.Approved)))
            throw new RuleViolation("Finalise or cancel pending runs for this country first.");
        if (country is null && usPolicy is null && await db.ForCompany<UsTaxPolicy>(tenant).AnyAsync())
            throw new RuleViolation("Configure a supported US tax policy for the pay date year before calculating payroll.");
        if (country is null && usPolicy is not null && (await Company(tenant)).Currency != "USD")
            throw new RuleViolation("Legacy US payroll requires USD. Select a country payroll run.");
        TaxRule? tax = null;
        if (usPolicy is null && vnPolicy is null)
            tax = await db.ForCompany<TaxRule>(tenant).Where(x => x.EffectiveFrom <= input.PeriodStart)
                .OrderByDescending(x => x.EffectiveFrom).FirstOrDefaultAsync()
                ?? throw new RuleViolation("Configure a tax rule before calculating payroll.");
        if ((usPolicy is not null || vnPolicy is not null) && (input.PeriodStart.Day != 1 ||
            input.PeriodEnd != input.PeriodStart.AddMonths(1).AddDays(-1) ||
            input.PeriodStart.Year != input.PayDate.Year))
            throw new RuleViolation("Country tax mode requires a full monthly period and a pay date in the same year.");
        var ytd = usPolicy is null ? new Dictionary<Guid, TaxYtd>() : await UsYearToDate(tenant, input.PayDate);
        var employees = await db.ForCompany<Employee>(tenant).Where(x => x.Active &&
            x.StartDate <= input.PeriodEnd && (x.EndDate == null || x.EndDate >= input.PeriodStart)).ToListAsync();
        if (country is not null)
        {
            if (employees.Any(e => !profiles.ContainsKey(e.Id)))
                throw new RuleViolation("Assign a country payroll profile to every eligible employee before running country payroll.");
            employees = employees.Where(e => profiles[e.Id].Country == country).ToList();
            if (employees.Any(e => e.StartDate > input.PeriodStart || (e.EndDate != null && e.EndDate < input.PeriodEnd)))
                throw new RuleViolation("Partial-month employment requires a separately reviewed payroll calculation.");
            if (employees.Any(e => !profiles[e.Id].SingleJurisdictionConfirmed || profiles[e.Id].CrossBorder ||
                profiles[e.Id].WorkCountry != country || profiles[e.Id].TaxCountry != country ||
                profiles[e.Id].Currency != CountryCurrency(country)))
                throw new RuleViolation("Cross-border or unconfirmed employees require external payroll review.");
        }
        if (employees.Count == 0) throw new RuleViolation("No employees are eligible for this period.");
        var unpaidLeave = await UnpaidLeaveDays(tenant, input, employees);
        var workingDays = unpaidLeave.Count == 0 ? 0 : WorkingDays(input.PeriodStart, input.PeriodEnd,
            await HolidayDates(tenant, input.PeriodStart, input.PeriodEnd));
        var leaveExceptions = await db.ForCompany<UnpaidLeaveException>(tenant).ToListAsync();
        var run = new PayRun { TenantId = tenant, PeriodStart = input.PeriodStart,
            PeriodEnd = input.PeriodEnd, PayDate = input.PayDate, Status = RunStatus.Review, UsTaxYear = usPolicy?.Year,
            PayrollCountry = country, Currency = country is null ? null : CountryCurrency(country) };
        foreach (var employee in employees)
        {
            var compensation = await db.ForCompany<Compensation>(tenant).Where(x =>
                x.EmployeeId == employee.Id && x.EffectiveFrom <= input.PeriodStart &&
                (x.EffectiveTo == null || x.EffectiveTo >= input.PeriodStart))
                .OrderByDescending(x => x.EffectiveFrom).FirstOrDefaultAsync()
                ?? throw new RuleViolation($"Missing compensation at period start for employee {employee.Number}.");
            var components = await (from a in db.ForCompany<EmployeeComponent>(tenant)
                join c in db.ForCompany<PayComponent>(tenant) on a.PayComponentId equals c.Id
                where a.EmployeeId == employee.Id && a.EffectiveFrom <= input.PeriodStart &&
                    (a.EffectiveTo == null || a.EffectiveTo >= input.PeriodStart)
                select c).ToListAsync();
            if (country is not null && (compensation.Currency != run.Currency || components.Any(c => c.Currency != run.Currency)))
                throw new RuleViolation($"Employee {employee.Number} needs compensation and components explicitly denominated in {run.Currency}.");
            if (country == "VN" && (compensation.MonthlyBase != decimal.Truncate(compensation.MonthlyBase) ||
                components.Any(c => c.Amount != decimal.Truncate(c.Amount))))
                throw new RuleViolation($"Employee {employee.Number} needs whole VND amounts.");
            var earnings = components.Where(x => x.Kind == ComponentKind.Earning).Sum(x => x.Amount);
            var other = components.Where(x => x.Kind == ComponentKind.Deduction).Sum(x => x.Amount);
            var unpaidDays = unpaidLeave.GetValueOrDefault(employee.Id);
            var taxableEarnings = components.Where(x => x.Kind == ComponentKind.Earning && x.Taxable).Sum(x => x.Amount);
            // A department's rate comes before its country's, and the company's rate covers everyone else.
            var leaveException = leaveExceptions.Find(x => x.Department != "" && SameDepartment(x.Department, employee.Department))
                ?? leaveExceptions.Find(x => x.Country != "" && x.Country == country);
            var (dayDivisor, includesAllowances) = leaveException is null
                ? (company.UnpaidLeaveDayDivisor, company.UnpaidLeaveIncludesAllowances)
                : (leaveException.DayDivisor, leaveException.IncludesAllowances);
            decimal LeaveDeduction(decimal allowances) => UnpaidLeaveDeduction(
                compensation.MonthlyBase + (includesAllowances ? allowances : 0),
                unpaidDays, workingDays, dayDivisor, country == "VN");
            var leaveDeduction = LeaveDeduction(earnings);
            // Only the taxable share of the deduction lowers taxable wages.
            var taxable = compensation.MonthlyBase + taxableEarnings - LeaveDeduction(taxableEarnings);
            earnings -= leaveDeduction;
            var gross = Money(compensation.MonthlyBase + earnings);
            var baseGross = gross;
            TaxSnapshot? snapshot = null;
            EmployeeTaxProfile? usProfile = null;
            TaxYtd prior = new(0,0,0,0);
            decimal taxAmount, insurance;
            if (usPolicy is not null)
            {
                var profile = await db.ForCompany<EmployeeTaxProfile>(tenant)
                    .SingleOrDefaultAsync(x => x.EmployeeId == employee.Id && x.Year == usPolicy.Year)
                    ?? throw new RuleViolation($"Missing US tax profile for employee {employee.Number}.");
                usProfile = profile;
                prior = ytd.GetValueOrDefault(employee.Id) ?? new TaxYtd(0,0,0,0);
                prior = new(prior.SocialSecurity + profile.OpeningSocialSecurityWages,
                    prior.Medicare + profile.OpeningMedicareWages, prior.Futa + profile.OpeningFutaWages,
                    prior.Other + profile.OpeningOtherWages);
                snapshot = UsPayrollTax2026.Calculate(taxable, profile, usPolicy, prior);
                gross = Money(gross + snapshot.GrossUp);
                taxAmount = snapshot.Items.Sum(x => x.Employee);
                insurance = 0;
            }
            else if (vnPolicy is not null)
            {
                snapshot = VietnamPayrollTax2026.Calculate(taxable, profiles[employee.Id], vnPolicy);
                gross = Money(gross + snapshot.GrossUp);
                taxAmount = snapshot.Items.Where(x => x.Code == "VN_PIT").Sum(x => x.Employee);
                insurance = snapshot.Items.Where(x => x.Code != "VN_PIT").Sum(x => x.Employee);
            }
            else
            {
                taxAmount = Tax(taxable, ParseBrackets(tax!.BracketsJson));
                insurance = Money(gross * tax.InsuranceRate);
            }
            var deductions = Money(other + taxAmount + insurance);
            if (deductions > gross) throw new RuleViolation($"Deductions exceed gross for employee {employee.Number}.");
            var net = Money(gross - deductions);
            db.PayLines.Add(new PayLine { TenantId = tenant, PayRunId = run.Id, EmployeeId = employee.Id,
                BaseAmount = compensation.MonthlyBase, Earnings = earnings + (snapshot?.GrossUp ?? 0), Tax = taxAmount,
                Insurance = insurance, Deductions = deductions, Gross = gross, Net = net,
                TaxDetailJson = snapshot is null ? null : UsPayrollTax2026.Serialize(snapshot),
                CountryReviewJson = country is null ? null : UsPayrollTax2026.Serialize(new {
                    Profile = profiles[employee.Id], UsPolicyId = usPolicy?.Id, VietnamPolicyId = vnPolicy?.Id }),
                TaxInputsJson = country is null ? null : UsPayrollTax2026.Serialize(new CountryTaxBasis(
                    baseGross, taxable, other, profiles[employee.Id], usProfile, usPolicy, vnPolicy, prior)),
                ComponentsJson = System.Text.Json.JsonSerializer.Serialize(components.Select(c => new { c.Name, c.Kind, c.Amount })
                    .Concat(leaveDeduction == 0 ? [] : [new { Name = FormattableString.Invariant($"Unpaid leave ({unpaidDays:0.##} {(unpaidDays == 1 ? "day" : "days")})"),
                        Kind = ComponentKind.Earning, Amount = -leaveDeduction }])) });
            run.TotalGross += gross;
            run.TotalNet += net;
        }
        db.PayRuns.Add(run);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return run;
    }

    private async Task<HashSet<DateOnly>> HolidayDates(Guid tenant, DateOnly start, DateOnly end) =>
        (await db.ForCompany<Holiday>(tenant).Where(x => x.Date >= start && x.Date <= end)
            .Select(x => x.Date).ToListAsync()).ToHashSet();

    // Counts only the working days that fall inside the pay period, so leave spanning two periods is split between them.
    private async Task<Dictionary<Guid, decimal>> UnpaidLeaveDays(Guid tenant, RunInput input, List<Employee> employees)
    {
        var requests = await (from r in db.ForCompany<LeaveRequest>(tenant)
            join t in db.ForCompany<LeaveType>(tenant) on r.LeaveTypeId equals t.Id
            where !t.Paid && (r.Status == LeaveStatus.Approved || r.Status == LeaveStatus.Pending) &&
                r.StartDate <= input.PeriodEnd && r.EndDate >= input.PeriodStart
            select r).ToListAsync();
        var numbers = employees.ToDictionary(x => x.Id, x => x.Number);
        requests = requests.Where(x => numbers.ContainsKey(x.EmployeeId)).ToList();
        if (requests.FirstOrDefault(x => x.Status == LeaveStatus.Pending) is LeaveRequest pending)
            throw new RuleViolation($"Approve or reject the pending unpaid leave for employee {numbers[pending.EmployeeId]} before calculating payroll.");
        var holidays = await HolidayDates(tenant, input.PeriodStart, input.PeriodEnd);
        var result = new Dictionary<Guid, decimal>();
        foreach (var request in requests)
        {
            var start = request.StartDate > input.PeriodStart ? request.StartDate : input.PeriodStart;
            var end = request.EndDate < input.PeriodEnd ? request.EndDate : input.PeriodEnd;
            decimal days = WorkingDays(start, end, holidays) * (request.HalfDay ? 0.5m : 1);
            if (days > 0) result[request.EmployeeId] = result.GetValueOrDefault(request.EmployeeId) + days;
        }
        return result;
    }

    public async Task<PayRun> Finalise(Guid tenant, Guid id)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var run = await Find<PayRun>(tenant, id);
        if (run.Status != RunStatus.Approved) throw new RuleViolation("Approve the run before finalising.");
        var lines = await db.ForCompany<PayLine>(tenant).Where(x => x.PayRunId == id).ToListAsync();
        foreach (var line in lines)
            db.Payslips.Add(new Payslip { TenantId = tenant, PayRunId = id, EmployeeId = line.EmployeeId,
                Gross = line.Gross, Deductions = line.Deductions, Net = line.Net });
        run.Status = RunStatus.Finalised;
        run.FinalisedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return run;
    }
}
