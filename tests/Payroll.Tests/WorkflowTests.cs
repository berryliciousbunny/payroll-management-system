using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Payroll.Api;
using Xunit;

namespace Payroll.Tests;

public sealed class WorkflowTests
{
    private static PayrollDb Database() => new(new DbContextOptionsBuilder<PayrollDb>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options);

    [Fact]
    public async Task LeaveAccrualAndApprovalUpdateBalanceOnce()
    {
        await using var db = Database();
        var service = new PayrollService(db);
        var company = await service.CreateCompany(new("Example", "example", "US", "USD"));
        var employee = await service.Employee(company.Id,
            new(1, "Alex Example", "alex@example.test", "Analyst", "Operations", new(2026, 1, 1), null));
        var type = await service.CreateLeaveType(company.Id, new("Annual", true, 2, 20));
        await service.Accrue(company.Id, employee.Id, type.Id, new(2026, 12, 1));
        var balance = await service.Accrue(company.Id, employee.Id, type.Id, new(2026, 12, 20));
        Assert.Equal(2, balance.Balance);
        var request = await service.RequestLeave(company.Id,
            new(employee.Id, type.Id, new(2026, 12, 21), new(2026, 12, 21), false, "Annual leave"));
        await service.DecideLeave(company.Id, request.Id, new(true, null));
        Assert.Equal(LeaveStatus.Approved, request.Status);
        Assert.Equal(1, balance.Balance);
        await Assert.ThrowsAsync<RuleViolation>(() => service.DecideLeave(company.Id, request.Id, new(true, null)));
    }

    [Fact]
    public async Task PayrollCalculatesAndFinalisesPayslip()
    {
        await using var db = Database();
        var service = new PayrollService(db);
        var company = await service.CreateCompany(new("Example", "example", "US", "USD"));
        var employee = await service.Employee(company.Id,
            new(1, "Alex Example", "alex@example.test", "Analyst", "Operations", new(2026, 1, 1), null));
        await service.SetCompensation(company.Id, new(employee.Id, 5000, new(2026, 1, 1)));
        await service.SetTax(company.Id, new(new(2026, 1, 1), 0.05m,
            [new(1000, 0), new(4000, 0.1m), new(null, 0.2m)]));
        var run = await service.Calculate(company.Id, new(new(2026, 12, 1), new(2026, 12, 31), new(2027, 1, 1)));
        Assert.Equal(5000, run.TotalGross);
        Assert.Equal(4250, run.TotalNet);
        await Assert.ThrowsAsync<RuleViolation>(() => service.Finalise(company.Id, run.Id));
        await service.Approve(company.Id, run.Id);
        await service.Finalise(company.Id, run.Id);
        var slip = await db.Payslips.SingleAsync();
        Assert.Equal(4250, slip.Net);
        await Assert.ThrowsAsync<RuleViolation>(() => service.Finalise(company.Id, run.Id));
    }

    [Fact]
    public async Task InvoiceTracksPartialAndFullPayment()
    {
        await using var db = Database();
        var service = new PayrollService(db);
        var company = await service.CreateCompany(new("Example", "example", "US", "USD"));
        var client = await service.Save(company.Id, new Client { Name = "Client", Email = "client@example.test" });
        var invoice = await service.CreateInvoice(company.Id, new(client.Id, "INV-001",
            new(2026, 12, 1), new(2026, 12, 31), [new("Service", 2, 50)]));
        await service.SendInvoice(company.Id, invoice.Id);
        await service.RecordPayment(company.Id, invoice.Id, new(40));
        Assert.Equal(InvoiceStatus.PartiallyPaid, invoice.Status);
        await service.RecordPayment(company.Id, invoice.Id, new(60));
        Assert.Equal(InvoiceStatus.Paid, invoice.Status);
        Assert.Equal(100, invoice.AmountPaid);
    }
}
