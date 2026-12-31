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
        await using var db = NewDb();
        await DemoData.SeedAsync(db, NullLogger.Instance);
        await DemoData.SeedAsync(db, NullLogger.Instance);
        var company = await db.Tenants.SingleAsync(x => x.Slug == DemoData.CountryDemoSlug);
        Assert.Equal(6, await db.Employees.CountAsync(x => x.TenantId == company.Id));
        Assert.Equal(6, await db.CountryPayrollProfiles.CountAsync(x => x.TenantId == company.Id && x.Year == 2026));
        Assert.Equal(6, await db.CountryPayrollProfiles.CountAsync(x => x.TenantId == company.Id && x.Year == 2027));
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

    private static PayrollDb NewDb() => new(new DbContextOptionsBuilder<PayrollDb>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options);

    private static async Task Remove2027(PayrollDb db)
    {
        db.RemoveRange(await db.UsTaxPolicies.Where(x => x.Year == 2027).ToListAsync());
        db.RemoveRange(await db.VietnamTaxPolicies.Where(x => x.Year == 2027).ToListAsync());
        db.RemoveRange(await db.CountryPayrollProfiles.Where(x => x.Year == 2027).ToListAsync());
        db.RemoveRange(await db.EmployeeTaxProfiles.Where(x => x.Year == 2027).ToListAsync());
        await db.SaveChangesAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DemoCalculatesJanuary2027ForNewAndExistingDatabases(bool existing)
    {
        await using var db = NewDb();
        await DemoData.SeedAsync(db, NullLogger.Instance);
        var company = await db.Tenants.SingleAsync();
        var service = new PayrollService(db);
        if (existing)
        {
            // A database seeded before 2027 settings were added, with a December run already finalised.
            await Remove2027(db);
            foreach (var country in new[] { "US", "VN" })
            {
                var december = await service.Calculate(company.Id, new(new(2026,12,1), new(2026,12,31), new(2026,12,31), country));
                december.Status = RunStatus.Finalised;
            }
            await db.SaveChangesAsync();
            await DemoData.SeedAsync(db, NullLogger.Instance);
        }
        var january = new RunInput(new(2027,1,1), new(2027,1,31), new(2027,1,31), "US");
        var us = await service.Calculate(company.Id, january);
        var vn = await service.Calculate(company.Id, january with { PayrollCountry = "VN" });
        Assert.Equal(2027, us.UsTaxYear);
        // Employer-paid taxes leave US net pay at salary plus allowance. Insurance still comes out of Vietnam pay.
        Assert.Equal(24450m, us.TotalNet);
        Assert.Equal(96965000m, vn.TotalNet);
        Assert.Equal(existing ? 4 : 2, await db.PayRuns.CountAsync());

        async Task<decimal> EmployerSocialInsurance(Guid runId) => (await db.PayLines.Where(x => x.PayRunId == runId).ToListAsync())
            .SelectMany(x => UsPayrollTax2026.Deserialize<TaxSnapshot>(x.TaxDetailJson!).Items)
            .Where(x => x.Code == "VN_SI").Sum(x => x.Employer);
        Assert.Equal(18025000m, await EmployerSocialInsurance(vn.Id));
        vn.Status = RunStatus.Finalised;
        await db.SaveChangesAsync();
        var february = await service.Calculate(company.Id, new(new(2027,2,1), new(2027,2,28), new(2027,2,28), "VN"));
        Assert.Equal(17819000m, await EmployerSocialInsurance(february.Id));
    }

    [Fact]
    public async Task Adding2027SettingsKeepsEditsAndRestartsOpeningWages()
    {
        await using var db = NewDb();
        await DemoData.SeedAsync(db, NullLogger.Instance);
        await Remove2027(db);
        var company = await db.Tenants.SingleAsync();
        var service = new PayrollService(db);
        var w4 = await db.EmployeeTaxProfiles.FirstAsync(x => x.ExtraWithholding == 50);
        w4.OpeningSocialSecurityWages = 90000;
        w4.AnnualCredits = 2000;
        await db.SaveChangesAsync();
        await service.SetUsTaxPolicy(company.Id, new(2027, false, .01m, []));
        await service.SetVietnamPolicy(company.Id, new(2026, false, [new("VN_SI", "Edited", .05m, .1m, 40000000)], new(2026,12,1)));

        await DemoData.SeedAsync(db, NullLogger.Instance);
        await DemoData.SeedAsync(db, NullLogger.Instance);

        var usPolicy = await db.UsTaxPolicies.SingleAsync(x => x.Year == 2027);
        Assert.False(usPolicy.EmployerPaysEmployeeTaxes);
        Assert.Equal(.01m, usPolicy.FutaCreditRate);
        var vnPolicy = await db.VietnamTaxPolicies.SingleAsync(x => x.Year == 2027);
        Assert.False(vnPolicy.EmployerPaysIncomeTax);
        Assert.Contains("Edited", vnPolicy.ContributionsJson);
        var next = await db.EmployeeTaxProfiles.SingleAsync(x => x.Year == 2027 && x.EmployeeId == w4.EmployeeId);
        Assert.Equal(0, next.OpeningSocialSecurityWages);
        Assert.Equal(2000, next.AnnualCredits);
        Assert.Equal(90000, w4.OpeningSocialSecurityWages);
    }
}
