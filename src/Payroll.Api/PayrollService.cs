using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using static Payroll.Api.Rules;

namespace Payroll.Api;

public sealed class LeaveBalanceException(Guid employeeId, Guid leaveTypeId, string employeeName,
    string leaveTypeName, decimal requested, decimal balance, decimal pending)
    : Exception(FormattableString.Invariant(
        $"{employeeName} needs {requested:0.##} days of {leaveTypeName}, but has {Math.Max(0, balance - pending):0.##} available. The balance is {balance:0.##} days, with {pending:0.##} reserved by pending requests. Add {Math.Max(0, requested - Math.Max(0, balance - pending)):0.##} days or reduce the request."))
{
    public Guid EmployeeId { get; } = employeeId;
    public Guid LeaveTypeId { get; } = leaveTypeId;
    public string EmployeeName { get; } = employeeName;
    public string LeaveTypeName { get; } = leaveTypeName;
    public decimal RequestedDays { get; } = requested;
    public decimal BalanceDays { get; } = balance;
    public decimal PendingDays { get; } = pending;
    public decimal AvailableDays { get; } = Math.Max(0, balance - pending);
    public decimal ShortfallDays { get; } = Math.Max(0, requested - Math.Max(0, balance - pending));
}

public sealed partial class PayrollService(PayrollDb db)
{
    public async Task<Tenant> Company(Guid id) =>
        await db.Tenants.FindAsync(id) ?? throw new RuleViolation("Company not found.");

    public async Task<T> Find<T>(Guid tenant, Guid id) where T : CompanyRecord =>
        await db.ForCompany<T>(tenant).SingleOrDefaultAsync(x => x.Id == id)
        ?? throw new RuleViolation($"{typeof(T).Name} not found.");

    public async Task<T> Save<T>(Guid tenant, T item) where T : CompanyRecord
    {
        await Company(tenant);
        item.TenantId = tenant;
        db.Set<T>().Add(item);
        await db.SaveChangesAsync();
        return item;
    }

    public async Task<Tenant> CreateCompany(TenantInput input)
    {
        var company = new Tenant
        {
            Name = Required(input.Name, "Name"),
            Slug = Required(input.Slug, "Slug").ToLowerInvariant(),
            Country = Required(input.Country, "Country"),
            Currency = Required(input.Currency, "Currency").ToUpperInvariant()
        };
        if (company.Currency.Length != 3) throw new RuleViolation("Currency must be a three-letter code.");
        db.Tenants.Add(company);
        await db.SaveChangesAsync();
        return company;
    }

    public async Task<Tenant> SetUnpaidLeaveRate(Guid tenant, UnpaidLeaveRateInput input)
    {
        var company = await Company(tenant);
        company.UnpaidLeaveDayDivisor = LeaveDayDivisor(input.DayDivisor);
        company.UnpaidLeaveIncludesAllowances = input.IncludeAllowances;
        await db.SaveChangesAsync();
        return company;
    }

    private static decimal? LeaveDayDivisor(decimal? days) => days is null || (days is >= 1 and <= 31 && Money(days.Value) == days) ? days
        : throw new RuleViolation("Days per month must be between 1 and 31, with up to two decimal places.");

    // Adds the rate for a department or country, or replaces the one it already has.
    public async Task<UnpaidLeaveException> SetUnpaidLeaveException(Guid tenant, UnpaidLeaveExceptionInput input)
    {
        await Company(tenant);
        var department = (input.Department ?? "").Trim();
        var country = CountryCode(input.Country) ?? "";
        if ((department == "") == (country == "")) throw new RuleViolation("Choose either a department or a country.");
        var divisor = LeaveDayDivisor(input.DayDivisor);
        var item = (await db.ForCompany<UnpaidLeaveException>(tenant).ToListAsync())
            .SingleOrDefault(x => x.Country == country && SameDepartment(x.Department, department));
        if (item is null)
        {
            // Departments are typed on employee records, so a name nobody has would never apply.
            if (department != "")
                department = (await db.ForCompany<Employee>(tenant).Select(x => x.Department).Distinct().ToListAsync())
                    .FirstOrDefault(x => SameDepartment(x, department)) ?? throw new RuleViolation("No employee is in this department.");
            item = new UnpaidLeaveException { TenantId = tenant, Department = department, Country = country };
            db.UnpaidLeaveExceptions.Add(item);
        }
        item.DayDivisor = divisor;
        item.IncludesAllowances = input.IncludeAllowances;
        await db.SaveChangesAsync();
        return item;
    }

