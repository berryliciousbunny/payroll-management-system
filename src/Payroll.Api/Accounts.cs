namespace Payroll.Api;

// Employee sees only their own records. Employer runs payroll, leave and invoicing.
// Admin also manages sign-in access, tax rules and leave policies.
public enum CompanyRole { Employee = 0, Employer = 1, Admin = 2 }

public sealed class UserAccount : Record
{
    public string Email { get; set; } = "";
    public string FullName { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    // System administrators create companies and act as Admin in every company.
    public bool SystemAdmin { get; set; }
    public bool MustChangePassword { get; set; }
    public int FailedSignIns { get; set; }
    public DateTimeOffset? LockedUntil { get; set; }
    public DateTimeOffset? LastSignInAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class CompanyAccess : CompanyRecord
{
    public Guid UserId { get; set; }
    public CompanyRole Role { get; set; }
    public Guid? EmployeeId { get; set; }
}

// Only a hash of the cookie value is stored, so a database copy cannot be used to sign in.
public sealed class UserSession : Record
{
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset LastSeenAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed record SetupInput(string Email, string FullName, string Password, string? SetupCode = null);
public sealed record SignInInput(string Email, string Password);
public sealed record PasswordInput(string CurrentPassword, string NewPassword);
public sealed record AccountInput(string Email, string FullName, CompanyRole Role, Guid? EmployeeId = null);
public sealed record AccountAccessInput(CompanyRole Role, Guid? EmployeeId = null);
