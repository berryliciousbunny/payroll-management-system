using System.Data;
using Microsoft.EntityFrameworkCore;

namespace Payroll.Api;

public static class DemoData
{
    public const string CountryDemoSlug = "northstar-remote-demo";

    private static readonly VietnamContributionRule[] Contributions2026 =
    [
        new("VN_SI", "Social insurance", .08m, .175m, 50000000),
        new("VN_HI", "Health insurance", .015m, .03m, 50000000),
        new("VN_UI", "Unemployment insurance", .01m, .01m, 100000000)
    ];

    // SI and HI caps are 20 times the VND 2,530,000 reference level (Decree 161/2026/ND-CP).
    // The UI cap is 20 times the 2027 Region I minimum wage of VND 5,700,000 (Decree 399/2026/ND-CP).
    private static readonly VietnamContributionRule[] Contributions2027 =
    [
        Contributions2026[0] with { MonthlyWageCap = 50600000 },
        Contributions2026[1] with { MonthlyWageCap = 50600000 },
        Contributions2026[2] with { MonthlyWageCap = 114000000 }
    ];

    // The employer's accident insurance share falls from 0.5% to 0.3% on 1 February 2027 (Decree 424/2026/ND-CP).
    private const decimal EmployerSocialInsuranceFromFebruary2027 = .173m;

    public static async Task SeedAsync(PayrollDb db, ILogger logger)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var existing = await db.Tenants.SingleOrDefaultAsync(x => x.Slug == CountryDemoSlug);
        if (existing is not null)
        {
            int added = await AddMissing2027Settings(db, existing.Id);
            logger.LogInformation("Remote payroll demo already exists. Existing data was preserved and {Count} missing 2027 tax settings were added.", added);
            await transaction.CommitAsync();
            return;
        }

        // All tax settings and identities are fictional examples for testing.
        // No payroll runs are seeded so both countries are ready to calculate.
        var company = new Tenant { Name = "Northstar Remote Payroll Demo", Slug = CountryDemoSlug,
            Country = "US", Currency = "USD" };
        db.Tenants.Add(company);
        Guid tenant = company.Id;
        var start = new DateOnly(2026, 1, 1);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        (string Name, string Department, string Title, string Country, decimal Salary)[] people =
        [
            ("Alex Morgan", "Operations", "Operations Lead", "US", 5200),
            ("Jamie Chen", "Design", "Product Designer", "US", 7800),
            ("Taylor Reed", "Finance", "Accountant", "US", 11000),
            ("Nguyen Minh Anh", "Engineering", "Software Engineer", "VN", 30000000),
            ("Tran Bao Linh", "Design", "Design Lead", "VN", 45000000),
            ("Le Quang Huy", "Engineering", "Software Engineer", "VN", 28000000)
        ];
        var employees = people.Select((p, i) => new Employee
        {
            TenantId = tenant, Number = i + 1, FullName = p.Name, Department = p.Department,
            JobTitle = p.Title, WorkEmail = p.Name.ToLowerInvariant().Replace(' ', '.') + "@example.test",
            StartDate = start
        }).ToList();
        foreach (var employee in employees.Skip(1)) employee.ManagerId = employees[0].Id;
        db.Employees.AddRange(employees);

        var usPolicy = new UsTaxPolicy { TenantId = tenant, Year = 2026, EmployerPaysEmployeeTaxes = true,
            FutaCreditRate = .054m,
            AdditionalRulesJson = UsPayrollTax2026.Serialize(new[] {
                new AdditionalTaxRule("ADD_DEMO_STATE", "Illustrative demo state withholding", "DEMO", .02m, 0, null)
            }) };
        db.UsTaxPolicies.Add(usPolicy);
        db.VietnamTaxPolicies.Add(new VietnamTaxPolicy { TenantId = tenant, Year = 2026, EffectiveFrom = start,
            EmployerPaysIncomeTax = true,
            ContributionsJson = UsPayrollTax2026.Serialize(Contributions2026) });

        var usdAllowance = new PayComponent { TenantId = tenant, Name = "Demo allowance USD",
            Kind = ComponentKind.Earning, Amount = 150, Taxable = true, Currency = "USD" };
        var vndAllowance = new PayComponent { TenantId = tenant, Name = "Demo allowance VND",
            Kind = ComponentKind.Earning, Amount = 1500000, Taxable = true, Currency = "VND" };
        db.PayComponents.AddRange(usdAllowance, vndAllowance);
        var annual = new LeaveType { TenantId = tenant, Name = "Annual leave", Paid = true,
            MonthlyAccrual = 2, MaximumBalance = 25 };
        var sick = new LeaveType { TenantId = tenant, Name = "Sick leave", Paid = true,
            MonthlyAccrual = 1, MaximumBalance = 15 };
        db.LeaveTypes.AddRange(annual, sick);

