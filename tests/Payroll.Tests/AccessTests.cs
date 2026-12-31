using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Payroll.Api;
using Xunit;

namespace Payroll.Tests;

// Sends real requests through the app, so routes, roles and cookies are tested together.
public sealed class AccessTests : IDisposable
{
    private const string Password = "a long test phrase";
    private readonly WebApplicationFactory<Program> app = App("Development");

    private static WebApplicationFactory<Program> App(string environment)
    {
        var name = Guid.NewGuid().ToString();
        return new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment(environment);
            host.UseSetting("ConnectionStrings:Payroll", "Host=unused");
            host.UseSetting("SetupCode", "TESTCODE");
            host.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<PayrollDb>>();
                services.RemoveAll<IDbContextOptionsConfiguration<PayrollDb>>();
                services.AddDbContext<PayrollDb>(o => o.UseInMemoryDatabase(name)
                    .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
            });
        });
    }

    public void Dispose() => app.Dispose();

    private static async Task<JsonElement> Read(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"Expected {expected}, got {response.StatusCode}: {text}");
        return JsonSerializer.Deserialize<JsonElement>(text);
    }

    private async Task<HttpClient> SignIn(string email, string password = Password)
    {
        var client = app.CreateClient();
        await Read(await client.PostAsJsonAsync("/api/auth/sign-in", new { email, password }));
        return client;
    }

    private async Task<HttpClient> SystemAdmin()
    {
        var client = app.CreateClient();
        await Read(await client.PostAsJsonAsync("/api/auth/setup", new { email = "root@example.test", fullName = "Root", password = Password }));
        return client;
    }

    private async Task<HttpClient> Person(HttpClient admin, string company, string email, string role, string? employeeId = null)
    {
        var added = await Read(await admin.PostAsJsonAsync($"{company}/accounts", new { email, fullName = email, role, employeeId }));
        var temporary = added.GetProperty("temporaryPassword").GetString()!;
        var client = await SignIn(email, temporary);
        await Read(await client.GetAsync("/api/companies"), HttpStatusCode.Forbidden);
        await Read(await client.PostAsJsonAsync("/api/auth/password", new { currentPassword = temporary, newPassword = Password }));
        return client;
    }

    private static async Task<string> Demo(HttpClient client) =>
        "/api/companies/" + (await Read(await client.GetAsync("/api/companies")))[0].GetProperty("id").GetString();

    private static async Task<string[]> Employees(HttpClient client, string company) =>
        (await Read(await client.GetAsync(company + "/employees"))).GetProperty("items").EnumerateArray().Select(x => x.GetProperty("id").GetString()!).ToArray();

    [Fact]
    public async Task EveryApiRouteStatesWhoMayUseItAndRefusesVisitors()
    {
        var client = app.CreateClient();
        await Read(await client.GetAsync("/health"));
        var routes = app.Services.GetServices<EndpointDataSource>().SelectMany(x => x.Endpoints).OfType<RouteEndpoint>()
            .Where(x => x.RoutePattern.RawText!.TrimStart('/').StartsWith("api")).ToList();
        Assert.True(routes.Count > 60);
        var open = new List<string>();
        foreach (var route in routes)
        {
            var level = route.Metadata.GetMetadata<AccessRule>()?.Level;
            Assert.True(level is not null, route.RoutePattern.RawText + " has no access rule");
            if (level == Access.Anyone) { open.Add(route.RoutePattern.RawText!); continue; }
            var path = System.Text.RegularExpressions.Regex.Replace(route.RoutePattern.RawText!, @"\{[^}]+\}", Guid.NewGuid().ToString());
            var method = route.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods[0];
            var response = await client.SendAsync(new(new(method), path));
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, method + " " + path + " returned " + response.StatusCode);
        }
        Assert.Equal(["/api/auth/setup", "/api/auth/sign-in", "/api/auth/sign-out", "/api/auth/status"], open.Order());
    }

    [Fact]
    public async Task EmployeeSeesAndChangesOnlyTheirOwnRecords()
    {
        var admin = await SystemAdmin();
        var company = await Demo(admin);
        var people = await Employees(admin, company);
        var dates = new { periodStart = "2026-11-01", periodEnd = "2026-11-30", payDate = "2026-11-30", payrollCountry = "US" };
        var run = (await Read(await admin.PostAsJsonAsync(company + "/pay-runs", dates))).GetProperty("id").GetString();
        await Read(await admin.PostAsync($"{company}/pay-runs/{run}/approve", null));
        await Read(await admin.PostAsync($"{company}/pay-runs/{run}/finalise", null));
        var slips = (await Read(await admin.GetAsync(company + "/payslips"))).GetProperty("items").EnumerateArray().ToList();
        var own = slips[0];
        var me = own.GetProperty("employeeId").GetString()!;
        var other = people.First(x => x != me);
        var type = (await Read(await admin.GetAsync(company + "/leave-types"))).GetProperty("items")[0].GetProperty("id").GetString();
        object Leave(string employeeId, string day) => new { employeeId, leaveTypeId = type, startDate = day, endDate = day, halfDay = false };
        var othersLeave = (await Read(await admin.PostAsJsonAsync(company + "/leave-requests", Leave(other, "2026-12-15")))).GetProperty("id").GetString();

        var employee = await Person(admin, company, "worker@example.test", "Employee", me);
        var workspace = await Read(await employee.GetAsync(company + "/my-workspace"));
        foreach (var (list, key) in new[] { ("employees", "id"), ("payslips", "employeeId"), ("leaveBalances", "employeeId"), ("leaveRequests", "employeeId") })
            Assert.All(workspace.GetProperty(list).EnumerateArray(), x => Assert.Equal(me, x.GetProperty(key).GetString()));
        Assert.Equal(1, workspace.GetProperty("payslips").GetArrayLength());
        Assert.False(workspace.GetProperty("payRuns")[0].TryGetProperty("totalGross", out _));

        foreach (var path in new[] { "employees", "employees/" + me, "payslips", "pay-lines", "compensations", "reports", "exports/payroll", "accounts", "notifications" })
            await Read(await employee.GetAsync($"{company}/{path}"), HttpStatusCode.Forbidden);
        Assert.Equal(HttpStatusCode.OK, (await employee.GetAsync($"{company}/payslips/{own.GetProperty("id").GetString()}/pdf")).StatusCode);
        await Read(await employee.GetAsync($"{company}/payslips/{slips[1].GetProperty("id").GetString()}/pdf"), HttpStatusCode.Forbidden);

        await Read(await employee.PostAsJsonAsync(company + "/leave-requests", Leave(other, "2026-12-16")), HttpStatusCode.Forbidden);
        await Read(await employee.PostAsync($"{company}/leave-requests/{othersLeave}/cancel", null), HttpStatusCode.Forbidden);
        var mine = (await Read(await employee.PostAsJsonAsync(company + "/leave-requests", Leave(me, "2026-12-16")))).GetProperty("id").GetString();
        await Read(await employee.PostAsJsonAsync($"{company}/leave-requests/{mine}/decision", new { approve = true }), HttpStatusCode.Forbidden);
        await Read(await employee.PostAsync($"{company}/leave-requests/{mine}/cancel", null));
    }

    [Fact]
    public async Task EmployerRunsPayrollButCannotChangeRulesAccessOrCompanies()
    {
        var admin = await SystemAdmin();
        var company = await Demo(admin);
        var employer = await Person(admin, company, "boss@example.test", "Employer");
        await Read(await employer.PostAsJsonAsync(company + "/pay-runs", new { periodStart = "2026-11-01", periodEnd = "2026-11-30", payDate = "2026-11-30", payrollCountry = "VN" }));
        await Read(await employer.PostAsJsonAsync(company + "/holidays", new { date = "2026-12-25", name = "Day off" }), HttpStatusCode.Forbidden);
        await Read(await employer.PutAsJsonAsync(company + "/unpaid-leave-rate", new { dayDivisor = 26, includeAllowances = false }), HttpStatusCode.Forbidden);
        var rate = new { country = "VN", dayDivisor = 26, includeAllowances = false };
        await Read(await employer.PutAsJsonAsync(company + "/unpaid-leave-exceptions", rate), HttpStatusCode.Forbidden);
        var saved = (await Read(await admin.PutAsJsonAsync(company + "/unpaid-leave-exceptions", rate))).GetProperty("id").GetString();
        Assert.Equal(1, (await Read(await employer.GetAsync(company + "/unpaid-leave-exceptions"))).GetProperty("totalCount").GetInt32());
        await Read(await employer.DeleteAsync($"{company}/unpaid-leave-exceptions/{saved}"), HttpStatusCode.Forbidden);
        await Read(await admin.DeleteAsync($"{company}/unpaid-leave-exceptions/{saved}"));
        await Read(await employer.PostAsJsonAsync(company + "/us-tax-policies", new { year = 2027 }), HttpStatusCode.Forbidden);
        await Read(await employer.PostAsJsonAsync(company + "/accounts", new { email = "x@example.test", fullName = "X", role = "Admin" }), HttpStatusCode.Forbidden);
        await Read(await employer.PostAsJsonAsync("/api/companies", new { name = "X", slug = "x", country = "US", currency = "USD" }), HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CompaniesStaySeparateAndAdminsCannotTakeOverOutsideAccounts()
    {
        var root = await SystemAdmin();
        var first = await Demo(root);
        var second = "/api/companies/" + (await Read(await root.PostAsJsonAsync("/api/companies",
            new { name = "Second", slug = "second", country = "VN", currency = "VND" }))).GetProperty("id").GetString();
        var admin = await Person(root, first, "admin@example.test", "Admin");
        var outsider = await Person(root, second, "outsider@example.test", "Admin");

        Assert.Equal(1, (await Read(await admin.GetAsync("/api/companies"))).GetArrayLength());
        foreach (var path in new[] { "employees", "accounts", "my-workspace", "reports" })
            await Read(await admin.GetAsync($"{second}/{path}"), HttpStatusCode.NotFound);
        await Read(await admin.PostAsJsonAsync(second + "/holidays", new { date = "2026-12-25", name = "X" }), HttpStatusCode.NotFound);

        await Read(await admin.PostAsJsonAsync(first + "/accounts", new { email = "outsider@example.test", fullName = "X", role = "Employer" }), HttpStatusCode.BadRequest);
        await Read(await root.PostAsJsonAsync(first + "/accounts", new { email = "outsider@example.test", fullName = "X", role = "Employer" }));
        var id = (await Read(await outsider.GetAsync("/api/auth/status"))).GetProperty("user").GetProperty("id").GetString();
        await Read(await admin.PostAsync($"{first}/accounts/{id}/reset-password", null), HttpStatusCode.BadRequest);

        await Read(await admin.DeleteAsync($"{first}/accounts/{id}"));
        await Read(await outsider.GetAsync(first + "/employees"), HttpStatusCode.NotFound);
        var self = (await Read(await admin.GetAsync("/api/auth/status"))).GetProperty("user").GetProperty("id").GetString();
        await Read(await admin.DeleteAsync($"{first}/accounts/{self}"), HttpStatusCode.BadRequest);
        await Read(await admin.PutAsJsonAsync($"{first}/accounts/{self}", new { role = "Employer" }), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PasswordResetAndSignOutEndSessions()
    {
        var root = await SystemAdmin();
        var company = await Demo(root);
        var employer = await Person(root, company, "boss@example.test", "Employer");
        var id = (await Read(await employer.GetAsync("/api/auth/status"))).GetProperty("user").GetProperty("id").GetString();
        var reset = await Read(await root.PostAsync($"{company}/accounts/{id}/reset-password", null));
        await Read(await employer.GetAsync(company + "/employees"), HttpStatusCode.Unauthorized);
        await Read(await app.CreateClient().PostAsJsonAsync("/api/auth/sign-in", new { email = "boss@example.test", password = Password }), HttpStatusCode.Unauthorized);
        await SignIn("boss@example.test", reset.GetProperty("temporaryPassword").GetString()!);

        await Read(await root.PostAsync("/api/auth/sign-out", null));
        await Read(await root.GetAsync("/api/companies"), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RepeatedWrongPasswordsLockTheAccount()
    {
        await SystemAdmin();
        var client = app.CreateClient();
        for (var i = 0; i < AccountService.AllowedFailures; i++)
            await Read(await client.PostAsJsonAsync("/api/auth/sign-in", new { email = "root@example.test", password = "wrong" }), HttpStatusCode.Unauthorized);
        await Read(await client.PostAsJsonAsync("/api/auth/sign-in", new { email = "root@example.test", password = Password }), HttpStatusCode.Unauthorized);
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PayrollDb>();
        (await db.UserAccounts.SingleAsync()).LockedUntil = DateTimeOffset.UtcNow.AddSeconds(-1);
        await db.SaveChangesAsync();
        await SignIn("root@example.test");
    }

    [Fact]
    public async Task IdleAndOldSessionsExpire()
    {
        var root = await SystemAdmin();
        foreach (var (created, seen) in new[] { (TimeSpan.FromHours(3), AccountService.IdleLimit), (AccountService.SessionLimit, TimeSpan.Zero) })
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<PayrollDb>();
            var session = await db.UserSessions.SingleAsync();
            session.CreatedAt = DateTimeOffset.UtcNow - created;
            session.LastSeenAt = DateTimeOffset.UtcNow - seen - TimeSpan.FromSeconds(seen > TimeSpan.Zero ? 1 : 0);
            await db.SaveChangesAsync();
            await Read(await root.GetAsync("/api/companies"), HttpStatusCode.Unauthorized);
        }
    }

    [Fact]
    public async Task SetupRunsOnceAndNeedsTheCodeOutsideDevelopment()
    {
        await SystemAdmin();
        var again = new { email = "second@example.test", fullName = "Second", password = Password };
        await Read(await app.CreateClient().PostAsJsonAsync("/api/auth/setup", again), HttpStatusCode.Conflict);

        await using var production = App("Production");
        var client = production.CreateClient();
        Assert.True((await Read(await client.GetAsync("/api/auth/status"))).GetProperty("needsSetupCode").GetBoolean());
        await Read(await client.PostAsJsonAsync("/api/auth/setup", again), HttpStatusCode.Forbidden);
        await Read(await client.PostAsJsonAsync("/api/auth/setup", new { again.email, again.fullName, password = "short", setupCode = "TESTCODE" }), HttpStatusCode.BadRequest);
        await Read(await client.PostAsJsonAsync("/api/auth/setup", new { again.email, again.fullName, again.password, setupCode = "TESTCODE" }));
    }

    [Fact]
    public async Task ChangesRequestedByOtherSitesAreRefused()
    {
        var root = await SystemAdmin();
        foreach (var site in new[] { "cross-site", "same-site" })
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/sign-out");
            request.Headers.Add("Sec-Fetch-Site", site);
            await Read(await root.SendAsync(request), HttpStatusCode.Forbidden);
        }
        await Read(await root.GetAsync("/api/companies"));
    }
}
