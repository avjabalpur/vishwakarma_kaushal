using VishwakarmaKaushal.Domain.Providers;

namespace VishwakarmaKaushal.Domain.Tests.Providers;

public sealed class CommissionRulesTests
{
    // 5% (500 basis points), at least ₹20, at most ₹2,000
    [Theory]
    [InlineData(5000_00, 250_00)]
    [InlineData(100_00, 20_00)]           // raised to the minimum
    [InlineData(1_00_000_00, 2000_00)]    // cut to the maximum
    [InlineData(15_00, 15_00)]            // never more than the work itself
    [InlineData(1010_00, 51_00)]          // ₹50.50 rounds up to the rupee
    [InlineData(1009_00, 50_00)]          // ₹50.45 rounds down
    [InlineData(0, 0)]                    // visit only
    [InlineData(-1, 0)]
    public void The_fee_is_the_rate_within_its_limits(long workPaise, long expected) =>
        Assert.Equal(expected, CommissionRules.Calculate(workPaise, rateBps: 500, minPaise: 20_00, maxPaise: 2000_00));

    [Fact]
    public void A_maximum_of_zero_means_no_maximum() =>
        Assert.Equal(5000_00, CommissionRules.Calculate(1_00_000_00, rateBps: 500, minPaise: 0, maxPaise: 0));

    [Fact]
    public void The_visit_charge_is_not_part_of_the_work()
    {
        Assert.Equal(5000_00, CommissionRules.WorkAmount(5200_00, 200_00));
        Assert.Equal(0, CommissionRules.WorkAmount(200_00, 200_00));
    }

    [Theory]
    [InlineData(300_00, 100_00, 200_00)]
    [InlineData(100_00, 100_00, 0)]
    [InlineData(-50_00, 0, 0)]    // the platform owes the professional
    public void Only_what_is_past_its_due_date_is_overdue(long balance, long notYetDue, long expected) =>
        Assert.Equal(expected, CommissionRules.Overdue(balance, notYetDue));
}
