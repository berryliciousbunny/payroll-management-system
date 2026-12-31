using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Payroll.Api;
using Xunit;

namespace Payroll.Tests;

public sealed class UnpaidLeaveTests
{
    private static readonly RunInput December = new(new(2026, 12, 1), new(2026, 12, 31), new(2026, 12, 31));

    private static PayrollDb Database() => new(new DbContextOptionsBuilder<PayrollDb>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options);

    private static async Task<(Guid Company, Guid Employee)> Setup(PayrollService service, decimal salary)
    {
        var company = await service.CreateCompany(new("Example", "example", "US", "USD"));
        var employee = await service.Employee(company.Id,
            new(1, "Alex Example", "alex@example.test", "Analyst", "Operations", new(2026, 1, 1), null));
        await service.SetCompensation(company.Id, new(employee.Id, salary, new(2026, 1, 1)));
        await service.SetTax(company.Id, new(new(2026, 1, 1), 0, [new(null, 0.1m)]));
        return (company.Id, employee.Id);
    }

    private static async Task<LeaveRequest> Request(PayrollService service, Guid company, Guid employee, bool paid,
        DateOnly start, DateOnly end, bool halfDay = false)
    {
        var type = await service.CreateLeaveType(company, new(paid ? "Annual" : "Unpaid", paid, 0, 30));
        await service.CreditLeave(company, new(employee, type.Id, 30, "Opening"));
        return await service.RequestLeave(company, new(employee, type.Id, start, end, halfDay, null));
    }

    [Theory]
    [InlineData(2300, 2, 23, null, false, 200)]
    [InlineData(5000, 0.5, 22, null, false, 113.64)]
    [InlineData(30000000, 1, 23, null, true, 1304348)]
    [InlineData(5000, 40, 22, null, false, 5000)]
    [InlineData(5000, 1, 0, null, false, 0)]
    [InlineData(2600, 2, 23, 26.0, false, 200)]
    [InlineData(2600, 23, 23, 26.0, false, 2600)]
    [InlineData(2200, 22.5, 23, 22.0, false, 2200)]
    [InlineData(5200, 1, 23, 21.67, false, 239.96)]
    public void DeductionUsesConfiguredDays(double pay, double days, int workingDays, double? divisor, bool whole, double expected) =>
        Assert.Equal(Rules.Money((decimal)expected),
            Rules.UnpaidLeaveDeduction((decimal)pay, (decimal)days, workingDays, (decimal?)divisor, whole));

    [Fact]
    public async Task CompanyRateCanIncludeAllowances()
    {
        await using var db = Database();
        var service = new PayrollService(db);
        var (company, employee) = await Setup(service, 2600);
        foreach (var (name, amount, taxable) in new[] { ("Phone", 260m, true), ("Meals", 520m, false) })
        {
            var component = await service.Save(company, new PayComponent { Name = name, Kind = ComponentKind.Earning, Amount = amount, Taxable = taxable });
            await service.Assign(company, new(employee, component.Id, new(2026, 1, 1)));
        }
        var leave = await Request(service, company, employee, false, new(2026, 12, 21), new(2026, 12, 21));
        await service.DecideLeave(company, leave.Id, new(true, null));

        await service.SetUnpaidLeaveRate(company, new(26, false));
        var baseOnly = await service.Calculate(company, December);
        Assert.Equal(3380m - 100m, baseOnly.TotalGross);
        await service.CancelRun(company, baseOnly.Id, "Rate changed");

        await service.SetUnpaidLeaveRate(company, new(26, true));
        var withAllowances = await service.Calculate(company, December);
        Assert.Equal(3380m - 130m, withAllowances.TotalGross);
        // Taxable wages of 2,860 fall by 110. The other 20 comes from the untaxed allowance.
        Assert.Equal(275m, (await db.PayLines.SingleAsync(x => x.PayRunId == withAllowances.Id)).Tax);
        Assert.Equal(3280m, baseOnly.TotalGross);
    }

    [Fact]
    public async Task DepartmentRateWinsOverCountryRateWhichWinsOverCompanyRate()
    {
        await using var db = Database();
        await DemoData.SeedAsync(db, Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance);
        var service = new PayrollService(db);
        var company = (await db.Tenants.SingleAsync()).Id;
        // Numbers 4 (Engineering) and 5 (Design) are paid in Vietnam, 1 (Operations) and 2 (Design) in the US.
        var people = await db.Employees.ToDictionaryAsync(x => x.Id, x => x.Number);
        var type = await service.CreateLeaveType(company, new("Unpaid", false, 0, 30));
        foreach (var id in people.Where(x => x.Value is 1 or 2 or 4 or 5).Select(x => x.Key))
        {
            await service.CreditLeave(company, new(id, type.Id, 5, "Opening"));
            var leave = await service.RequestLeave(company, new(id, type.Id, new(2026, 11, 2), new(2026, 11, 2), false, null));
            await service.DecideLeave(company, leave.Id, new(true, null));
        }
        await service.SetUnpaidLeaveRate(company, new(20, false));
        await service.SetUnpaidLeaveException(company, new(null, "vn", 26, false));
        var design = await service.SetUnpaidLeaveException(company, new(" design ", null, 25, true));
        Assert.Equal("Design", design.Department);

        async Task<Dictionary<int, decimal>> Deductions(string country)
        {
            var run = await service.Calculate(company, new(new(2026, 11, 1), new(2026, 11, 30), new(2026, 11, 30), country));
            var lines = await db.PayLines.Where(x => x.PayRunId == run.Id).ToListAsync();
            await service.CancelRun(company, run.Id, "Test");
            return lines.ToDictionary(x => people[x.EmployeeId], x => System.Text.Json.JsonDocument.Parse(x.ComponentsJson!).RootElement
                .EnumerateArray().Where(c => c.GetProperty("Name").GetString()!.StartsWith("Unpaid leave")).Sum(c => c.GetProperty("Amount").GetDecimal()));
        }
        var us = await Deductions("US");
        Assert.Equal(-260m, us[1]);
        Assert.Equal(-318m, us[2]);
        Assert.Equal(0m, us[3]);
        var vietnam = await Deductions("VN");
        Assert.Equal(-1153846m, vietnam[4]);
        Assert.Equal(-1860000m, vietnam[5]);

        // Saving again replaces the rate. Removing it falls back to the country.
        Assert.Equal(design.Id, (await service.SetUnpaidLeaveException(company, new("DESIGN", null, null, false))).Id);
        Assert.Equal(-2142857m, (await Deductions("VN"))[5]);
        await service.RemoveUnpaidLeaveException(company, design.Id);
        Assert.Equal(-1730769m, (await Deductions("VN"))[5]);
        Assert.Equal(-390m, (await Deductions("US"))[2]);
    }

