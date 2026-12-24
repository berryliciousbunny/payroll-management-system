using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Payroll.Api;
using Xunit;

namespace Payroll.Tests;

public sealed class CountryPayrollTests
{
    [Theory]
    [InlineData(0, 15500000, 0)]
    [InlineData(0, 25500000, 500000)]
    [InlineData(0, 45500000, 2500000)]
    [InlineData(0, 75500000, 8500000)]
    [InlineData(0, 115500000, 20500000)]
    [InlineData(1, 21700000, 0)]
    public void VietnamProgressiveBoundaries(int dependents, int wages, int tax)
    {
        Assert.Equal((decimal)tax, VietnamPayrollTax2026.IncomeTax(wages, true, dependents));
    }

    [Theory]
    [InlineData("US")]
    [InlineData("VN")]
    public async Task CountryCorrectionRecalculatesFromFrozenInputs(string country)
    {
        await using var db = new PayrollDb(new DbContextOptionsBuilder<PayrollDb>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options);
        var service = new PayrollService(db);
        var company = await service.CreateCompany(new("Example", "example", "US", "USD"));
        var employee = await service.Employee(company.Id, new(1, "Example Worker", "worker@example.test",
            "Analyst", "Ops", new(2027,1,1), null));
        bool us = country == "US";
        decimal wages = us ? 5000 : 40000000;
        await service.SetCompensation(company.Id, new(employee.Id, wages, new(2027,1,1), us ? "USD" : "VND"));
        if (us)
        {
            await service.SetUsTaxPolicy(company.Id, new(2027, true, .054m, []));
            await service.SetEmployeeTaxProfile(company.Id, new(employee.Id, 2027, FilingStatus.Single,
                false, false, false, false, false, 0,0,0,0,"",0,0,0,0,null));
        }
        else
            await service.SetVietnamPolicy(company.Id, new(2027, true,
                [new("VN_SI", "Social insurance", .08m, .175m, 50000000)]));
        await service.SetCountryProfile(company.Id, new(employee.Id, 2027, country, country, country,
            us ? "USD" : "VND", true, false, "review", true, 0, us ? 0 : wages,
            us ? [] : ["VN_SI"], true));
        var original = await service.Calculate(company.Id, new(new(2027,1,1), new(2027,1,31), new(2027,1,31), country));
        await service.Approve(company.Id, original.Id); await service.Finalise(company.Id, original.Id);
        decimal increase = us ? 1000 : 1000000;
        var input = new CountryCorrectionInput("Correct salary", new(2027,2,1),
            [new(employee.Id, increase, 0, 0, us ? null : 41000000)]);
        var correction = await service.CorrectCountryRun(company.Id, original.Id, input);
        var oldLine = await db.PayLines.SingleAsync(x => x.PayRunId == original.Id);
        var delta = await db.PayLines.SingleAsync(x => x.PayRunId == correction.Id);
        Assert.Equal(original.Id, correction.CorrectionOfId);
        Assert.Equal(delta.Gross - delta.Deductions, delta.Net);
        Assert.True(delta.Gross > increase);
        Assert.True(delta.Tax > 0);
        if (!us) Assert.Equal(80000m, delta.Insurance);
        Assert.Equal(oldLine.Gross, original.TotalGross);
        await Assert.ThrowsAsync<RuleViolation>(() => service.CorrectCountryRun(company.Id, original.Id, input));
        await Assert.ThrowsAsync<RuleViolation>(() => service.Calculate(company.Id,
            new(new(2027,2,1), new(2027,2,28), new(2027,2,28), country)));
        await service.Approve(company.Id, correction.Id); await service.Finalise(company.Id, correction.Id);
        var next = await service.Calculate(company.Id, new(new(2027,2,1), new(2027,2,28), new(2027,2,28), country));
        Assert.Equal(RunStatus.Review, next.Status);
        if (us)
        {
            var nextLine = await db.PayLines.SingleAsync(x => x.PayRunId == next.Id);
            var nextBasis = UsPayrollTax2026.Deserialize<CountryTaxBasis>(nextLine.TaxInputsJson!);
            var originalTax = UsPayrollTax2026.Deserialize<TaxSnapshot>(oldLine.TaxDetailJson!);
            var correctionTax = UsPayrollTax2026.Deserialize<TaxSnapshot>(delta.TaxDetailJson!);
            Assert.Equal(originalTax.SocialSecurityWages + correctionTax.SocialSecurityWages, nextBasis.Prior.SocialSecurity);
        }
        await Assert.ThrowsAsync<RuleViolation>(() => service.CorrectCountryRun(company.Id, original.Id, input));
    }
    [Fact]
    public void VietnamResidentAndNonresidentIncomeTax()
    {
        Assert.Equal(1950000m, VietnamPayrollTax2026.IncomeTax(40000000, true, 0));
        Assert.Equal(0m, VietnamPayrollTax2026.IncomeTax(20000000, true, 1));
        Assert.Equal(8000000m, VietnamPayrollTax2026.IncomeTax(40000000, false, 0));
    }

