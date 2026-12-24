using System.Data;
using Microsoft.EntityFrameworkCore;

namespace Payroll.Api;

public static class DemoData
{
    public const string CountryDemoSlug = "northstar-remote-demo";

    public static async Task SeedAsync(PayrollDb db, ILogger logger)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await db.Tenants.AnyAsync(x => x.Slug == CountryDemoSlug))
        {
            logger.LogInformation("Remote payroll demo already exists. Existing data was preserved.");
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
            ContributionsJson = UsPayrollTax2026.Serialize(new[] {
                new VietnamContributionRule("VN_SI", "Social insurance", .08m, .175m, 50000000),
                new VietnamContributionRule("VN_HI", "Health insurance", .015m, .03m, 50000000),
                new VietnamContributionRule("VN_UI", "Unemployment insurance", .01m, .01m, 100000000)
            }) });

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
        await transaction.CommitAsync();
        logger.LogInformation("Created {Company} with US and Vietnam payroll examples.", company.Name);
    }
}
