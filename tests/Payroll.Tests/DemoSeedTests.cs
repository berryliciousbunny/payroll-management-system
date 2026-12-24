using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Payroll.Api;
using Xunit;

namespace Payroll.Tests;

public sealed class DemoSeedTests
{
    [Fact]
    public async Task RemoteDemoIsIdempotentAndCalculatesBothCountries()
    {
        await using var db = new PayrollDb(new DbContextOptionsBuilder<PayrollDb>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options);
        await DemoData.SeedAsync(db, NullLogger.Instance);
        await DemoData.SeedAsync(db, NullLogger.Instance);
        var company = await db.Tenants.SingleAsync(x => x.Slug == DemoData.CountryDemoSlug);
        Assert.Equal(6, await db.Employees.CountAsync(x => x.TenantId == company.Id));
        Assert.Equal(6, await db.CountryPayrollProfiles.CountAsync(x => x.TenantId == company.Id));
        Assert.Empty(await db.PayRuns.ToListAsync());
        var service = new PayrollService(db);
        var dates = new RunInput(new(2026,12,1), new(2026,12,31), new(2026,12,31), "US");
        var us = await service.Calculate(company.Id, dates);
        var vn = await service.Calculate(company.Id, dates with { PayrollCountry = "VN" });
        Assert.Equal("USD", us.Currency);
        Assert.Equal("VND", vn.Currency);
        Assert.Equal(24450m, us.TotalNet);
        Assert.Equal(96965000m, vn.TotalNet);
        Assert.Equal(3, await db.PayLines.CountAsync(x => x.PayRunId == us.Id));
        Assert.Equal(3, await db.PayLines.CountAsync(x => x.PayRunId == vn.Id));
        await DemoData.SeedAsync(db, NullLogger.Instance);
        Assert.Equal(2, await db.PayRuns.CountAsync());
    }
}