    [Theory]
    [InlineData(null, null, 26)]
    [InlineData("Operations", "US", 26)]
    [InlineData("Operatons", null, 26)]
    [InlineData(null, "FR", 26)]
    [InlineData("Operations", null, 32)]
    public async Task InvalidDepartmentOrCountryRatesAreRejected(string? department, string? country, double days)
    {
        await using var db = Database();
        var service = new PayrollService(db);
        var (company, _) = await Setup(service, 2600);
        await Assert.ThrowsAsync<RuleViolation>(() => service.SetUnpaidLeaveException(company, new(department, country, (decimal)days, false)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(32)]
    [InlineData(21.675)]
    public async Task InvalidDayCountsAreRejected(double days)
    {
        await using var db = Database();
        var service = new PayrollService(db);
        var (company, _) = await Setup(service, 2600);
        await Assert.ThrowsAsync<RuleViolation>(() => service.SetUnpaidLeaveRate(company, new((decimal)days, false)));
    }

    [Fact]
    public async Task ApprovedUnpaidLeaveReducesGrossTaxAndNet()
    {
        await using var db = Database();
        var service = new PayrollService(db);
        var (company, employee) = await Setup(service, 2200);
        await service.Save(company, new Holiday { Name = "Holiday", Date = new(2026, 12, 25) });
        var leave = await Request(service, company, employee, false, new(2026, 12, 24), new(2026, 12, 28));
        await Assert.ThrowsAsync<RuleViolation>(() => service.Calculate(company, December));
        await service.DecideLeave(company, leave.Id, new(true, null));
        var run = await service.Calculate(company, December);
        var line = await db.PayLines.SingleAsync();
        Assert.Equal(2000m, run.TotalGross);
        Assert.Equal(200m, line.Tax);
        Assert.Equal(1800m, line.Net);
        Assert.Equal(line.Gross, line.BaseAmount + line.Earnings);
        Assert.Contains("Unpaid leave (2 days)", line.ComponentsJson);
    }

    [Fact]
    public async Task PaidLeaveDoesNotReducePay()
    {
        await using var db = Database();
        var service = new PayrollService(db);
        var (company, employee) = await Setup(service, 2300);
        var leave = await Request(service, company, employee, true, new(2026, 12, 21), new(2026, 12, 22));
        await service.DecideLeave(company, leave.Id, new(true, null));
        Assert.Equal(2300m, (await service.Calculate(company, December)).TotalGross);
    }

    [Fact]
    public async Task LeaveSpanningPeriodsIsSplit()
    {
        await using var db = Database();
        var service = new PayrollService(db);
        var (company, employee) = await Setup(service, 2300);
        var leave = await Request(service, company, employee, false, new(2026, 12, 31), new(2027, 1, 4));
        await service.DecideLeave(company, leave.Id, new(true, null));
        Assert.Equal(2200m, (await service.Calculate(company, December)).TotalGross);
        // January 2027 has 21 working days, and the leave covers 1 and 4 January.
        Assert.Equal(2080.95m, (await service.Calculate(company,
            new(new(2027, 1, 1), new(2027, 1, 31), new(2027, 1, 31)))).TotalGross);
    }

    [Fact]
    public async Task CountryRunsReduceTaxableWages()
    {
        await using var db = Database();
        await DemoData.SeedAsync(db, Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance);
        var service = new PayrollService(db);
        var company = (await db.Tenants.SingleAsync()).Id;
        foreach (var number in new[] { 1, 4 })
        {
            var employee = await db.Employees.SingleAsync(x => x.Number == number);
            var leave = await Request(service, company, employee.Id, false, new(2026, 11, 2), new(2026, 11, 2));
            await service.DecideLeave(company, leave.Id, new(true, null));
        }
        var dates = new RunInput(new(2026, 11, 1), new(2026, 11, 30), new(2026, 11, 30), "US");
        // The demo policies gross up tax, so net pay falls by exactly the daily rate for the US employee.
        Assert.Equal(24450m - 247.62m, (await service.Calculate(company, dates)).TotalNet);
        var vietnam = await service.Calculate(company, dates with { PayrollCountry = "VN" });
        Assert.Equal(96965000m - 1428571m, vietnam.TotalNet);
    }
}