    [Fact]
    public void VietnamContributionsAndGrossUp()
    {
        var policy = new VietnamTaxPolicy { Year = 2026, EmployerPaysIncomeTax = true,
            ContributionsJson = UsPayrollTax2026.Serialize(new[] {
                new VietnamContributionRule("VN_SI", "Social insurance", .08m, .175m, 50000000),
                new VietnamContributionRule("VN_HI", "Health insurance", .015m, .03m, 50000000),
                new VietnamContributionRule("VN_UI", "Unemployment insurance", .01m, .01m, 100000000) }) };
        var profile = new CountryPayrollProfile { VietnamResident = true, VietnamProgressiveEligible = true, VietnamInsuranceSalary = 40000000,
            VietnamCoveredCodesJson = """["VN_SI","VN_HI","VN_UI"]""" };
        var snapshot = VietnamPayrollTax2026.Calculate(40000000, profile, policy);
        Assert.Equal(4200000m, snapshot.Items.Where(x => x.Code != "VN_PIT").Sum(x => x.Employee));
        Assert.Equal(8600000m, snapshot.Items.Sum(x => x.Employer));
        Assert.Equal(snapshot.GrossUp, snapshot.Items.Single(x => x.Code == "VN_PIT").Employee);
        Assert.Equal(40000000 + snapshot.GrossUp, snapshot.OtherWages);
    }

    [Fact]
    public async Task CountryRunsUseSeparateCurrenciesAndRequireReview()
    {
        await using var db = new PayrollDb(new DbContextOptionsBuilder<PayrollDb>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options);
        var service = new PayrollService(db);
        var company = await service.CreateCompany(new("Remote", "remote", "US", "USD"));
        var us = await service.Employee(company.Id, new(1, "US Worker", "us@example.test", "Analyst", "Ops", new(2026,1,1), null));
        var vn = await service.Employee(company.Id, new(2, "VN Worker", "vn@example.test", "Analyst", "Ops", new(2026,1,1), null));
        await service.SetCompensation(company.Id, new(us.Id, 5000, new(2026,1,1), "USD"));
        await service.SetCompensation(company.Id, new(vn.Id, 40000000, new(2026,1,1), "VND"));
        await service.SetUsTaxPolicy(company.Id, new(2026, false, .054m, []));
        await service.SetVietnamPolicy(company.Id, new(2026, false, []));
        await service.SetEmployeeTaxProfile(company.Id, new(us.Id, 2026, FilingStatus.Single, false, false,
            false, false, false, 0,0,0,0,"",0,0,0,0,null));
        await service.SetCountryProfile(company.Id, new(us.Id, 2026, "US", "US", "US", "USD", true, false, "review-us",
            false, 0, 0, []));
        var vnProfile = new CountryPayrollProfileInput(vn.Id, 2026, "VN", "VN", "VN", "VND", false, true, "",
            true, 0, 0, [], true);
        await service.SetCountryProfile(company.Id, vnProfile);
        var dates = new RunInput(new(2026,1,1), new(2026,1,31), new(2026,1,31), "VN");
        await Assert.ThrowsAsync<RuleViolation>(() => service.Calculate(company.Id, dates));
        await Assert.ThrowsAsync<RuleViolation>(() => service.Calculate(company.Id, dates with { PayrollCountry = null }));
        await service.SetCountryProfile(company.Id, vnProfile with { SingleJurisdictionConfirmed = true, CrossBorder = false, ReviewReference = "review-vn" });
        var usRun = await service.Calculate(company.Id, dates with { PayrollCountry = "US" });
        var vnRun = await service.Calculate(company.Id, dates);
        Assert.Equal("USD", usRun.Currency); Assert.Equal("VND", vnRun.Currency);
        Assert.Equal(5000, usRun.TotalGross); Assert.Equal(40000000, vnRun.TotalGross);
        Assert.Single(await db.PayLines.Where(x => x.PayRunId == usRun.Id).ToListAsync());
        Assert.Single(await db.PayLines.Where(x => x.PayRunId == vnRun.Id).ToListAsync());
        await service.Approve(company.Id, vnRun.Id); await service.Finalise(company.Id, vnRun.Id);
        await service.RecordTaxRemittance(company.Id, vnRun.Id, new("VN_PIT", 100000, new(2026,2,1), "receipt"));
        await service.SetVietnamPolicy(company.Id, new(2026, true, [], new(2026,7,1)));
        await service.SetCountryProfile(company.Id, vnProfile with { SingleJurisdictionConfirmed = true, CrossBorder = false,
            ReviewReference = "updated", VietnamDependents = 1 });
        await Assert.ThrowsAsync<RuleViolation>(() => service.SetCountryProfile(company.Id,
            vnProfile with { Country = "US", WorkCountry = "US", TaxCountry = "US", Currency = "USD" }));
        var june = await service.Calculate(company.Id, new(new(2026,6,1), new(2026,6,30), new(2026,6,30), "VN"));
        Assert.True(june.TotalNet < 40000000);
        await service.Approve(company.Id, june.Id); await service.Finalise(company.Id, june.Id);
        var july = await service.Calculate(company.Id, new(new(2026,7,1), new(2026,7,31), new(2026,7,31), "VN"));
        Assert.Equal(40000000, july.TotalNet);
        Assert.True(july.TotalGross > july.TotalNet);
    }
}