        foreach (var employee in employees)
        {
            var person = people[employee.Number - 1];
            bool us = person.Country == "US";
            string currency = us ? "USD" : "VND";
            db.Compensations.Add(new Compensation { TenantId = tenant, EmployeeId = employee.Id,
                MonthlyBase = person.Salary, Currency = currency, EffectiveFrom = start });
            db.EmployeeComponents.Add(new EmployeeComponent { TenantId = tenant, EmployeeId = employee.Id,
                PayComponentId = us ? usdAllowance.Id : vndAllowance.Id, EffectiveFrom = start });
            db.CountryPayrollProfiles.Add(new CountryPayrollProfile { TenantId = tenant, EmployeeId = employee.Id,
                Year = 2026, Country = person.Country, WorkCountry = person.Country, TaxCountry = person.Country,
                Currency = currency, SingleJurisdictionConfirmed = true, CrossBorder = false,
                ReviewReference = "Fictional demo review " + employee.Number,
                VietnamResident = !us && employee.Number != 6, VietnamProgressiveEligible = !us && employee.Number != 6,
                VietnamDependents = employee.Number == 5 ? 1 : 0,
                VietnamInsuranceSalary = us ? 0 : person.Salary,
                VietnamCoveredCodesJson = UsPayrollTax2026.Serialize(us ? Array.Empty<string>() :
                    employee.Number == 6 ? new[] { "VN_SI", "VN_HI" } : new[] { "VN_SI", "VN_HI", "VN_UI" }) });
            if (us)
                db.EmployeeTaxProfiles.Add(new EmployeeTaxProfile { TenantId = tenant, EmployeeId = employee.Id,
                    Year = 2026, FilingStatus = employee.Number == 2 ? FilingStatus.MarriedJointly : FilingStatus.Single,
                    ExtraWithholding = employee.Number == 3 ? 50 : 0, Jurisdiction = employee.Number == 2 ? "DEMO" : "" });
            db.LeaveBalances.Add(new LeaveBalance { TenantId = tenant, EmployeeId = employee.Id,
                LeaveTypeId = annual.Id, Balance = 12 });
            db.LeaveBalances.Add(new LeaveBalance { TenantId = tenant, EmployeeId = employee.Id,
                LeaveTypeId = sick.Id, Balance = 5 });
            db.LeaveLedger.Add(new LeaveLedger { TenantId = tenant, EmployeeId = employee.Id,
                LeaveTypeId = annual.Id, Reference = "demo-opening-annual", Delta = 12, Reason = "Demo opening balance" });
            db.LeaveLedger.Add(new LeaveLedger { TenantId = tenant, EmployeeId = employee.Id,
                LeaveTypeId = sick.Id, Reference = "demo-opening-sick", Delta = 5, Reason = "Demo opening balance" });
        }
        var pending = today.AddDays(1);
        while (pending.DayOfWeek != DayOfWeek.Monday) pending = pending.AddDays(1);
        db.LeaveRequests.Add(new LeaveRequest { TenantId = tenant, EmployeeId = employees[1].Id,
            LeaveTypeId = annual.Id, StartDate = pending, EndDate = pending.AddDays(1), Days = 2,
            Status = LeaveStatus.Pending, Reason = "Personal leave" });
        db.Holidays.Add(new Holiday { TenantId = tenant, Name = "New Year's Day", Date = new DateOnly(2027, 1, 1) });
        var client = new Client { TenantId = tenant, Name = "Demo Client", Email = "billing@example.test" };
        db.Clients.Add(client);
        var invoice = new Invoice { TenantId = tenant, ClientId = client.Id, Number = "REMOTE-DEMO-001",
            IssueDate = today, DueDate = today.AddDays(30), Total = 2400, Status = InvoiceStatus.Sent };
        db.Invoices.Add(invoice);
        db.InvoiceLines.Add(new InvoiceLine { TenantId = tenant, InvoiceId = invoice.Id,
            Description = "Demo services", Quantity = 1, UnitPrice = 2400 });

