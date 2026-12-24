using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Payroll.Api;
using Xunit;

namespace Payroll.Tests;

public sealed class PayrollWorkflowTests
{
    [Fact]
    public async Task CorrectionPreservesOriginalAndProducesPdf()
    {
        await using var db = new PayrollDb(new DbContextOptionsBuilder<PayrollDb>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options);
        var service = new PayrollService(db);
        var company = await service.CreateCompany(new("Example", "example", "US", "USD"));
        var employee = await service.Employee(company.Id, new(1, "Alex Example", "alex@example.test", "Analyst", "Operations", new(2026, 1, 1), null));
        await service.SetCompensation(company.Id, new(employee.Id, 5000, new(2026, 1, 1)));
        await service.SetTax(company.Id, new(new(2026, 1, 1), 0, [new(null, 0.1m)]));
        var run = await service.Calculate(company.Id, new(new(2026, 2, 1), new(2026, 2, 28), new(2026, 3, 1)));
        await service.Approve(company.Id, run.Id);
        await service.Finalise(company.Id, run.Id);
        var correction = await service.Correct(company.Id, run.Id, new("Missing allowance", [new(employee.Id, 100, 10, 0, 0)]));
        Assert.Equal(90, correction.TotalNet);
        Assert.Equal(4500, run.TotalNet);
        await service.Approve(company.Id, correction.Id);
        await service.Finalise(company.Id, correction.Id);
        var slip = await db.Payslips.SingleAsync(x => x.PayRunId == correction.Id);
        var pdf = await service.PayslipPdf(company.Id, slip.Id);
        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString(pdf));
        Assert.Equal(2, await db.Payslips.CountAsync());
    }

    [Fact]
    public async Task CarryoverRetainsCapOnlyOnce()
    {
        await using var db = new PayrollDb(new DbContextOptionsBuilder<PayrollDb>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options);
        var service = new PayrollService(db);
        var company = await service.CreateCompany(new("Example", "example", "US", "USD"));
        var employee = await service.Employee(company.Id, new(1, "Alex Example", "alex@example.test", "Analyst", "Operations", new(2026, 1, 1), null));
        var type = await service.CreateLeaveType(company.Id, new("Annual", true, 2, 20));
        await service.CreditLeave(company.Id, new(employee.Id, type.Id, 12, "Opening"));
        var balance = await service.Carryover(company.Id, new(employee.Id, type.Id, 2026, 5));
        Assert.Equal(5, balance.Balance);
        await Assert.ThrowsAsync<RuleViolation>(() => service.Carryover(company.Id, new(employee.Id, type.Id, 2026, 5)));
    }
}
