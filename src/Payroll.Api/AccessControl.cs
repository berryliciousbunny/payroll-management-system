using System.Security.Cryptography;
using System.Text;

namespace Payroll.Api;

// What a request needs. PasswordChange also accepts people who still have a temporary password. Company levels are checked against the company in the address.
public enum Access { Anyone, PasswordChange, SignedIn, SystemAdmin, Employee, Employer, Admin }
public sealed record AccessRule(Access Level);

public sealed class CurrentUser
{
    private UserAccount? account;
    public UserAccount Account { get => account ?? throw new AccessDenied(401, "Sign in to continue."); set => account = value; }
    public bool SignedIn => account is not null;
    public CompanyRole Role { get; set; }
    public Guid? EmployeeId { get; set; }

    // Employees act only on their own record. Employers and admins act for anyone in the company.
    public void RequireSelfOrEmployer(Guid employee)
    {
        if (Role < CompanyRole.Employer && employee != EmployeeId)
            throw new AccessDenied(403, "You can only use your own records.");
    }
}

public static class AccessControl
{
    public const string Cookie = "payroll_session";

    public static T Allow<T>(this T builder, Access level) where T : IEndpointConventionBuilder =>
        builder.WithMetadata(new AccessRule(level));

    // Every /api route must state who may use it. A route without a rule is refused.
    public static async Task Check(HttpContext context, RequestDelegate next)
    {
        if (!context.Request.Path.StartsWithSegments("/api")) { await next(context); return; }
        context.Response.Headers.CacheControl = "no-store";
        if (CrossSite(context.Request)) throw new AccessDenied(403, "Requests from other sites are not allowed.");

        var accounts = context.RequestServices.GetRequiredService<AccountService>();
        var current = context.RequestServices.GetRequiredService<CurrentUser>();
        if (context.Request.Cookies.TryGetValue(Cookie, out var token) && await accounts.FindSession(token) is { } user)
            current.Account = user;

        var level = context.GetEndpoint()?.Metadata.GetMetadata<AccessRule>()?.Level;
        if (level != Access.Anyone)
        {
            var account = current.Account;
            if (level is null) throw new AccessDenied(403, "You do not have access to this.");
            if (account.MustChangePassword && level != Access.PasswordChange)
                throw new AccessDenied(403, "Choose a new password before you continue.");
            if (level == Access.SystemAdmin && !account.SystemAdmin)
                throw new AccessDenied(403, "Only a system administrator can do this.");
            if (level >= Access.Employee) await CheckCompany(context, accounts, current, level.Value);
        }
        await next(context);
    }

    private static async Task CheckCompany(HttpContext context, AccountService accounts, CurrentUser current, Access level)
    {
        // A company the person cannot open looks the same as one that does not exist.
        var missing = new AccessDenied(404, "Company not found.");
        if (!Guid.TryParse(context.GetRouteValue("tenant") as string, out var tenant)) throw missing;
        var access = await accounts.Access(current.Account.Id, tenant);
        if (access is null && !current.Account.SystemAdmin) throw missing;
        current.Role = current.Account.SystemAdmin ? CompanyRole.Admin : access!.Role;
        current.EmployeeId = access?.EmployeeId;
        var needed = level switch { Access.Admin => CompanyRole.Admin, Access.Employer => CompanyRole.Employer, _ => CompanyRole.Employee };
        if (current.Role < needed) throw new AccessDenied(403, "Your role does not allow this.");
    }

    // The session cookie is already SameSite=Strict. This also stops other apps on the same host name.
    private static bool CrossSite(HttpRequest request)
    {
        if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method)) return false;
        var site = request.Headers["Sec-Fetch-Site"].ToString();
        return site is not ("" or "same-origin" or "none");
    }

    public static void SetCookie(HttpContext context, string token) => context.Response.Cookies.Append(Cookie, token, Options(context));
    public static void ClearCookie(HttpContext context) => context.Response.Cookies.Delete(Cookie, Options(context));
    private static CookieOptions Options(HttpContext context) => new()
        { HttpOnly = true, SameSite = SameSiteMode.Strict, Secure = context.Request.IsHttps, Path = "/" };
}

// Outside Development, the first administrator must prove they can read the server's log or settings.
public sealed class SetupCode(IConfiguration configuration, IHostEnvironment environment)
{
    private readonly string code = configuration["SetupCode"] is { Length: > 0 } set ? set
        : RandomNumberGenerator.GetString("ABCDEFGHJKMNPQRSTUVWXYZ23456789", 12);
    public bool Required { get; } = !environment.IsDevelopment();
    public void Announce(ILogger logger) => logger.LogWarning("No accounts exist yet. Open the app and use setup code {SetupCode} to create the first administrator.", code);
    public void Check(string? given)
    {
        if (Required && !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(given?.Trim() ?? ""), Encoding.UTF8.GetBytes(code)))
            throw new AccessDenied(403, "The setup code is wrong. Find it in the server log.");
    }
}
