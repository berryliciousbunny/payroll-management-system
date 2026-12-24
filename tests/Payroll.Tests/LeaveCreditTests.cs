using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Payroll.Api;
using Xunit;

namespace Payroll.Tests;

public sealed class LeaveCreditTests
{
    [Fact]
    public async Task CreditRecordsReasonAndExplainsPendingDays()
    {
        await using var db = new PayrollDb(new DbContextOptionsBuilder<PayrollDb>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options);
        var service = new PayrollService(db);
        var company = await service.CreateCompany(new("Example", "example", "US", "USD"));
        var employee = await service.Employee(company.Id,
            new(1, "Alex Example", "alex@example.test", "Analyst", "Operations", new(2026, 1, 1), null));
        var type = await service.CreateLeaveType(company.Id, new("Sick leave", true, 1, 10));
        await service.CreditLeave(company.Id, new(employee.Id, type.Id, 4, "Opening balance"));
        Assert.Equal("Opening balance", (await db.LeaveLedger.SingleAsync()).Reason);
        await service.RequestLeave(company.Id, new(employee.Id, type.Id, new(2026, 12, 21), new(2026, 12, 22), false, null));
        var error = await Assert.ThrowsAsync<LeaveBalanceException>(() => service.RequestLeave(company.Id,
            new(employee.Id, type.Id, new(2026, 12, 28), new(2026, 12, 30), false, null)));
        Assert.Equal(2, error.AvailableDays);
        Assert.Equal(2, error.PendingDays);
        Assert.Equal(1, error.ShortfallDays);
        Assert.Contains("Sick leave", error.Message);
        await Assert.ThrowsAsync<RuleViolation>(() => service.CreditLeave(company.Id, new(employee.Id, type.Id, 7, "Extra")));
    }
}
