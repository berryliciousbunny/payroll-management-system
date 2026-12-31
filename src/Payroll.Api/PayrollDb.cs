using Microsoft.EntityFrameworkCore;

namespace Payroll.Api;

public sealed class PayrollDb(DbContextOptions<PayrollDb> options) : DbContext(options)
{
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<EmployeeHistory> EmployeeHistory => Set<EmployeeHistory>();
    public DbSet<LeaveType> LeaveTypes => Set<LeaveType>();
    public DbSet<UnpaidLeaveException> UnpaidLeaveExceptions => Set<UnpaidLeaveException>();
    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<LeaveBalance> LeaveBalances => Set<LeaveBalance>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<LeaveLedger> LeaveLedger => Set<LeaveLedger>();
    public DbSet<PayComponent> PayComponents => Set<PayComponent>();
    public DbSet<Compensation> Compensations => Set<Compensation>();
    public DbSet<EmployeeComponent> EmployeeComponents => Set<EmployeeComponent>();
    public DbSet<TaxRule> TaxRules => Set<TaxRule>();
    public DbSet<UsTaxPolicy> UsTaxPolicies => Set<UsTaxPolicy>();
    public DbSet<EmployeeTaxProfile> EmployeeTaxProfiles => Set<EmployeeTaxProfile>();
    public DbSet<TaxRemittance> TaxRemittances => Set<TaxRemittance>();
    public DbSet<CountryPayrollProfile> CountryPayrollProfiles => Set<CountryPayrollProfile>();
    public DbSet<VietnamTaxPolicy> VietnamTaxPolicies => Set<VietnamTaxPolicy>();
    public DbSet<PayRun> PayRuns => Set<PayRun>();
    public DbSet<PayLine> PayLines => Set<PayLine>();
    public DbSet<Payslip> Payslips => Set<Payslip>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<CompanyAccess> CompanyAccess => Set<CompanyAccess>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        Type[] records = [typeof(Employee), typeof(EmployeeHistory), typeof(LeaveType), typeof(Holiday),
            typeof(LeaveBalance), typeof(LeaveRequest), typeof(LeaveLedger),
            typeof(PayComponent), typeof(Compensation), typeof(EmployeeComponent),
            typeof(TaxRule), typeof(PayRun), typeof(PayLine), typeof(Payslip),
            typeof(Client), typeof(Invoice), typeof(InvoiceLine), typeof(Payment),
            typeof(UsTaxPolicy), typeof(EmployeeTaxProfile), typeof(TaxRemittance),
            typeof(CountryPayrollProfile), typeof(VietnamTaxPolicy), typeof(CompanyAccess),
            typeof(UnpaidLeaveException)];
        foreach (var type in records)
        {
            b.Entity(type).HasBaseType((Type?)null);
            b.Entity(type).HasKey("Id");
            b.Entity(type).HasIndex("TenantId");
            b.Entity(type).HasOne(typeof(Tenant)).WithMany().HasForeignKey("TenantId")
                .OnDelete(DeleteBehavior.Restrict);
        }
        b.Entity<Tenant>().HasBaseType((Type?)null);
        b.Entity<Tenant>().HasIndex(x => x.Slug).IsUnique();
        b.Entity<Tenant>().Property(x => x.UnpaidLeaveDayDivisor).HasPrecision(5, 2);
        b.Entity<UnpaidLeaveException>().Property(x => x.DayDivisor).HasPrecision(5, 2);
        b.Entity<UnpaidLeaveException>().HasIndex(x => new { x.TenantId, x.Department, x.Country }).IsUnique();
        b.Entity<UserAccount>().HasBaseType((Type?)null);
        b.Entity<UserAccount>().HasIndex(x => x.Email).IsUnique();
        b.Entity<UserSession>().HasBaseType((Type?)null);
        b.Entity<UserSession>().HasIndex(x => x.TokenHash).IsUnique();
        b.Entity<UserSession>().HasOne<UserAccount>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<CompanyAccess>().HasIndex(x => new { x.UserId, x.TenantId }).IsUnique();
        b.Entity<CompanyAccess>().HasIndex(x => new { x.TenantId, x.EmployeeId }).IsUnique();
        b.Entity<CompanyAccess>().HasOne<UserAccount>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        Link<CompanyAccess, Employee>(b, nameof(Payroll.Api.CompanyAccess.EmployeeId));
        b.Entity<Employee>().HasIndex(x => new { x.TenantId, x.Number }).IsUnique();
        b.Entity<Employee>().HasIndex(x => new { x.TenantId, x.WorkEmail }).IsUnique();
        b.Entity<Holiday>().HasIndex(x => new { x.TenantId, x.Date }).IsUnique();
        b.Entity<LeaveBalance>().HasIndex(x => new { x.TenantId, x.EmployeeId, x.LeaveTypeId }).IsUnique();
        b.Entity<LeaveLedger>().HasIndex(x => new { x.TenantId, x.EmployeeId, x.LeaveTypeId, x.Reference }).IsUnique();
        b.Entity<PayLine>().HasIndex(x => new { x.PayRunId, x.EmployeeId }).IsUnique();
        b.Entity<Payslip>().HasIndex(x => new { x.PayRunId, x.EmployeeId }).IsUnique();
        b.Entity<UsTaxPolicy>().HasIndex(x => new { x.TenantId, x.Year }).IsUnique();
        b.Entity<VietnamTaxPolicy>().HasIndex(x => new { x.TenantId, x.Year, x.EffectiveFrom }).IsUnique();
        b.Entity<VietnamTaxPolicy>().Property(x => x.EffectiveFrom).HasDefaultValue(new DateOnly(2026, 1, 1));
        b.Entity<CountryPayrollProfile>().HasIndex(x => new { x.TenantId, x.EmployeeId, x.Year }).IsUnique();
        b.Entity<EmployeeTaxProfile>().HasIndex(x => new { x.TenantId, x.EmployeeId, x.Year }).IsUnique();
        b.Entity<TaxRemittance>().HasIndex(x => new { x.TenantId, x.PayRunId, x.TaxCode });
        b.Entity<Invoice>().HasIndex(x => new { x.TenantId, x.Number }).IsUnique();
        Link<Employee, Employee>(b, nameof(Employee.ManagerId));
        Link<EmployeeHistory, Employee>(b, nameof(Payroll.Api.EmployeeHistory.EmployeeId));
        b.Entity<PayRun>().HasOne<PayRun>().WithMany().HasForeignKey(x => x.CorrectionOfId).OnDelete(DeleteBehavior.Restrict);
        Link<LeaveBalance, Employee>(b, nameof(LeaveBalance.EmployeeId));
        Link<LeaveBalance, LeaveType>(b, nameof(LeaveBalance.LeaveTypeId));
        Link<LeaveRequest, Employee>(b, nameof(LeaveRequest.EmployeeId));
        Link<LeaveRequest, LeaveType>(b, nameof(LeaveRequest.LeaveTypeId));
        Link<LeaveLedger, Employee>(b, nameof(Payroll.Api.LeaveLedger.EmployeeId));
        Link<LeaveLedger, LeaveType>(b, nameof(Payroll.Api.LeaveLedger.LeaveTypeId));
        Link<Compensation, Employee>(b, nameof(Compensation.EmployeeId));
        Link<EmployeeComponent, Employee>(b, nameof(EmployeeComponent.EmployeeId));
        Link<EmployeeComponent, PayComponent>(b, nameof(EmployeeComponent.PayComponentId));
        Link<PayLine, PayRun>(b, nameof(PayLine.PayRunId));
        Link<PayLine, Employee>(b, nameof(PayLine.EmployeeId));
        Link<EmployeeTaxProfile, Employee>(b, nameof(EmployeeTaxProfile.EmployeeId));
        Link<CountryPayrollProfile, Employee>(b, nameof(CountryPayrollProfile.EmployeeId));
        Link<TaxRemittance, PayRun>(b, nameof(TaxRemittance.PayRunId));
        Link<Payslip, PayRun>(b, nameof(Payslip.PayRunId));
        Link<Payslip, Employee>(b, nameof(Payslip.EmployeeId));
        Link<Invoice, Client>(b, nameof(Invoice.ClientId));
        Link<InvoiceLine, Invoice>(b, nameof(InvoiceLine.InvoiceId));
        Link<Payment, Invoice>(b, nameof(Payment.InvoiceId));
        foreach (var entity in b.Model.GetEntityTypes())
            foreach (var property in entity.GetProperties().Where(p => p.ClrType == typeof(decimal)))
                property.SetPrecision(18);
        foreach (var entity in b.Model.GetEntityTypes())
            foreach (var property in entity.GetProperties().Where(p => p.ClrType == typeof(decimal)))
                property.SetScale(2);
        b.Entity<TaxRule>().Property(x => x.InsuranceRate).HasPrecision(8, 4);
        b.Entity<UsTaxPolicy>().Property(x => x.FutaCreditRate).HasPrecision(10, 6);
    }

    private static void Link<T, TParent>(ModelBuilder b, string key)
        where T : class where TParent : class =>
        b.Entity<T>().HasOne<TParent>().WithMany().HasForeignKey(key).OnDelete(DeleteBehavior.Restrict);

    public IQueryable<T> ForCompany<T>(Guid tenant) where T : CompanyRecord =>
        Set<T>().Where(x => x.TenantId == tenant);
}
