namespace Payroll.Api;

public abstract class Record
{
    public Guid Id { get; set; } = Guid.NewGuid();
}

public abstract class CompanyRecord : Record
{
    public Guid TenantId { get; set; }
}

public sealed class Tenant : Record
{
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Country { get; set; } = "";
    public string Currency { get; set; } = "USD";
    // Days used to work out one day's pay for unpaid leave. Null means the working days in the pay period.
    public decimal? UnpaidLeaveDayDivisor { get; set; }
    public bool UnpaidLeaveIncludesAllowances { get; set; }
}

// Replaces the company's unpaid leave rate for one department or one payroll country. The other of the two stays empty.
public sealed class UnpaidLeaveException : CompanyRecord
{
    public string Department { get; set; } = "";
    public string Country { get; set; } = "";
    public decimal? DayDivisor { get; set; }
    public bool IncludesAllowances { get; set; }
}

public sealed class Employee : CompanyRecord
{
    public int Number { get; set; }
    public string FullName { get; set; } = "";
    public string WorkEmail { get; set; } = "";
    public string JobTitle { get; set; } = "";
    public string Department { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public Guid? ManagerId { get; set; }
    public bool Active { get; set; } = true;
}

public sealed class EmployeeHistory : CompanyRecord
{
    public Guid EmployeeId { get; set; }
    public string Change { get; set; } = "";
    public string SnapshotJson { get; set; } = "";
    public DateTimeOffset RecordedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class LeaveType : CompanyRecord
{
    public string Name { get; set; } = "";
    public bool Paid { get; set; } = true;
    public decimal MonthlyAccrual { get; set; }
    public decimal MaximumBalance { get; set; }
}

public sealed class Holiday : CompanyRecord
{
    public DateOnly Date { get; set; }
    public string Name { get; set; } = "";
}

public sealed class LeaveBalance : CompanyRecord
{
    public Guid EmployeeId { get; set; }
    public Guid LeaveTypeId { get; set; }
    public decimal Balance { get; set; }
}

public enum LeaveStatus { Pending, Approved, Rejected, Cancelled }
public sealed class LeaveRequest : CompanyRecord
{
    public Guid EmployeeId { get; set; }
    public Guid LeaveTypeId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool HalfDay { get; set; }
    public decimal Days { get; set; }
    public string? Reason { get; set; }
    public LeaveStatus Status { get; set; }
    public string? DecisionComment { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class LeaveLedger : CompanyRecord
{
    public Guid EmployeeId { get; set; }
    public Guid LeaveTypeId { get; set; }
    public string Reference { get; set; } = "";
    public string? Reason { get; set; }
    public decimal Delta { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public enum ComponentKind { Earning, Deduction }
public sealed class PayComponent : CompanyRecord
{
    public string? Currency { get; set; }
    public string Name { get; set; } = "";
    public ComponentKind Kind { get; set; }
    public decimal Amount { get; set; }
    public bool Taxable { get; set; }
}

public sealed class Compensation : CompanyRecord
{
    public string? Currency { get; set; }
    public Guid EmployeeId { get; set; }
    public decimal MonthlyBase { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
}

public sealed class EmployeeComponent : CompanyRecord
{
    public Guid EmployeeId { get; set; }
    public Guid PayComponentId { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
}

public sealed class TaxRule : CompanyRecord
{
    public DateOnly EffectiveFrom { get; set; }
    public string BracketsJson { get; set; } = "[]";
    public decimal InsuranceRate { get; set; }
}

public enum RunStatus { Review = 0, Finalised = 1, Approved = 2, Cancelled = 3 }
public sealed class PayRun : CompanyRecord
{
    public string? PayrollCountry { get; set; }
    public string? Currency { get; set; }
    public int? UsTaxYear { get; set; }
    public string? CancellationReason { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public Guid? CorrectionOfId { get; set; }
    public string? CorrectionReason { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public DateTimeOffset? FinalisedAt { get; set; }
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public DateOnly PayDate { get; set; }
    public RunStatus Status { get; set; }
    public decimal TotalGross { get; set; }
    public decimal TotalNet { get; set; }
}

public sealed class PayLine : CompanyRecord
{
    public string? TaxDetailJson { get; set; }
    public string? CountryReviewJson { get; set; }
    public string? TaxInputsJson { get; set; }
    public Guid PayRunId { get; set; }
    public Guid EmployeeId { get; set; }
    public decimal BaseAmount { get; set; }
    public decimal Earnings { get; set; }
    public decimal Deductions { get; set; }
    public decimal Tax { get; set; }
    public decimal Insurance { get; set; }
    public decimal Gross { get; set; }
    public decimal Net { get; set; }
    public string? ComponentsJson { get; set; }
}

public sealed class Payslip : CompanyRecord
{
    public Guid PayRunId { get; set; }
    public Guid EmployeeId { get; set; }
    public decimal Gross { get; set; }
    public decimal Deductions { get; set; }
    public decimal Net { get; set; }
    public DateTimeOffset GeneratedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class Client : CompanyRecord
{
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
}

public enum InvoiceStatus { Draft, Sent, PartiallyPaid, Paid, Void }
public sealed class Invoice : CompanyRecord
{
    public Guid ClientId { get; set; }
    public string Number { get; set; } = "";
    public DateOnly IssueDate { get; set; }
    public DateOnly DueDate { get; set; }
    public decimal Total { get; set; }
    public decimal AmountPaid { get; set; }
    public InvoiceStatus Status { get; set; }
}

public sealed class InvoiceLine : CompanyRecord
{
    public Guid InvoiceId { get; set; }
    public string Description { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public sealed class Payment : CompanyRecord
{
    public Guid InvoiceId { get; set; }
    public decimal Amount { get; set; }
    public DateTimeOffset PaidAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class UsTaxPolicy : CompanyRecord
{
    public int Year { get; set; }
    public bool EmployerPaysEmployeeTaxes { get; set; }
    public decimal FutaCreditRate { get; set; }
    public string AdditionalRulesJson { get; set; } = "[]";
}

public enum FilingStatus { Single, MarriedJointly, HeadOfHousehold }
public sealed class EmployeeTaxProfile : CompanyRecord
{
    public Guid EmployeeId { get; set; }
    public int Year { get; set; }
    public FilingStatus FilingStatus { get; set; }
    public bool MultipleJobs { get; set; }
    public bool FederalExempt { get; set; }
    public bool SocialSecurityExempt { get; set; }
    public bool MedicareExempt { get; set; }
    public bool FutaExempt { get; set; }
    public decimal AnnualOtherIncome { get; set; }
    public decimal AnnualDeductions { get; set; }
    public decimal AnnualCredits { get; set; }
    public decimal ExtraWithholding { get; set; }
    public string Jurisdiction { get; set; } = "";
    public decimal OpeningSocialSecurityWages { get; set; }
    public decimal OpeningMedicareWages { get; set; }
    public decimal OpeningFutaWages { get; set; }
    public decimal OpeningOtherWages { get; set; }
    public string AdditionalOverridesJson { get; set; } = "{}";
}

public sealed class TaxRemittance : CompanyRecord
{
    public Guid PayRunId { get; set; }
    public string TaxCode { get; set; } = "";
    public decimal Amount { get; set; }
    public DateOnly PaidDate { get; set; }
    public string Reference { get; set; } = "";
}

public sealed class CountryPayrollProfile : CompanyRecord
{
    public Guid EmployeeId { get; set; }
    public int Year { get; set; }
    public string Country { get; set; } = "";
    public string WorkCountry { get; set; } = "";
    public string TaxCountry { get; set; } = "";
    public string Currency { get; set; } = "";
    public bool SingleJurisdictionConfirmed { get; set; }
    public bool CrossBorder { get; set; }
    public string ReviewReference { get; set; } = "";
    public bool VietnamResident { get; set; }
    public bool VietnamProgressiveEligible { get; set; }
    public int VietnamDependents { get; set; }
    public decimal VietnamInsuranceSalary { get; set; }
    public string VietnamCoveredCodesJson { get; set; } = "[]";
}

public sealed class VietnamTaxPolicy : CompanyRecord
{
    public int Year { get; set; }
    public DateOnly EffectiveFrom { get; set; } = new(2026, 1, 1);
    public bool EmployerPaysIncomeTax { get; set; }
    public string ContributionsJson { get; set; } = "[]";
}
