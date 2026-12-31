using System.Threading.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Payroll.Api;

public static class AccountEndpoints
{
    private const string SignInLimit = "sign-in";

    public static void AddAccounts(this IServiceCollection services)
    {
        services.AddScoped<AccountService>();
        services.AddScoped<CurrentUser>();
        services.AddSingleton<SetupCode>();
        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = 429;
            o.OnRejected = async (context, stop) => await context.HttpContext.Response.WriteAsJsonAsync(
                new { error = "Too many sign-in attempts. Wait a minute and try again." }, stop);
            o.AddPolicy(SignInLimit, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));
        });
    }

    public static void MapAccounts(this WebApplication app)
    {
        var auth = app.MapGroup("/api/auth");
        auth.MapGet("/status", async (AccountService accounts, CurrentUser current, SetupCode code) =>
        {
            var setup = !current.SignedIn && await accounts.NeedsSetup();
            return Results.Ok(new { needsSetup = setup, needsSetupCode = setup && code.Required,
                user = current.SignedIn ? View(current.Account) : null });
        }).Allow(Access.Anyone);
        auth.MapPost("/setup", async (SetupInput input, HttpContext context, AccountService accounts, SetupCode code) =>
        {
            code.Check(input.SetupCode);
            var user = await accounts.Setup(input);
            AccessControl.SetCookie(context, await accounts.StartSession(user));
            return Results.Ok(View(user));
        }).Allow(Access.Anyone).RequireRateLimiting(SignInLimit);
        auth.MapPost("/sign-in", async (SignInInput input, HttpContext context, AccountService accounts) =>
        {
            var (user, token) = await accounts.SignIn(input);
            AccessControl.SetCookie(context, token);
            return Results.Ok(View(user));
        }).Allow(Access.Anyone).RequireRateLimiting(SignInLimit);
        auth.MapPost("/sign-out", async (HttpContext context, AccountService accounts) =>
        {
            if (context.Request.Cookies.TryGetValue(AccessControl.Cookie, out var token)) await accounts.EndSession(token);
            AccessControl.ClearCookie(context);
            return Results.Ok(new { });
        }).Allow(Access.Anyone);
        auth.MapPost("/password", async (PasswordInput input, HttpContext context, AccountService accounts, CurrentUser current) =>
        {
            AccessControl.SetCookie(context, await accounts.ChangePassword(current.Account, input));
            return Results.Ok(View(current.Account));
        }).Allow(Access.PasswordChange).RequireRateLimiting(SignInLimit);

        var company = app.MapGroup("/api/companies/{tenant:guid}/accounts").Allow(Access.Admin);
        company.MapGet("", async (Guid tenant, AccountService accounts) => Results.Ok(await accounts.List(tenant)));
        company.MapPost("", async (Guid tenant, AccountInput input, AccountService accounts, CurrentUser current) =>
            Results.Ok(await accounts.Add(current.Account, tenant, input)));
        company.MapPut("/{id:guid}", async (Guid tenant, Guid id, AccountAccessInput input, AccountService accounts, CurrentUser current) =>
            Results.Ok(await accounts.Update(current.Account, tenant, id, input)));
        company.MapDelete("/{id:guid}", async (Guid tenant, Guid id, AccountService accounts, CurrentUser current) =>
            Results.Ok(await accounts.Remove(current.Account, tenant, id)));
        company.MapPost("/{id:guid}/reset-password", async (Guid tenant, Guid id, AccountService accounts, CurrentUser current) =>
            Results.Ok(await accounts.ResetPassword(current.Account, tenant, id)));
    }

    // The companies this person can open, with the role they have in each.
    public static async Task<object> Companies(PayrollDb db, CurrentUser current)
    {
        var user = current.Account;
        var access = await db.CompanyAccess.Where(x => x.UserId == user.Id).ToDictionaryAsync(x => x.TenantId);
        var ids = access.Keys.ToList();
        var companies = await db.Tenants.Where(x => user.SystemAdmin || ids.Contains(x.Id)).OrderBy(x => x.Name).ToListAsync();
        return companies.Select(x =>
        {
            var own = access.GetValueOrDefault(x.Id);
            return new { x.Id, x.Name, x.Slug, x.Country, x.Currency, x.UnpaidLeaveDayDivisor, x.UnpaidLeaveIncludesAllowances,
                role = user.SystemAdmin ? CompanyRole.Admin : own!.Role, own?.EmployeeId };
        });
    }

    // Everything the employee workspace shows, limited to one employee. Company payroll totals are left out.
    public static async Task<object> MyWorkspace(Guid tenant, PayrollDb db, CurrentUser current)
    {
        if (current.EmployeeId is not Guid id) throw new AccessDenied(404, "Your account is not linked to an employee record.");
        var slips = await db.ForCompany<Payslip>(tenant).Where(x => x.EmployeeId == id).ToListAsync();
        var runs = slips.Select(x => x.PayRunId).ToList();
        return new
        {
            employees = await db.ForCompany<Employee>(tenant).Where(x => x.Id == id).ToListAsync(),
            leaveTypes = await db.ForCompany<LeaveType>(tenant).ToListAsync(),
            holidays = await db.ForCompany<Holiday>(tenant).ToListAsync(),
            leaveBalances = await db.ForCompany<LeaveBalance>(tenant).Where(x => x.EmployeeId == id).ToListAsync(),
            leaveRequests = await db.ForCompany<LeaveRequest>(tenant).Where(x => x.EmployeeId == id).ToListAsync(),
            payslips = slips,
            payRuns = await db.ForCompany<PayRun>(tenant).Where(x => runs.Contains(x.Id))
                .Select(x => new { x.Id, x.Currency, x.PeriodStart, x.PeriodEnd, x.PayDate, x.Status }).ToListAsync()
        };
    }

    private static object View(UserAccount user) => new { user.Id, user.Email, user.FullName, user.SystemAdmin, user.MustChangePassword };
}
