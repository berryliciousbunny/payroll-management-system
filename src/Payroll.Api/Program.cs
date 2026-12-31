using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Payroll.Api;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("Payroll")
    ?? throw new InvalidOperationException("Set ConnectionStrings__Payroll before starting the API.");
builder.Services.AddDbContext<PayrollDb>(o => o.UseNpgsql(connection));
builder.Services.AddScoped<PayrollService>();
builder.Services.AddAccounts();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PayrollDb>();
    if (db.Database.IsRelational()) await db.Database.MigrateAsync();
    if (args is ["reset-password", var email])
    {
        try { Console.WriteLine("Temporary password: " + await scope.ServiceProvider.GetRequiredService<AccountService>().ResetPassword(email)); }
        catch (RuleViolation ex) { Console.Error.WriteLine(ex.Message); Environment.ExitCode = 1; }
        return;
    }
    if (app.Environment.IsDevelopment() && app.Configuration.GetValue("SeedDemoData", true))
        await DemoData.SeedAsync(db, app.Logger);
    var setup = scope.ServiceProvider.GetRequiredService<SetupCode>();
    if (setup.Required && await scope.ServiceProvider.GetRequiredService<AccountService>().NeedsSetup()) setup.Announce(app.Logger);
}
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.Use(async (context, next) =>
{
    try { await next(context); }
    catch (LeaveBalanceException ex)
    {
        context.Response.StatusCode = 400;
        await context.Response.WriteAsJsonAsync(new {
            error = ex.Message, code = "insufficient_leave_balance", ex.EmployeeId, ex.LeaveTypeId,
            ex.EmployeeName, ex.LeaveTypeName, ex.RequestedDays, ex.BalanceDays,
            ex.PendingDays, ex.AvailableDays, ex.ShortfallDays
        });
    }
    catch (AccessDenied ex)
    {
        context.Response.StatusCode = ex.Status;
        await context.Response.WriteAsJsonAsync(new { error = ex.Message });
    }
    catch (RuleViolation ex)
    {
        context.Response.StatusCode = 400;
        await context.Response.WriteAsJsonAsync(new { error = ex.Message });
    }
    catch (DbUpdateException)
    {
        context.Response.StatusCode = 409;
        await context.Response.WriteAsJsonAsync(new { error = "The change conflicts with existing data." });
    }
    catch (PostgresException ex) when (ex.SqlState == "40001")
    {
        context.Response.StatusCode = 409;
        await context.Response.WriteAsJsonAsync(new { error = "The data changed concurrently. Retry the operation." });
    }
    catch (JsonException)
    {
        context.Response.StatusCode = 400;
        await context.Response.WriteAsJsonAsync(new { error = "Invalid JSON data." });
    }
});

app.UseDefaultFiles();
app.UseStaticFiles();
app.Use(AccessControl.Check);
app.UseRateLimiter();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapPost("/api/companies", async (TenantInput input, PayrollService service) =>
    Results.Ok(await service.CreateCompany(input))).Allow(Access.SystemAdmin);
app.MapGet("/api/companies", async (PayrollDb db, CurrentUser current) =>
    Results.Ok(await AccountEndpoints.Companies(db, current))).Allow(Access.SignedIn);
app.MapAccounts();

// Each group states the lowest role that can use its routes.
var company = app.MapGroup("/api/companies/{tenant:guid}");
var self = company.MapGroup("").Allow(Access.Employee);
var api = company.MapGroup("").Allow(Access.Employer);
var admin = company.MapGroup("").Allow(Access.Admin);
self.MapGet("/my-workspace", async (Guid tenant, PayrollDb db, CurrentUser current) =>
    Results.Ok(await AccountEndpoints.MyWorkspace(tenant, db, current)));