        await db.SaveChangesAsync();
        await AddMissing2027Settings(db, tenant);
        await transaction.CommitAsync();
        logger.LogInformation("Created {Company} with US and Vietnam payroll examples.", company.Name);
    }

    // Copies the demo company's 2026 settings to 2027 where 2027 has none. Nothing already saved is changed.
    private static async Task<int> AddMissing2027Settings(PayrollDb db, Guid tenant)
    {
        var usPolicies = await db.ForCompany<UsTaxPolicy>(tenant).ToListAsync();
        if (usPolicies.Find(x => x.Year == 2026) is { } us && !usPolicies.Exists(x => x.Year == 2027))
            db.UsTaxPolicies.Add(new UsTaxPolicy { TenantId = tenant, Year = 2027,
                EmployerPaysEmployeeTaxes = us.EmployerPaysEmployeeTaxes, FutaCreditRate = us.FutaCreditRate,
                AdditionalRulesJson = us.AdditionalRulesJson });

        var vnPolicies = await db.ForCompany<VietnamTaxPolicy>(tenant).ToListAsync();
        if (vnPolicies.Where(x => x.Year == 2026).MaxBy(x => x.EffectiveFrom) is { } vn && !vnPolicies.Exists(x => x.Year == 2027))
        {
            // Only untouched demo rules move to the 2027 figures. Rules someone edited are copied as they are.
            var january = UsPayrollTax2026.Deserialize<List<VietnamContributionRule>>(vn.ContributionsJson)
                .Select(r => Array.IndexOf(Contributions2026, r) is >= 0 and var i ? Contributions2027[i] : r).ToList();
            var february = january.Select(r => r == Contributions2027[0]
                ? r with { EmployerRate = EmployerSocialInsuranceFromFebruary2027 } : r).ToList();
            AddVietnamPolicy(1, january);
            if (!february.SequenceEqual(january)) AddVietnamPolicy(2, february);

            void AddVietnamPolicy(int month, List<VietnamContributionRule> rules) =>
                db.VietnamTaxPolicies.Add(new VietnamTaxPolicy { TenantId = tenant, Year = 2027,
                    EffectiveFrom = new DateOnly(2027, month, 1), EmployerPaysIncomeTax = vn.EmployerPaysIncomeTax,
                    ContributionsJson = UsPayrollTax2026.Serialize(rules) });
        }

        var countryProfiles = await db.ForCompany<CountryPayrollProfile>(tenant).ToListAsync();
        foreach (var p in countryProfiles.Where(p => p.Year == 2026 &&
            !countryProfiles.Exists(x => x.EmployeeId == p.EmployeeId && x.Year == 2027)))
            db.CountryPayrollProfiles.Add(new CountryPayrollProfile { TenantId = tenant, EmployeeId = p.EmployeeId, Year = 2027,
                Country = p.Country, WorkCountry = p.WorkCountry, TaxCountry = p.TaxCountry, Currency = p.Currency,
                SingleJurisdictionConfirmed = p.SingleJurisdictionConfirmed, CrossBorder = p.CrossBorder,
                ReviewReference = p.ReviewReference, VietnamResident = p.VietnamResident,
                VietnamProgressiveEligible = p.VietnamProgressiveEligible, VietnamDependents = p.VietnamDependents,
                VietnamInsuranceSalary = p.VietnamInsuranceSalary, VietnamCoveredCodesJson = p.VietnamCoveredCodesJson });

        // Opening wages stay at zero because year-to-date limits restart in January.
        var taxProfiles = await db.ForCompany<EmployeeTaxProfile>(tenant).ToListAsync();
        foreach (var p in taxProfiles.Where(p => p.Year == 2026 &&
            !taxProfiles.Exists(x => x.EmployeeId == p.EmployeeId && x.Year == 2027)))
            db.EmployeeTaxProfiles.Add(new EmployeeTaxProfile { TenantId = tenant, EmployeeId = p.EmployeeId, Year = 2027,
                FilingStatus = p.FilingStatus, MultipleJobs = p.MultipleJobs, FederalExempt = p.FederalExempt,
                SocialSecurityExempt = p.SocialSecurityExempt, MedicareExempt = p.MedicareExempt, FutaExempt = p.FutaExempt,
                AnnualOtherIncome = p.AnnualOtherIncome, AnnualDeductions = p.AnnualDeductions,
                AnnualCredits = p.AnnualCredits, ExtraWithholding = p.ExtraWithholding, Jurisdiction = p.Jurisdiction,
                AdditionalOverridesJson = p.AdditionalOverridesJson });

        return await db.SaveChangesAsync();
    }
}
