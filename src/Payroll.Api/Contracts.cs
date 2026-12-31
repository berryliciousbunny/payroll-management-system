namespace Payroll.Api;

public sealed record TenantInput(string Name, string Slug, string Country, string Currency);
public sealed record EmployeeInput(int Number, string FullName, string WorkEmail, string JobTitle,
    string Department, DateOnly StartDate, Guid? ManagerId);
public sealed record LeaveTypeInput(string Name, bool Paid, decimal MonthlyAccrual, decimal MaximumBalance);
public sealed record UnpaidLeaveRateInput(decimal? DayDivisor, bool IncludeAllowances);
public sealed record UnpaidLeaveExceptionInput(string? Department, string? Country, decimal? DayDivisor, bool IncludeAllowances);
public sealed record HolidayInput(DateOnly Date, string Name);
public sealed record LeaveInput(Guid EmployeeId, Guid LeaveTypeId, DateOnly StartDate, DateOnly EndDate,
    bool HalfDay, string? Reason);
public sealed record LeaveCreditInput(Guid EmployeeId, Guid LeaveTypeId, decimal Days, string Reason);
public sealed record DecisionInput(bool Approve, string? Comment);
public sealed record ComponentInput(string Name, ComponentKind Kind, decimal Amount, bool Taxable, string? Currency = null);
public sealed record CompensationInput(Guid EmployeeId, decimal MonthlyBase, DateOnly EffectiveFrom, string? Currency = null);
public sealed record AssignmentInput(Guid EmployeeId, Guid PayComponentId, DateOnly EffectiveFrom);
public sealed record TaxInput(DateOnly EffectiveFrom, decimal InsuranceRate, List<TaxBracket> Brackets);
public sealed record RunInput(DateOnly PeriodStart, DateOnly PeriodEnd, DateOnly PayDate, string? PayrollCountry = null);
public sealed record ClientInput(string Name, string Email);
public sealed record InvoiceItem(string Description, decimal Quantity, decimal UnitPrice);
public sealed record InvoiceInput(Guid ClientId, string Number, DateOnly IssueDate, DateOnly DueDate,
    List<InvoiceItem> Lines);
public sealed record PaymentInput(decimal Amount);
public sealed record LeaveAdjustmentInput(Guid EmployeeId, Guid LeaveTypeId, decimal Days, string Reason);
public sealed record CarryoverInput(Guid EmployeeId, Guid LeaveTypeId, int Year, decimal Cap);
public sealed record CorrectionLineInput(Guid EmployeeId, decimal GrossDelta, decimal TaxDelta, decimal InsuranceDelta, decimal OtherDeductionDelta);
public sealed record CorrectionInput(string Reason, List<CorrectionLineInput> Lines);

public sealed record AdditionalTaxRule(string Code, string Name, string Jurisdiction,
    decimal EmployeeRate, decimal EmployerRate, decimal? AnnualWageCap);
public sealed record AdditionalTaxOverride(decimal? EmployeeAmount, decimal? EmployerAmount);
public sealed record UsTaxPolicyInput(int Year, bool EmployerPaysEmployeeTaxes, decimal FutaCreditRate,
    List<AdditionalTaxRule> AdditionalRules);
public sealed record EmployeeTaxProfileInput(Guid EmployeeId, int Year, FilingStatus FilingStatus,
    bool MultipleJobs, bool FederalExempt, bool SocialSecurityExempt, bool MedicareExempt, bool FutaExempt,
    decimal AnnualOtherIncome, decimal AnnualDeductions, decimal AnnualCredits, decimal ExtraWithholding,
    string Jurisdiction, decimal OpeningSocialSecurityWages, decimal OpeningMedicareWages,
    decimal OpeningFutaWages, decimal OpeningOtherWages,
    Dictionary<string, AdditionalTaxOverride>? AdditionalOverrides);
public sealed record TaxRemittanceInput(string TaxCode, decimal Amount, DateOnly PaidDate, string Reference);
public sealed record CancelRunInput(string Reason);
public sealed record CountryPayrollProfileInput(Guid EmployeeId, int Year, string Country, string WorkCountry,
    string TaxCountry, string Currency, bool SingleJurisdictionConfirmed, bool CrossBorder, string ReviewReference,
    bool VietnamResident, int VietnamDependents, decimal VietnamInsuranceSalary, List<string> VietnamCoveredCodes,
    bool VietnamProgressiveEligible = false);
public sealed record VietnamContributionRule(string Code, string Name, decimal EmployeeRate, decimal EmployerRate,
    decimal? MonthlyWageCap);
public sealed record VietnamTaxPolicyInput(int Year, bool EmployerPaysIncomeTax, List<VietnamContributionRule> Contributions,
    DateOnly? EffectiveFrom = null);
public sealed record CountryCorrectionLineInput(Guid EmployeeId, decimal TaxableWageDelta,
    decimal NonTaxableWageDelta, decimal OtherDeductionDelta, decimal? VietnamInsuranceSalary = null);
public sealed record CountryCorrectionInput(string Reason, DateOnly PayDate, List<CountryCorrectionLineInput> Lines);