MapList<Employee>(api, "/employees");
MapList<LeaveType>(api, "/leave-types");
MapList<Holiday>(api, "/holidays");
MapList<UnpaidLeaveException>(api, "/unpaid-leave-exceptions");
MapList<LeaveBalance>(api, "/leave-balances");
MapList<LeaveRequest>(api, "/leave-requests");
MapList<LeaveLedger>(api, "/leave-ledger");
MapList<PayComponent>(api, "/pay-components");
MapList<Compensation>(api, "/compensations");
MapList<EmployeeComponent>(api, "/employee-components");
MapList<TaxRule>(api, "/tax-rules");
MapList<UsTaxPolicy>(api, "/us-tax-policies");
MapList<EmployeeTaxProfile>(api, "/employee-tax-profiles");
MapList<CountryPayrollProfile>(api, "/country-payroll-profiles");
MapList<VietnamTaxPolicy>(api, "/vietnam-tax-policies");
MapList<TaxRemittance>(api, "/tax-remittances");
MapList<PayRun>(api, "/pay-runs");
MapList<PayLine>(api, "/pay-lines");
MapList<Payslip>(api, "/payslips");
MapList<Client>(api, "/clients");
MapList<Invoice>(api, "/invoices");
MapList<InvoiceLine>(api, "/invoice-lines");
MapList<Payment>(api, "/payments");

api.MapPost("/employees", async (Guid tenant, EmployeeInput input, PayrollService service) =>
    Results.Ok(await service.Employee(tenant, input)));
api.MapPut("/employees/{id:guid}", async (Guid tenant, Guid id, EmployeeInput input, PayrollService service) =>
    Results.Ok(await service.Employee(tenant, input, id)));
