using Payroll.Api;
using Xunit;

namespace Payroll.Tests;

public sealed class RulesTests
{
    [Theory]
    [InlineData("1.005", "1.01")]
    [InlineData("-1.005", "-1.01")]
    [InlineData("100.004", "100")]
    public void MoneyRoundsAwayFromZero(string input, string expected) =>
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture),
            Rules.Money(decimal.Parse(input, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void WorkingDaysExcludeWeekendsAndHolidays()
    {
        var days = Rules.WorkingDays(new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 27),
            new HashSet<DateOnly> { new(2026, 12, 25) });
        Assert.Equal(4, days);
    }

    [Fact]
    public void ReversedDatesAreRejected() =>
        Assert.Throws<RuleViolation>(() => Rules.WorkingDays(new(2026, 2, 2), new(2026, 2, 1), new HashSet<DateOnly>()));

    [Fact]
    public void ProgressiveTaxUsesEachBracket()
    {
        var brackets = new TaxBracket[] { new(1000, 0), new(4000, 0.1m), new(null, 0.2m) };
        Assert.Equal(500m, Rules.Tax(5000, brackets));
    }

    [Fact]
    public void TaxRequiresAnOpenFinalBracket() =>
        Assert.Throws<RuleViolation>(() => Rules.Tax(100, new TaxBracket[] { new(1000, 0.1m) }));

    [Fact]
    public void TaxRejectsUnorderedBrackets() =>
        Assert.Throws<RuleViolation>(() => Rules.Tax(100, new TaxBracket[] { new(1000, 0.1m), new(500, 0.2m), new(null, 0.3m) }));
}