    public async Task<UnpaidLeaveException> RemoveUnpaidLeaveException(Guid tenant, Guid id)
    {
        var item = await Find<UnpaidLeaveException>(tenant, id);
        db.UnpaidLeaveExceptions.Remove(item);
        await db.SaveChangesAsync();
        return item;
    }

    private static bool SameDepartment(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    public async Task<Employee> Employee(Guid tenant, EmployeeInput input, Guid? id = null)
    {
        await Company(tenant);
        if (input.Number < 1) throw new RuleViolation("Employee number must be positive.");
        if (input.ManagerId is Guid manager)
        {
            if (manager == id) throw new RuleViolation("An employee cannot manage themselves.");
            await Find<Employee>(tenant, manager);
        }
        var item = id is Guid key ? await Find<Employee>(tenant, key) : new Employee { TenantId = tenant };
        item.Number = input.Number;
        item.FullName = Required(input.FullName, "Full name");
        item.WorkEmail = Required(input.WorkEmail, "Work email").ToLowerInvariant();
        item.JobTitle = Required(input.JobTitle, "Job title");
        item.Department = Required(input.Department, "Department");
        item.StartDate = input.StartDate;
        item.ManagerId = input.ManagerId;
        if (id is null) db.Employees.Add(item);
        RecordEmployeeHistory(item, id is null ? "Created" : "Updated");
        await db.SaveChangesAsync();
        return item;
    }

    private void RecordEmployeeHistory(Employee employee, string change) =>
        db.EmployeeHistory.Add(new EmployeeHistory { TenantId = employee.TenantId, EmployeeId = employee.Id,
            Change = change, SnapshotJson = JsonSerializer.Serialize(employee) });

    public async Task<Employee> EndEmployment(Guid tenant, Guid id, DateOnly endDate)
    {
        var employee = await Find<Employee>(tenant, id);
        if (endDate < employee.StartDate) throw new RuleViolation("End date precedes start date.");
        employee.EndDate = endDate;
        RecordEmployeeHistory(employee, "End date updated");
        await db.SaveChangesAsync();
        return employee;
    }

    public async Task<LeaveBalance> AdjustLeave(Guid tenant, LeaveAdjustmentInput input)
    {
        if (input.Days == 0 || Money(input.Days) != input.Days) throw new RuleViolation("Enter a nonzero adjustment with up to two decimal places.");
        var reason = Required(input.Reason, "Reason");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await Find<Employee>(tenant, input.EmployeeId);
        var type = await Find<LeaveType>(tenant, input.LeaveTypeId);
        var balance = await db.ForCompany<LeaveBalance>(tenant).SingleOrDefaultAsync(x => x.EmployeeId == input.EmployeeId && x.LeaveTypeId == input.LeaveTypeId);
        if (balance is null) { balance = new LeaveBalance { TenantId = tenant, EmployeeId = input.EmployeeId, LeaveTypeId = input.LeaveTypeId }; db.LeaveBalances.Add(balance); }
        var pending = await db.ForCompany<LeaveRequest>(tenant).Where(x => x.EmployeeId == input.EmployeeId && x.LeaveTypeId == input.LeaveTypeId && x.Status == LeaveStatus.Pending).SumAsync(x => x.Days);
        var result = balance.Balance + input.Days;
        if (result < pending || result > type.MaximumBalance) throw new RuleViolation($"The resulting balance must be between {pending} reserved days and {type.MaximumBalance} days.");
        balance.Balance = result;
        db.LeaveLedger.Add(new LeaveLedger { TenantId = tenant, EmployeeId = input.EmployeeId, LeaveTypeId = input.LeaveTypeId, Reference = "adjustment:" + Guid.NewGuid(), Reason = reason, Delta = input.Days });
        await db.SaveChangesAsync(); await tx.CommitAsync(); return balance;
    }

    public async Task<LeaveBalance> Carryover(Guid tenant, CarryoverInput input)
    {
        if (input.Year is < 1900 or > 9998 || input.Cap < 0 || Money(input.Cap) != input.Cap) throw new RuleViolation("Enter a valid year and nonnegative cap.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await Find<Employee>(tenant, input.EmployeeId); await Find<LeaveType>(tenant, input.LeaveTypeId);
        var balance = await db.ForCompany<LeaveBalance>(tenant).SingleOrDefaultAsync(x => x.EmployeeId == input.EmployeeId && x.LeaveTypeId == input.LeaveTypeId)
            ?? throw new RuleViolation("No leave balance exists for this employee and type.");
        var reference = "carryover:" + input.Year;
        if (await db.ForCompany<LeaveLedger>(tenant).AnyAsync(x => x.EmployeeId == input.EmployeeId && x.LeaveTypeId == input.LeaveTypeId && x.Reference == reference))
            throw new RuleViolation("Carryover has already been recorded for this year.");
        var pending = await db.ForCompany<LeaveRequest>(tenant).Where(x => x.EmployeeId == input.EmployeeId && x.LeaveTypeId == input.LeaveTypeId && x.Status == LeaveStatus.Pending).SumAsync(x => x.Days);
        var retained = Math.Min(balance.Balance, input.Cap);
        if (retained < pending) throw new RuleViolation("Carryover would remove days reserved by pending requests.");
        db.LeaveLedger.Add(new LeaveLedger { TenantId = tenant, EmployeeId = input.EmployeeId, LeaveTypeId = input.LeaveTypeId,
            Reference = reference, Reason = "Year end carryover cap", Delta = retained - balance.Balance });
        balance.Balance = retained;
        await db.SaveChangesAsync(); await tx.CommitAsync(); return balance;
    }

    public async Task<LeaveType> CreateLeaveType(Guid tenant, LeaveTypeInput input) =>
        await Save(tenant, new LeaveType
        {
            Name = Required(input.Name, "Name"), Paid = input.Paid,
            MonthlyAccrual = Nonnegative(input.MonthlyAccrual, "Monthly accrual"),
            MaximumBalance = Nonnegative(input.MaximumBalance, "Maximum balance")
        });

    public async Task<LeaveBalance> Accrue(Guid tenant, Guid employee, Guid type, DateOnly month)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await Find<Employee>(tenant, employee);
        var policy = await Find<LeaveType>(tenant, type);
        var reference = $"accrual:{month:yyyy-MM}";
        var balance = await db.LeaveBalances.SingleOrDefaultAsync(x =>
            x.TenantId == tenant && x.EmployeeId == employee && x.LeaveTypeId == type);
        if (balance is null)
        {
            balance = new LeaveBalance { TenantId = tenant, EmployeeId = employee, LeaveTypeId = type };
            db.LeaveBalances.Add(balance);
        }
        if (!await db.LeaveLedger.AnyAsync(x => x.TenantId == tenant && x.EmployeeId == employee &&
            x.LeaveTypeId == type && x.Reference == reference))
        {
            var delta = Math.Max(0, Math.Min(policy.MonthlyAccrual, policy.MaximumBalance - balance.Balance));
            balance.Balance = Money(balance.Balance + delta);
            db.LeaveLedger.Add(new LeaveLedger { TenantId = tenant, EmployeeId = employee,
                LeaveTypeId = type, Reference = reference, Delta = delta });
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
        return balance;
    }

    public async Task<LeaveBalance> CreditLeave(Guid tenant, LeaveCreditInput input)
    {
        if (input.Days <= 0 || Money(input.Days) != input.Days)
            throw new RuleViolation("Enter a positive number of days with at most two decimal places.");
        var reason = Required(input.Reason, "Reason");
        if (reason.Length > 500) throw new RuleViolation("Reason must be 500 characters or fewer.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var employee = await Find<Employee>(tenant, input.EmployeeId);
        var type = await Find<LeaveType>(tenant, input.LeaveTypeId);
        var balance = await db.ForCompany<LeaveBalance>(tenant).SingleOrDefaultAsync(x =>
            x.EmployeeId == employee.Id && x.LeaveTypeId == type.Id);
        if (balance is null)
        {
            balance = new LeaveBalance { TenantId = tenant, EmployeeId = employee.Id, LeaveTypeId = type.Id };
            db.LeaveBalances.Add(balance);
        }
        var room = Math.Max(0, type.MaximumBalance - balance.Balance);
        if (input.Days > room)
            throw new RuleViolation(FormattableString.Invariant(
                $"{employee.FullName} has {balance.Balance:0.##} days of {type.Name}. The maximum is {type.MaximumBalance:0.##}, so you can add up to {room:0.##} days."));
        balance.Balance = Money(balance.Balance + input.Days);
        db.LeaveLedger.Add(new LeaveLedger { TenantId = tenant, EmployeeId = employee.Id, LeaveTypeId = type.Id,
            Reference = "credit:" + Guid.NewGuid(), Reason = reason, Delta = input.Days });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return balance;
    }

    public async Task<LeaveRequest> RequestLeave(Guid tenant, LeaveInput input)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var employee = await Find<Employee>(tenant, input.EmployeeId);
        if (!employee.Active) throw new RuleViolation("Employee is inactive.");
        if (input.StartDate < employee.StartDate || (employee.EndDate is DateOnly end && input.EndDate > end))
            throw new RuleViolation("Leave must fall within the employment period.");
        await Find<LeaveType>(tenant, input.LeaveTypeId);
        var holidays = (await db.ForCompany<Holiday>(tenant).Where(x => x.Date >= input.StartDate &&
            x.Date <= input.EndDate).Select(x => x.Date).ToListAsync()).ToHashSet();
        var days = WorkingDays(input.StartDate, input.EndDate, holidays);
        if (days == 0 || (input.HalfDay && input.StartDate != input.EndDate))
            throw new RuleViolation("Select working days. A half day must use a single date.");
        decimal amount = input.HalfDay ? 0.5m : days;
        var overlap = await db.ForCompany<LeaveRequest>(tenant).FirstOrDefaultAsync(x => x.EmployeeId == input.EmployeeId &&
            (x.Status == LeaveStatus.Pending || x.Status == LeaveStatus.Approved) &&
            x.StartDate <= input.EndDate && x.EndDate >= input.StartDate);
        if (overlap is not null)
            throw new RuleViolation($"{employee.FullName} already has a {overlap.Status.ToString().ToLowerInvariant()} leave request from {overlap.StartDate:yyyy-MM-dd} to {overlap.EndDate:yyyy-MM-dd}. Choose different dates.");
        await CheckBalance(tenant, input.EmployeeId, input.LeaveTypeId, amount, null);
        var item = new LeaveRequest { TenantId = tenant, EmployeeId = input.EmployeeId,
            LeaveTypeId = input.LeaveTypeId, StartDate = input.StartDate, EndDate = input.EndDate,
            HalfDay = input.HalfDay, Days = amount, Reason = input.Reason };
        db.LeaveRequests.Add(item);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return item;
    }

    private async Task CheckBalance(Guid tenant, Guid employee, Guid type, decimal days, Guid? exclude)
    {
        var balance = await db.ForCompany<LeaveBalance>(tenant).Where(x => x.EmployeeId == employee &&
            x.LeaveTypeId == type).Select(x => x.Balance).SingleOrDefaultAsync();
        var pending = await db.ForCompany<LeaveRequest>(tenant).Where(x => x.EmployeeId == employee &&
            x.LeaveTypeId == type && x.Status == LeaveStatus.Pending && x.Id != exclude)
            .SumAsync(x => x.Days);
        if (balance - pending < days)
        {
            var person = await Find<Employee>(tenant, employee);
            var leaveType = await Find<LeaveType>(tenant, type);
            throw new LeaveBalanceException(employee, type, person.FullName, leaveType.Name, days, balance, pending);
        }
    }

    public async Task<LeaveRequest> DecideLeave(Guid tenant, Guid id, DecisionInput input)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var item = await Find<LeaveRequest>(tenant, id);
        if (item.Status != LeaveStatus.Pending) throw new RuleViolation("Only pending requests can be decided.");
        if (input.Approve)
        {
            await CheckBalance(tenant, item.EmployeeId, item.LeaveTypeId, item.Days, item.Id);
            var balance = await db.ForCompany<LeaveBalance>(tenant).SingleAsync(x =>
                x.EmployeeId == item.EmployeeId && x.LeaveTypeId == item.LeaveTypeId);
            balance.Balance -= item.Days;
            db.LeaveLedger.Add(new LeaveLedger { TenantId = tenant, EmployeeId = item.EmployeeId,
                LeaveTypeId = item.LeaveTypeId, Reference = $"request:{id}", Delta = -item.Days });
        }
        item.Status = input.Approve ? LeaveStatus.Approved : LeaveStatus.Rejected;
        item.DecisionComment = input.Comment;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return item;
    }
}
