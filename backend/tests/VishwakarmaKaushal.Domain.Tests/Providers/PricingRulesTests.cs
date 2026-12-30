using VishwakarmaKaushal.Domain.Common;
using VishwakarmaKaushal.Domain.Providers;

namespace VishwakarmaKaushal.Domain.Tests.Providers;

public sealed class PricingRulesTests
{
    [Theory]
    [InlineData(PricingTypes.Fixed, 500_00L, null, null)]
    [InlineData(PricingTypes.PerDay, 500_00L, 900_00L, null)]
    [InlineData(PricingTypes.PerUnit, 500_00L, null, "sq ft")]
    [InlineData(PricingTypes.OnInspection, null, null, null)]
    [InlineData(PricingTypes.Fixed, PricingTypes.MinPricePaise, PricingTypes.MaxPricePaise, null)]
    public void Complete_prices_are_accepted(string type, long? min, long? max, string? unit) =>
        Assert.True(PricingTypes.Validate(type, min, max, unit).IsSuccess);

    [Theory]
    [InlineData(null, 500_00L, null, null)]
    [InlineData("free", 500_00L, null, null)]
    [InlineData(PricingTypes.PerVisit, 500_00L, null, null)]    // old bookings only
    [InlineData(PricingTypes.Fixed, null, null, null)]
    [InlineData(PricingTypes.Fixed, 99L, null, null)]
    [InlineData(PricingTypes.Fixed, PricingTypes.MaxPricePaise + 1, null, null)]
    [InlineData(PricingTypes.Fixed, 500_00L, 499_99L, null)]
    [InlineData(PricingTypes.OnInspection, null, 500_00L, null)]
    [InlineData(PricingTypes.PerUnit, 500_00L, null, " ")]
    public void Incomplete_or_impossible_prices_are_refused(string? type, long? min, long? max, string? unit) =>
        Assert.Equal(ProviderErrors.InvalidPricing, PricingTypes.Validate(type, min, max, unit).Error);

    [Theory]
    [InlineData(null, null, true)]            // free visits
    [InlineData(200_00L, null, true)]
    [InlineData(200_00L, 1000_00L, true)]
    [InlineData(VisitFee.MaxPaise, null, true)]
    [InlineData(0L, null, false)]
    [InlineData(VisitFee.MaxPaise + 1, null, false)]
    [InlineData(null, 1000_00L, false)]       // a waiver needs a charge
    [InlineData(200_00L, 0L, false)]
    public void The_visit_charge_has_limits(long? fee, long? waivedAbove, bool valid) => Assert.Equal(valid, VisitFee.IsValid(fee, waivedAbove));

    [Theory]
    [InlineData("/", true)]
    [InlineData("/services?category=carpentry", true)]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("services", false)]
    [InlineData("https://example.com", false)]
    [InlineData("//example.com", false)]
    [InlineData("/\\example.com", false)]
    [InlineData("/a b", false)]
    [InlineData("/a\n", false)]
    public void Links_set_by_admins_stay_on_our_site(string? path, bool internalPath) => Assert.Equal(internalPath, SitePaths.IsInternal(path));

    [Fact]
    public void A_link_has_a_longest_length()
    {
        Assert.True(SitePaths.IsInternal("/" + new string('a', SitePaths.MaxLength - 1)));
        Assert.False(SitePaths.IsInternal("/" + new string('a', SitePaths.MaxLength)));
    }
}
