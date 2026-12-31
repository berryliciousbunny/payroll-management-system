using System.Text.Json;

namespace Payroll.Api;

public sealed class RuleViolation(string message) : Exception(message);
public sealed record TaxBracket(decimal? UpTo, decimal Rate);

public static class Rules
{
    public static decimal Money(decimal amount) => Math.Round(amount, 2, MidpointRounding.AwayFromZero);

    public static int WorkingDays(DateOnly start, DateOnly end, IReadOnlySet<DateOnly> holidays)
    {
        if (end < start || end.DayNumber - start.DayNumber > 366)
            throw new RuleViolation("Date range must be ordered and no longer than 367 days.");
        int days = 0;
        for (var day = start; ; day = day.AddDays(1))
        {
            if (day.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday && !holidays.Contains(day)) days++;
            if (day == end) break;
        }
        return days;
    }

    // One day's pay is the monthly amount divided by a fixed number of days, or by the working days in the period when none is set.
    // Someone on unpaid leave for the whole period loses the full amount, whichever number is used.
    public static decimal UnpaidLeaveDeduction(decimal monthlyPay, decimal unpaidDays, int workingDays, decimal? dayDivisor, bool wholeUnits)
    {
        if (workingDays <= 0 || unpaidDays <= 0) return 0;
        if (unpaidDays >= workingDays) return monthlyPay;
        var divisor = dayDivisor ?? workingDays;
        var amount = monthlyPay * Math.Min(unpaidDays, divisor) / divisor;
        return wholeUnits ? Math.Round(amount, 0, MidpointRounding.AwayFromZero) : Money(amount);
    }

    public static decimal Tax(decimal income, IReadOnlyList<TaxBracket> brackets)
    {
        decimal previous = 0, tax = 0;
        bool open = false;
        foreach (var bracket in brackets)
        {
            if (open || bracket.Rate is < 0 or > 1 || (bracket.UpTo is decimal cap && cap <= previous))
                throw new RuleViolation("Tax brackets must have increasing limits and rates between zero and one.");
            var upper = bracket.UpTo ?? decimal.MaxValue;
            tax += Math.Max(0, Math.Min(income, upper) - previous) * bracket.Rate;
            if (bracket.UpTo is null) open = true;
            else previous = bracket.UpTo.Value;
        }
        if (!open) throw new RuleViolation("The final tax bracket must have no upper limit.");
        return Money(tax);
    }

    public static IReadOnlyList<TaxBracket> ParseBrackets(string json) =>
        JsonSerializer.Deserialize<List<TaxBracket>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
        ?? throw new RuleViolation("Tax brackets are required.");

    public static string Required(string? value, string field)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new RuleViolation($"{field} is required.");
        return value.Trim();
    }

    public static decimal Nonnegative(decimal value, string field)
    {
        if (value < 0) throw new RuleViolation($"{field} cannot be negative.");
        return Money(value);
    }
}