MapList<EmployeeHistory>(api, "/employee-history");
api.MapGet("/reports", async (Guid tenant, PayrollService service) => Results.Ok(await service.Report(tenant)));
api.MapGet("/exports/{kind}", async (Guid tenant, string kind, string? format, PayrollService service) =>
{
    var rows = await service.Export(tenant, kind);
    return format == "xlsx"
        ? Results.File(DocumentExports.Excel(rows), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", kind + ".xlsx")
        : Results.File(DocumentExports.Csv(rows), "text/csv", kind + ".csv");
});
self.MapGet("/payslips/{id:guid}/pdf", async (Guid tenant, Guid id, PayrollService service, CurrentUser current) =>
{
    current.RequireSelfOrEmployer((await service.Find<Payslip>(tenant, id)).EmployeeId);
    return Results.File(await service.PayslipPdf(tenant, id), "application/pdf", "payslip-" + id + ".pdf");
});
api.MapGet("/notifications", async (Guid tenant, PayrollDb db) =>
{
    var pending = await db.ForCompany<LeaveRequest>(tenant).Where(x => x.Status == LeaveStatus.Pending)
        .Select(x => new { id = x.Id, kind = "Leave pending", date = x.CreatedAt }).ToListAsync();
    var runs = await db.ForCompany<PayRun>(tenant).Where(x => x.Status == RunStatus.Finalised && x.FinalisedAt != null)
        .Select(x => new { id = x.Id, kind = "Payroll finalised", date = x.FinalisedAt!.Value }).ToListAsync();
    return Results.Ok(pending.Concat(runs).OrderByDescending(x => x.date));
});
api.MapPost("/employees/{id:guid}/end", async (Guid tenant, Guid id, DateOnly endDate, PayrollDb db, PayrollService service) =>
{
    return Results.Ok(await service.EndEmployment(tenant, id, endDate));
});
admin.MapPost("/leave-types", async (Guid tenant, LeaveTypeInput input, PayrollService service) =>
    Results.Ok(await service.CreateLeaveType(tenant, input)));
admin.MapPut("/unpaid-leave-rate", async (Guid tenant, UnpaidLeaveRateInput input, PayrollService service) =>
    Results.Ok(await service.SetUnpaidLeaveRate(tenant, input)));
admin.MapPut("/unpaid-leave-exceptions", async (Guid tenant, UnpaidLeaveExceptionInput input, PayrollService service) =>
    Results.Ok(await service.SetUnpaidLeaveException(tenant, input)));
admin.MapDelete("/unpaid-leave-exceptions/{id:guid}", async (Guid tenant, Guid id, PayrollService service) =>
    Results.Ok(await service.RemoveUnpaidLeaveException(tenant, id)));
admin.MapPost("/holidays", async (Guid tenant, HolidayInput input, PayrollService service) =>
    Results.Ok(await service.Save(tenant, new Holiday { Date = input.Date, Name = Rules.Required(input.Name, "Name") })));
api.MapPost("/leave-balances/{employee:guid}/{type:guid}/accrue", async
    (Guid tenant, Guid employee, Guid type, DateOnly month, PayrollService service) =>
    Results.Ok(await service.Accrue(tenant, employee, type, month)));
api.MapPost("/leave-balances/credits", async (Guid tenant, LeaveCreditInput input, PayrollService service) =>
    Results.Ok(await service.CreditLeave(tenant, input)));
api.MapPost("/leave-balances/adjustments", async (Guid tenant, LeaveAdjustmentInput input, PayrollService service) =>
    Results.Ok(await service.AdjustLeave(tenant, input)));
api.MapPost("/leave-balances/carryover", async (Guid tenant, CarryoverInput input, PayrollService service) =>
    Results.Ok(await service.Carryover(tenant, input)));
self.MapPost("/leave-requests", async (Guid tenant, LeaveInput input, PayrollService service, CurrentUser current) =>
{
    current.RequireSelfOrEmployer(input.EmployeeId);
    return Results.Ok(await service.RequestLeave(tenant, input));
});
api.MapPost("/leave-requests/{id:guid}/decision", async (Guid tenant, Guid id, DecisionInput input, PayrollService service) =>
    Results.Ok(await service.DecideLeave(tenant, id, input)));
self.MapPost("/leave-requests/{id:guid}/cancel", async (Guid tenant, Guid id, PayrollDb db, PayrollService service, CurrentUser current) =>
{
    await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
    var request = await service.Find<LeaveRequest>(tenant, id);
    current.RequireSelfOrEmployer(request.EmployeeId);
    if (request.Status != LeaveStatus.Pending) throw new RuleViolation("Only pending requests can be cancelled.");
    request.Status = LeaveStatus.Cancelled;
    await db.SaveChangesAsync();
    await tx.CommitAsync();
    return Results.Ok(request);
});
api.MapPost("/pay-components", async (Guid tenant, ComponentInput input, PayrollService service) =>
{
    if (!Enum.IsDefined(input.Kind)) throw new RuleViolation("Unknown component kind.");
    return Results.Ok(await service.Save(tenant, new PayComponent { Name = Rules.Required(input.Name, "Name"),
        Kind = input.Kind, Amount = Rules.Nonnegative(input.Amount, "Amount"), Taxable = input.Taxable,
        Currency = PayrollService.CurrencyCode(input.Currency) }));
});
api.MapPost("/compensations", async (Guid tenant, CompensationInput input, PayrollService service) =>
    Results.Ok(await service.SetCompensation(tenant, input)));
api.MapPost("/employee-components", async (Guid tenant, AssignmentInput input, PayrollService service) =>
    Results.Ok(await service.Assign(tenant, input)));
admin.MapPost("/tax-rules", async (Guid tenant, TaxInput input, PayrollService service) =>
    Results.Ok(await service.SetTax(tenant, input)));
admin.MapPost("/us-tax-policies", async (Guid tenant, UsTaxPolicyInput input, PayrollService service) =>
    Results.Ok(await service.SetUsTaxPolicy(tenant, input)));
api.MapPost("/employee-tax-profiles", async (Guid tenant, EmployeeTaxProfileInput input, PayrollService service) =>
    Results.Ok(await service.SetEmployeeTaxProfile(tenant, input)));
api.MapPost("/country-payroll-profiles", async (Guid tenant, CountryPayrollProfileInput input, PayrollService service) =>
    Results.Ok(await service.SetCountryProfile(tenant, input)));
admin.MapPost("/vietnam-tax-policies", async (Guid tenant, VietnamTaxPolicyInput input, PayrollService service) =>
    Results.Ok(await service.SetVietnamPolicy(tenant, input)));
api.MapGet("/pay-runs/{id:guid}/tax-liabilities", async (Guid tenant, Guid id, PayrollService service) =>
    Results.Ok(await service.TaxLiabilities(tenant, id)));
api.MapPost("/pay-runs/{id:guid}/tax-remittances", async (Guid tenant, Guid id, TaxRemittanceInput input, PayrollService service) =>
    Results.Ok(await service.RecordTaxRemittance(tenant, id, input)));
api.MapPost("/pay-runs", async (Guid tenant, RunInput input, PayrollService service) =>
    Results.Ok(await service.Calculate(tenant, input)));
api.MapPost("/pay-runs/{id:guid}/finalise", async (Guid tenant, Guid id, PayrollService service) =>
    Results.Ok(await service.Finalise(tenant, id)));
api.MapPost("/pay-runs/{id:guid}/approve", async (Guid tenant, Guid id, PayrollService service) =>
    Results.Ok(await service.Approve(tenant, id)));
api.MapPost("/pay-runs/{id:guid}/cancel", async (Guid tenant, Guid id, CancelRunInput input, PayrollService service) =>
    Results.Ok(await service.CancelRun(tenant, id, input.Reason)));
api.MapPost("/pay-runs/{id:guid}/corrections", async (Guid tenant, Guid id, CorrectionInput input, PayrollService service) =>
    Results.Ok(await service.Correct(tenant, id, input)));
api.MapPost("/pay-runs/{id:guid}/country-corrections", async (Guid tenant, Guid id, CountryCorrectionInput input, PayrollService service) =>
    Results.Ok(await service.CorrectCountryRun(tenant, id, input)));
api.MapPost("/clients", async (Guid tenant, ClientInput input, PayrollService service) =>
    Results.Ok(await service.Save(tenant, new Client { Name = Rules.Required(input.Name, "Name"),
        Email = Rules.Required(input.Email, "Email") })));
api.MapPost("/invoices", async (Guid tenant, InvoiceInput input, PayrollService service) =>
    Results.Ok(await service.CreateInvoice(tenant, input)));
api.MapPost("/invoices/{id:guid}/send", async (Guid tenant, Guid id, PayrollService service) =>
    Results.Ok(await service.SendInvoice(tenant, id)));
api.MapPost("/invoices/{id:guid}/payments", async (Guid tenant, Guid id, PaymentInput input, PayrollService service) =>
    Results.Ok(await service.RecordPayment(tenant, id, input)));

app.Run();

static void MapList<T>(RouteGroupBuilder group, string path) where T : CompanyRecord
{
    group.MapGet(path, async (Guid tenant, PayrollDb db, int? page, int? pageSize) =>
    {
        int size = Math.Clamp(pageSize ?? 20, 1, 100);
        int number = Math.Clamp(page ?? 1, 1, 1000000);
        var query = db.ForCompany<T>(tenant).OrderBy(x => x.Id);
        var total = await query.CountAsync();
        return Results.Ok(new { items = await query.Skip((number - 1) * size).Take(size).ToListAsync(),
            page = number, pageSize = size, totalCount = total });
    });
    group.MapGet(path + "/{id:guid}", async (Guid tenant, Guid id, PayrollDb db) =>
    {
        var item = await db.ForCompany<T>(tenant).SingleOrDefaultAsync(x => x.Id == id);
        return item is null ? Results.NotFound() : Results.Ok(item);
    });
}

public partial class Program { }
