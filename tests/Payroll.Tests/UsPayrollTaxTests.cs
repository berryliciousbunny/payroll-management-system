using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Payroll.Api;
using Xunit;

namespace Payroll.Tests;

public sealed class UsPayrollTaxTests
{
    [Fact]
    public void WithholdingAndWageCapChangeByTaxYear()
    {
        var profile = Profile();
        Assert.Equal(412.67m, UsPayrollTax2026.FederalMonthly(5000, profile, 2027));
        var policy = Policy(); policy.Year = 2027;
        var result = UsPayrollTax2026.Calculate(5000, profile, policy, new(190000,190000,7000,190000));
        Assert.Equal(142.60m, result.Items.Single(x => x.Code == "US_SS").Employee);
        Assert.Equal(72.50m, result.Items.Single(x => x.Code == "US_MED").Employee);
        Assert.Equal(0m, result.Items.Single(x => x.Code == "US_FUTA").Employer);
        Assert.Throws<RuleViolation>(() => UsPayrollTax2026.FederalMonthly(5000, profile, 2028));
    }

    [Theory]
    [InlineData(FilingStatus.Single, false, 5000, 41267)]
    [InlineData(FilingStatus.MarriedJointly, false, 5000, 22533)]
    [InlineData(FilingStatus.HeadOfHousehold, false, 5000, 32033)]
    [InlineData(FilingStatus.Single, true, 5000, 72039)]
    [InlineData(FilingStatus.MarriedJointly, true, 5000, 41267)]
    [InlineData(FilingStatus.HeadOfHousehold, true, 5000, 56610)]
    public void Year2027StandardSchedules(FilingStatus status, bool multiple, int wages, int expectedCents)
    {
        var p = Profile(); p.FilingStatus = status; p.MultipleJobs = multiple;
        Assert.Equal(expectedCents / 100m, UsPayrollTax2026.FederalMonthly(wages, p, 2027));
    }
    private static EmployeeTaxProfile Profile() => new() { FilingStatus = FilingStatus.Single };
    private static UsTaxPolicy Policy(bool grossUp = false) => new() { Year = 2026,
        EmployerPaysEmployeeTaxes = grossUp, FutaCreditRate = .054m };

    [Fact]
    public void MonthlyWithholdingUses2026PercentageMethod()
    {
        Assert.Equal(418.33m, UsPayrollTax2026.FederalMonthly(5000, Profile()));
        var p = Profile(); p.ExtraWithholding = 20; p.AnnualCredits = 1200;
        Assert.Equal(338.33m, UsPayrollTax2026.FederalMonthly(5000, p));
        p.FederalExempt = true;
        Assert.Equal(0, UsPayrollTax2026.FederalMonthly(5000, p));
    }

    [Fact]
    public void CapsAndAdditionalMedicareUseYearToDate()
    {
        var result = UsPayrollTax2026.Calculate(5000, Profile(), Policy(), new(183000,199000,6000,0));
        Assert.Equal(93m, result.Items.Single(x => x.Code == "US_SS").Employee);
        Assert.Equal(72.50m, result.Items.Single(x => x.Code == "US_MED").Employer);
        Assert.Equal(36m, result.Items.Single(x => x.Code == "US_ADD_MED").Employee);
        Assert.Equal(6m, result.Items.Single(x => x.Code == "US_FUTA").Employer);
    }

    [Fact]
    public void GrossUpCoversEmployeeTaxesAndIncludesTaxableSupplement()
    {
        var policy = Policy(true);
        var result = UsPayrollTax2026.Calculate(5000, Profile(), policy, new(0,0,0,0));
        Assert.True(result.GrossUp > 0);
        Assert.Equal(result.GrossUp, result.Items.Sum(x => x.Employee));
        Assert.Equal(5000 + result.GrossUp, result.MedicareWages);
    }

    [Fact]
    public void AdditionalJurisdictionRulesAndOverridesAreApplied()
    {
        var p = Profile(); p.Jurisdiction = "EX"; p.AdditionalOverridesJson = """{"ADD_LOCAL":{"EmployeeAmount":12,"EmployerAmount":null}}""";
        var policy = Policy();
        policy.AdditionalRulesJson = """[{"Code":"ADD_LOCAL","Name":"Local","Jurisdiction":"EX","EmployeeRate":0.01,"EmployerRate":0.02,"AnnualWageCap":1000}]""";
        var result = UsPayrollTax2026.Calculate(5000, p, policy, new(0,0,0,800));
        var local = result.Items.Single(x => x.Code == "ADD_LOCAL");
        Assert.Equal(12, local.Employee); Assert.Equal(4, local.Employer);
    }

    [Fact]
    public async Task FinalisedRunTracksLiabilitiesAndRecordedPayments()
    {
        await using var db = new PayrollDb(new DbContextOptionsBuilder<PayrollDb>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options);
        var service = new PayrollService(db);
        var company = await service.CreateCompany(new("Example", "example", "US", "USD"));
        var employee = await service.Employee(company.Id, new(1, "Alex Example", "alex@example.test", "Analyst", "Operations", new(2026,1,1), null));
        await service.SetCompensation(company.Id, new(employee.Id, 5000, new(2026,1,1)));
        await service.SetUsTaxPolicy(company.Id, new(2026, true, .054m, []));
        await Assert.ThrowsAsync<RuleViolation>(() => service.Calculate(company.Id, new(new(2026,1,1), new(2026,1,31), new(2026,1,31))));
        await service.SetEmployeeTaxProfile(company.Id, new(employee.Id, 2026, FilingStatus.Single, false, false,
            false, false, false, 0,0,0,0,"",0,0,0,0,null));
        var discarded = await service.Calculate(company.Id, new(new(2026,1,1), new(2026,1,31), new(2026,1,31)));
        await service.CancelRun(company.Id, discarded.Id, "Review correction");
        var run = await service.Calculate(company.Id, new(new(2026,1,1), new(2026,1,31), new(2026,1,31)));
        Assert.Equal(5000, run.TotalNet);
        await Assert.ThrowsAsync<RuleViolation>(() => service.RecordTaxRemittance(company.Id, run.Id, new("US_SS", 1, new(2026,1,31), "test")));
        await service.Approve(company.Id, run.Id); await service.Finalise(company.Id, run.Id);
        await service.RecordTaxRemittance(company.Id, run.Id, new("US_SS", 1, new(2026,2,1), "receipt"));
        await Assert.ThrowsAsync<RuleViolation>(() => service.RecordTaxRemittance(company.Id, run.Id, new("US_SS", 999999, new(2026,2,1), "receipt2")));
        await Assert.ThrowsAsync<RuleViolation>(() => service.Correct(company.Id, run.Id, new("Correction", [new(employee.Id, 1, 0, 0, 0)])));
        var next = await service.Calculate(company.Id, new(new(2026,2,1), new(2026,2,28), new(2026,2,28)));
        Assert.Equal(5000, next.TotalNet);
    }
}

