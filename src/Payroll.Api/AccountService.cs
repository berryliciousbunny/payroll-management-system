using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static Payroll.Api.Rules;

namespace Payroll.Api;

public sealed class AccessDenied(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}

public sealed class AccountService(PayrollDb db)
{
    public const int MinimumPasswordLength = 12;
    public const int AllowedFailures = 5;
    public static readonly TimeSpan LockTime = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan IdleLimit = TimeSpan.FromHours(2);
    public static readonly TimeSpan SessionLimit = TimeSpan.FromHours(12);

    private static readonly PasswordHasher<UserAccount> Hasher = new();
    // Checked when the email is unknown, so the response time does not reveal which emails have accounts.
    private static readonly string UnknownHash = Hasher.HashPassword(new(), NewToken());

    public async Task<bool> NeedsSetup() => !await db.UserAccounts.AnyAsync();

    public async Task<UserAccount> Setup(SetupInput input)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (!await NeedsSetup()) throw new AccessDenied(409, "Setup is already complete. Sign in instead.");
        var user = new UserAccount { Email = Email(input.Email), FullName = Required(input.FullName, "Full name"), SystemAdmin = true };
        SetPassword(user, input.Password);
        db.UserAccounts.Add(user);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return user;
    }

    public async Task<(UserAccount User, string Token)> SignIn(SignInInput input)
    {
        var email = (input.Email ?? "").Trim().ToLowerInvariant();
        var user = await db.UserAccounts.SingleOrDefaultAsync(x => x.Email == email);
        var check = Hasher.VerifyHashedPassword(user ?? new(), user?.PasswordHash ?? UnknownHash, input.Password ?? "");
        var now = DateTimeOffset.UtcNow;
        if (user is null || user.LockedUntil > now || check == PasswordVerificationResult.Failed)
        {
            if (user is not null && !(user.LockedUntil > now))
            {
                user.FailedSignIns++;
                if (user.FailedSignIns >= AllowedFailures)
                {
                    user.LockedUntil = now + LockTime;
                    user.FailedSignIns = 0;
                }
                await db.SaveChangesAsync();
            }
            throw new AccessDenied(401, $"The email or password is wrong, or the account is locked. After {AllowedFailures} wrong passwords an account locks for {LockTime.TotalMinutes:0} minutes.");
        }
        if (check == PasswordVerificationResult.SuccessRehashNeeded) user.PasswordHash = Hasher.HashPassword(user, input.Password!);
        user.FailedSignIns = 0;
        user.LockedUntil = null;
        user.LastSignInAt = now;
        return (user, await StartSession(user));
    }

    public async Task<string> StartSession(UserAccount user)
    {
        var oldest = DateTimeOffset.UtcNow - SessionLimit;
        db.UserSessions.RemoveRange(await db.UserSessions.Where(x => x.UserId == user.Id && x.CreatedAt < oldest).ToListAsync());
        var token = NewToken();
        db.UserSessions.Add(new UserSession { UserId = user.Id, TokenHash = Hash(token) });
        await db.SaveChangesAsync();
        return token;
    }

    public async Task<UserAccount?> FindSession(string token)
    {
        var hash = Hash(token);
        var session = await db.UserSessions.SingleOrDefaultAsync(x => x.TokenHash == hash);
        var now = DateTimeOffset.UtcNow;
        if (session is null || session.CreatedAt + SessionLimit < now || session.LastSeenAt + IdleLimit < now) return null;
        if (session.LastSeenAt.AddMinutes(1) < now)
        {
            session.LastSeenAt = now;
            // Another request can end the session at the same moment.
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateConcurrencyException) { return null; }
        }
        return await db.UserAccounts.SingleOrDefaultAsync(x => x.Id == session.UserId);
    }

    public async Task EndSession(string token)
    {
        var hash = Hash(token);
        db.UserSessions.RemoveRange(await db.UserSessions.Where(x => x.TokenHash == hash).ToListAsync());
        await db.SaveChangesAsync();
    }

    public async Task<string> ChangePassword(UserAccount user, PasswordInput input)
    {
        if (Hasher.VerifyHashedPassword(user, user.PasswordHash, input.CurrentPassword ?? "") == PasswordVerificationResult.Failed)
            throw new RuleViolation("The current password is wrong.");
        if (input.CurrentPassword == input.NewPassword) throw new RuleViolation("Choose a password you are not already using.");
        SetPassword(user, input.NewPassword);
        user.MustChangePassword = false;
        await EndSessions(user.Id);
        return await StartSession(user);
    }

    public async Task<CompanyAccess?> Access(Guid user, Guid tenant) =>
        await db.CompanyAccess.SingleOrDefaultAsync(x => x.UserId == user && x.TenantId == tenant);

    public async Task<object> List(Guid tenant)
    {
        var access = await db.ForCompany<CompanyAccess>(tenant).ToListAsync();
        var ids = access.Select(x => x.UserId).ToList();
        var users = await db.UserAccounts.Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id);
        var now = DateTimeOffset.UtcNow;
        var items = access.Select(x => (Access: x, User: users[x.UserId])).OrderBy(x => x.User.FullName).ThenBy(x => x.User.Email)
            .Select(x => new { x.User.Id, x.User.FullName, x.User.Email, x.Access.Role, x.Access.EmployeeId,
                status = x.User.LockedUntil > now ? "Locked" : x.User.MustChangePassword ? "Temporary password" : "Active",
                x.User.LastSignInAt }).ToList();
        return new { items, totalCount = items.Count };
    }

    public async Task<object> Add(UserAccount actor, Guid tenant, AccountInput input)
    {
        var email = Email(input.Email);
        var user = await db.UserAccounts.SingleOrDefaultAsync(x => x.Email == email);
        string? temporary = null;
        if (user is null)
        {
            user = new UserAccount { Email = email, FullName = Required(input.FullName, "Full name") };
            temporary = SetTemporaryPassword(user);
            db.UserAccounts.Add(user);
        }
        else
        {
            // Sharing an account between companies lets each company's password holder into the other.
            if (!await CanManage(actor, user))
                throw new RuleViolation("This email already has an account with another company. Ask a system administrator to add it.");
            if (await Access(user.Id, tenant) is not null) throw new RuleViolation("This person already has access to the company.");
        }
        var access = new CompanyAccess { TenantId = tenant, UserId = user.Id };
        await Apply(access, new(input.Role, input.EmployeeId));
        db.CompanyAccess.Add(access);
        await db.SaveChangesAsync();
        return new { user.Id, user.Email, temporaryPassword = temporary };
    }

    public async Task<object> Update(UserAccount actor, Guid tenant, Guid id, AccountAccessInput input)
    {
        var access = await FindAccess(tenant, id);
        if (id == actor.Id && input.Role != access.Role) throw new RuleViolation("You cannot change your own role. Ask another administrator.");
        await Apply(access, input);
        await db.SaveChangesAsync();
        return new { id, access.Role, access.EmployeeId };
    }

    public async Task<object> Remove(UserAccount actor, Guid tenant, Guid id)
    {
        var access = await FindAccess(tenant, id);
        if (id == actor.Id) throw new RuleViolation("You cannot remove your own access. Ask another administrator.");
        db.CompanyAccess.Remove(access);
        await db.SaveChangesAsync();
        return new { id };
    }

    public async Task<object> ResetPassword(UserAccount actor, Guid tenant, Guid id)
    {
        await FindAccess(tenant, id);
        if (id == actor.Id) throw new RuleViolation("Use Change password for your own account.");
        var user = await db.UserAccounts.SingleAsync(x => x.Id == id);
        if (!await CanManage(actor, user))
            throw new RuleViolation("This person also has access outside your companies. Ask a system administrator to reset the password.");
        return new { user.Id, user.Email, temporaryPassword = await ResetPassword(user) };
    }

    // For the reset-password command, when nobody who can reset the account is able to sign in.
    public async Task<string> ResetPassword(string email)
    {
        var key = Email(email);
        return await ResetPassword(await db.UserAccounts.SingleOrDefaultAsync(x => x.Email == key)
            ?? throw new RuleViolation("No account uses that email."));
    }

    private async Task<string> ResetPassword(UserAccount user)
    {
        var temporary = SetTemporaryPassword(user);
        user.FailedSignIns = 0;
        user.LockedUntil = null;
        await EndSessions(user.Id);
        await db.SaveChangesAsync();
        return temporary;
    }

    private async Task<CompanyAccess> FindAccess(Guid tenant, Guid user) =>
        await Access(user, tenant) ?? throw new RuleViolation("This person has no access to the company.");

    // A company administrator controls an account only while every company it can open is one they administer.
    private async Task<bool> CanManage(UserAccount actor, UserAccount user)
    {
        if (actor.SystemAdmin) return true;
        if (user.SystemAdmin) return false;
        var administered = await db.CompanyAccess.Where(x => x.UserId == actor.Id && x.Role == CompanyRole.Admin).Select(x => x.TenantId).ToListAsync();
        return !await db.CompanyAccess.AnyAsync(x => x.UserId == user.Id && !administered.Contains(x.TenantId));
    }

    private async Task Apply(CompanyAccess access, AccountAccessInput input)
    {
        if (!Enum.IsDefined(input.Role)) throw new RuleViolation("Choose a role.");
        if (input.Role == CompanyRole.Employee && input.EmployeeId is null)
            throw new RuleViolation("Choose the employee record this person can see.");
        if (input.EmployeeId is Guid employee)
        {
            if (!await db.ForCompany<Employee>(access.TenantId).AnyAsync(x => x.Id == employee)) throw new RuleViolation("Employee not found.");
            if (await db.ForCompany<CompanyAccess>(access.TenantId).AnyAsync(x => x.EmployeeId == employee && x.UserId != access.UserId))
                throw new RuleViolation("Another account is already linked to this employee.");
        }
        access.Role = input.Role;
        access.EmployeeId = input.EmployeeId;
    }

    private async Task EndSessions(Guid user) =>
        db.UserSessions.RemoveRange(await db.UserSessions.Where(x => x.UserId == user).ToListAsync());

    private static string SetTemporaryPassword(UserAccount user)
    {
        // No characters that are easily confused when read aloud or copied by hand.
        var password = string.Join('-', Enumerable.Range(0, 4).Select(_ => RandomNumberGenerator.GetString("abcdefghjkmnpqrstuvwxyz23456789", 4)));
        user.PasswordHash = Hasher.HashPassword(user, password);
        user.MustChangePassword = true;
        return password;
    }

    private static void SetPassword(UserAccount user, string? password)
    {
        password ??= "";
        if (password.Length is < MinimumPasswordLength or > 128)
            throw new RuleViolation($"Use a password of {MinimumPasswordLength} to 128 characters.");
        if (password.Distinct().Count() < 5 || password.Contains(user.Email, StringComparison.OrdinalIgnoreCase))
            throw new RuleViolation("Choose a password that is harder to guess.");
        user.PasswordHash = Hasher.HashPassword(user, password);
    }

    private static string Email(string? value)
    {
        var email = Required(value!, "Email").ToLowerInvariant();
        var at = email.IndexOf('@');
        if (email.Length > 254 || at < 1 || at == email.Length - 1 || email.Any(char.IsWhiteSpace)) throw new RuleViolation("Enter a valid email address.");
        return email;
    }

    private static string NewToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
