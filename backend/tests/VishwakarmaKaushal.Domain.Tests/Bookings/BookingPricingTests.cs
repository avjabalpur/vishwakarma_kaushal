using VishwakarmaKaushal.Domain.Bookings;
using VishwakarmaKaushal.Domain.Providers;

namespace VishwakarmaKaushal.Domain.Tests.Bookings;

public sealed class BookingPricingTests
{
    [Fact]
    public void Only_a_fixed_price_is_agreed_when_booking()
    {
        Assert.Equal(500_00, BookingPricing.InitialAgreedAmount(PricingTypes.Fixed, 500_00));
        Assert.All(PricingTypes.All.Where(t => t != PricingTypes.Fixed), t => Assert.Null(BookingPricing.InitialAgreedAmount(t, 500_00)));
    }

    // amounts in paise: visit charge, waived above, agreed work -> work, visit, total
    [Theory]
    [InlineData(200_00L, null, 5000_00L, 5000_00L, 200_00L, 5200_00L)]
    [InlineData(200_00L, 1000_00L, 5000_00L, 5000_00L, 0L, 5000_00L)]        // work above the amount: visit is free
    [InlineData(200_00L, 1000_00L, 1000_00L, 1000_00L, 200_00L, 1200_00L)]   // exactly the amount: still charged
    [InlineData(200_00L, 1000_00L, null, 0L, 200_00L, 200_00L)]              // visit only
    [InlineData(null, null, 5000_00L, 5000_00L, 0L, 5000_00L)]
    public void The_total_is_the_work_plus_the_visit_charge(long? visit, long? waivedAbove, long? agreed, long work, long charged, long total) =>
        Assert.Equal(new BookingCharges(work, charged, total), BookingPricing.Settle(visit, waivedAbove, agreed));

    [Fact]
    public void Nothing_can_be_settled_without_a_price_or_a_visit_charge() => Assert.Null(BookingPricing.Settle(null, null, null));

    [Theory]
    [InlineData(OfferDiscount.Percent, 10, null, null, 0L, 999_99L, 99_99L)]          // rounded down
    [InlineData(OfferDiscount.Percent, 10, null, 50_00L, 0L, 1000_00L, 50_00L)]       // cut to the cap
    [InlineData(OfferDiscount.Flat, null, 100_00L, null, 0L, 1000_00L, 100_00L)]
    [InlineData(OfferDiscount.Flat, null, 100_00L, null, 0L, 60_00L, 60_00L)]         // never more than the total
    [InlineData(OfferDiscount.Flat, null, 100_00L, null, 500_00L, 499_99L, 0L)]       // below the minimum
    [InlineData(OfferDiscount.Flat, null, 100_00L, null, 500_00L, 500_00L, 100_00L)]  // exactly the minimum
    [InlineData(OfferDiscount.Flat, null, 100_00L, null, 0L, 0L, 0L)]
    [InlineData("unknown", 10, 100_00L, null, 0L, 1000_00L, 0L)]
    public void The_offer_discount_respects_its_limits(string kind, int? percent, long? flat, long? cap, long minimum, long total,
        long expected) =>
        Assert.Equal(expected, OfferDiscount.Calculate(kind, percent, flat, cap, minimum, total));
}
