using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Payroll.Api;

public sealed partial class PayrollService
{
    public async Task<byte[]> PayslipPdf(Guid tenant, Guid id)
    {
        var slip = await Find<Payslip>(tenant, id);
        var employee = await Find<Employee>(tenant, slip.EmployeeId);
        var run = await Find<PayRun>(tenant, slip.PayRunId);
        var line = await db.ForCompany<PayLine>(tenant).SingleAsync(x => x.PayRunId == run.Id && x.EmployeeId == employee.Id);
        return DocumentExports.Payslip(await Company(tenant), employee, run, line);
    }

    public async Task<object> Report(Guid tenant)
    {
        var runs = await db.ForCompany<PayRun>(tenant).Where(x => x.Status == RunStatus.Finalised).ToListAsync();
        var ids = runs.Select(x => x.Id).ToList();
        var lines = await db.ForCompany<PayLine>(tenant).Where(x => ids.Contains(x.PayRunId)).ToListAsync();
        var employees = await db.ForCompany<Employee>(tenant).ToDictionaryAsync(x => x.Id);
        var company = await Company(tenant);
        var currencies = runs.ToDictionary(x => x.Id, x => x.Currency ?? company.Currency);
        var leave = await db.ForCompany<LeaveRequest>(tenant).Where(x => x.Status == LeaveStatus.Approved).ToListAsync();
        return new {
            monthly = runs.GroupBy(x => new { x.PeriodStart.Year, x.PeriodStart.Month, Currency = currencies[x.Id] }).OrderBy(x => x.Key.Year).ThenBy(x => x.Key.Month)
                .Select(g => new { g.Key.Year, g.Key.Month, g.Key.Currency, gross = g.Sum(x => x.TotalGross), net = g.Sum(x => x.TotalNet) }),
            departments = lines.Where(x => employees.ContainsKey(x.EmployeeId)).GroupBy(x => new { Department = employees[x.EmployeeId].Department, Currency = currencies[x.PayRunId] })
                .Select(g => new { department = g.Key.Department, g.Key.Currency, gross = g.Sum(x => x.Gross), net = g.Sum(x => x.Net) }),
            leave = leave.GroupBy(x => new { x.StartDate.Year, x.StartDate.Month }).Select(g => new { g.Key.Year, g.Key.Month, days = g.Sum(x => x.Days) })
        };
    }

    public async Task<IEnumerable<string[]>> Export(Guid tenant, string kind)
    {
        string N(decimal x) => x.ToString(CultureInfo.InvariantCulture);
        var company = await Company(tenant);
        var runs = await db.ForCompany<PayRun>(tenant).ToDictionaryAsync(x => x.Id);
        return kind switch {
            "employees" => (await db.ForCompany<Employee>(tenant).OrderBy(x => x.Number).ToListAsync())
                .Select(x => new[] { x.Number.ToString(), x.FullName, x.WorkEmail, x.Department, x.JobTitle, x.StartDate.ToString("yyyy-MM-dd") })
                .Prepend(["Number","Name","Email","Department","Title","Start"]),
            "payroll" => (await db.ForCompany<PayLine>(tenant).ToListAsync()).Select(x => new[] {
                x.PayRunId.ToString(), x.EmployeeId.ToString(), N(x.Gross), N(x.Tax), N(x.Insurance), N(x.Deductions), N(x.Net),
                runs[x.PayRunId].Currency ?? company.Currency, runs[x.PayRunId].PayrollCountry ?? "", runs[x.PayRunId].Status.ToString() })
                .Prepend(["Run","Employee","Gross","Tax","Insurance","Deductions","Net","Currency","Country","Status"]),
            "invoices" => (await db.ForCompany<Invoice>(tenant).ToListAsync()).Select(x => new[] {
                x.Number, x.ClientId.ToString(), x.IssueDate.ToString("yyyy-MM-dd"), N(x.Total), N(x.AmountPaid), x.Status.ToString() })
                .Prepend(["Number","Client","Issue date","Total","Paid","Status"]),
            _ => throw new RuleViolation("Choose employees, payroll or invoices.")
        };
    }
}
