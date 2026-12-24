using System.Data;
using Microsoft.EntityFrameworkCore;
using static Payroll.Api.Rules;

namespace Payroll.Api;

public sealed partial class PayrollService
{
    public async Task<PayRun> CancelRun(Guid tenant, Guid id, string reason)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var run = await Find<PayRun>(tenant, id);
        if (run.Status is not (RunStatus.Review or RunStatus.Approved))
            throw new RuleViolation("Only review or approved runs can be cancelled.");
        run.CancellationReason = Required(reason, "Cancellation reason");
        run.CancelledAt = DateTimeOffset.UtcNow;
        run.Status = RunStatus.Cancelled;
        await db.SaveChangesAsync(); await tx.CommitAsync(); return run;
    }

    public async Task<PayRun> Approve(Guid tenant, Guid id)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var run = await Find<PayRun>(tenant, id);
        if (run.Status != RunStatus.Review) throw new RuleViolation("Only runs in review can be approved.");
        run.Status = RunStatus.Approved;
        run.ApprovedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(); await tx.CommitAsync(); return run;
    }

    public async Task<PayRun> Correct(Guid tenant, Guid id, CorrectionInput input)
    {
        var reason = Required(input.Reason, "Correction reason");
        if (input.Lines is null || input.Lines.Count == 0 || input.Lines.Select(x => x.EmployeeId).Distinct().Count() != input.Lines.Count)
            throw new RuleViolation("Provide one correction per affected employee.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var original = await Find<PayRun>(tenant, id);
        if (original.UsTaxYear is not null || original.PayrollCountry is not null)
            throw new RuleViolation("Country tax corrections require a reviewed tax adjustment. The legacy correction cannot change country tax liabilities.");
        if (original.Status != RunStatus.Finalised || original.CorrectionOfId is not null)
            throw new RuleViolation("Select an original finalised run.");
        if (await db.ForCompany<PayRun>(tenant).AnyAsync(x => x.CorrectionOfId == id && x.Status != RunStatus.Cancelled))
            throw new RuleViolation("This run already has a correction.");
        var originals = await db.ForCompany<PayLine>(tenant).Where(x => x.PayRunId == id).ToDictionaryAsync(x => x.EmployeeId);
        var run = new PayRun { TenantId = tenant, CorrectionOfId = id, CorrectionReason = reason,
            PeriodStart = original.PeriodStart, PeriodEnd = original.PeriodEnd, PayDate = DateOnly.FromDateTime(DateTime.UtcNow), Status = RunStatus.Review };
        foreach (var line in input.Lines)
        {
            if (!originals.TryGetValue(line.EmployeeId, out var old)) throw new RuleViolation("Employee is not on the original run.");
            var gross = Money(line.GrossDelta);
            var tax = Money(line.TaxDelta);
            var insurance = Money(line.InsuranceDelta);
            var deductions = Money(tax + insurance + line.OtherDeductionDelta);
            var net = Money(gross - deductions);
            if (old.Gross + gross < 0 || old.Tax + tax < 0 || old.Insurance + insurance < 0 ||
                old.Deductions - old.Tax - old.Insurance + line.OtherDeductionDelta < 0 || old.Net + net < 0)
                throw new RuleViolation("Correction would make a resulting amount negative.");
            db.PayLines.Add(new PayLine { TenantId = tenant, PayRunId = run.Id, EmployeeId = line.EmployeeId,
                Earnings = gross, Gross = gross, Tax = tax, Insurance = insurance, Deductions = deductions, Net = net });
            run.TotalGross += gross; run.TotalNet += net;
        }
        db.PayRuns.Add(run);
        await db.SaveChangesAsync(); await tx.CommitAsync(); return run;
    }
}
