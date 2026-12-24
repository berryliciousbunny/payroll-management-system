using System.Data;
using Microsoft.EntityFrameworkCore;
using static Payroll.Api.Rules;

namespace Payroll.Api;

public sealed partial class PayrollService
{
    public async Task<Invoice> CreateInvoice(Guid tenant, InvoiceInput input)
    {
        await Find<Client>(tenant, input.ClientId);
        if (input.DueDate < input.IssueDate || input.Lines is null || input.Lines.Count == 0)
            throw new RuleViolation("An invoice needs valid dates and at least one line.");
        var invoice = new Invoice { TenantId = tenant, ClientId = input.ClientId,
            Number = Required(input.Number, "Invoice number"), IssueDate = input.IssueDate, DueDate = input.DueDate };
        var lines = new List<InvoiceLine>();
        foreach (var item in input.Lines)
        {
            if (Money(item.Quantity) <= 0) throw new RuleViolation("Quantity must be positive at two decimal places.");
            var line = new InvoiceLine { TenantId = tenant, InvoiceId = invoice.Id,
                Description = Required(item.Description, "Description"), Quantity = Money(item.Quantity),
                UnitPrice = Nonnegative(item.UnitPrice, "Unit price") };
            invoice.Total += Money(line.Quantity * line.UnitPrice);
            lines.Add(line);
        }
        db.Invoices.Add(invoice);
        db.InvoiceLines.AddRange(lines);
        await db.SaveChangesAsync();
        return invoice;
    }

    public async Task<Invoice> SendInvoice(Guid tenant, Guid id)
    {
        var invoice = await Find<Invoice>(tenant, id);
        if (invoice.Status != InvoiceStatus.Draft) throw new RuleViolation("Only draft invoices can be marked sent.");
        invoice.Status = InvoiceStatus.Sent;
        await db.SaveChangesAsync();
        return invoice;
    }

    public async Task<Invoice> RecordPayment(Guid tenant, Guid id, PaymentInput input)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var invoice = await Find<Invoice>(tenant, id);
        var amount = Money(input.Amount);
        if (invoice.Status is not (InvoiceStatus.Sent or InvoiceStatus.PartiallyPaid) ||
            amount <= 0 || amount > invoice.Total - invoice.AmountPaid)
            throw new RuleViolation("Payment must be positive and no greater than the outstanding sent invoice balance.");
        invoice.AmountPaid += amount;
        invoice.Status = invoice.AmountPaid == invoice.Total ? InvoiceStatus.Paid : InvoiceStatus.PartiallyPaid;
        db.Payments.Add(new Payment { TenantId = tenant, InvoiceId = id, Amount = amount });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return invoice;
    }
}
