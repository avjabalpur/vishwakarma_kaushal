using VishwakarmaKaushal.Domain.Bookings;

namespace VishwakarmaKaushal.Domain.Tests.Bookings;

public sealed class BookingStatusTests
{
    // status, shares contacts, quotation, customer cancels, provider cancels, other time, updates, payments, worker
    [Theory]
    [InlineData(BookingStatus.Requested, false, false, true, false, true, false, false, false)]
    [InlineData(BookingStatus.Confirmed, true, true, true, true, true, true, true, true)]
    [InlineData(BookingStatus.InProgress, true, true, false, false, false, true, true, false)]
    [InlineData(BookingStatus.Completed, true, false, false, false, false, false, true, false)]
    [InlineData(BookingStatus.Declined, false, false, false, false, false, false, false, false)]
    [InlineData(BookingStatus.Cancelled, false, false, false, false, false, false, false, false)]
    [InlineData(BookingStatus.Expired, false, false, false, false, false, false, false, false)]
    public void Each_status_allows_only_its_own_actions(string status, bool contacts, bool quotation, bool customerCancels,
        bool providerCancels, bool otherTime, bool updates, bool payments, bool worker)
    {
        Assert.Equal(contacts, BookingStatus.SharesContacts(status));
        Assert.Equal(quotation, BookingStatus.AllowsQuotation(status));
        Assert.Equal(customerCancels, BookingStatus.CustomerCanCancel(status));
        Assert.Equal(providerCancels, BookingStatus.ProviderCanCancel(status));
        Assert.Equal(otherTime, BookingStatus.AllowsTimeProposal(status));
        Assert.Equal(updates, BookingProgress.AllowsUpdates(status));
        Assert.Equal(payments, BookingProgress.AllowsPayments(status));
        Assert.Equal(worker, BookingWorkers.AllowsAssignment(status));
    }

    [Fact]
    public void Slots_are_returned_once_each_in_day_order() =>
        Assert.Equal(["08-10", "14-16"], TimeSlots.Normalize(["14-16", "08-10", "14-16"]));

    [Fact]
    public void Missing_empty_or_unknown_slots_are_refused()
    {
        Assert.Null(TimeSlots.Normalize(null));
        Assert.Null(TimeSlots.Normalize([]));
        Assert.Null(TimeSlots.Normalize(["10-12", "11-13"]));
        Assert.Null(TimeSlots.Normalize(["10-12", null]));
    }

    [Fact]
    public void The_start_hour_comes_from_the_slot()
    {
        Assert.Equal(8, TimeSlots.StartHour("08-10"));
        Assert.Throws<ArgumentOutOfRangeException>(() => TimeSlots.StartHour("07-09"));
    }

    [Fact]
    public void The_first_quotation_sets_the_price_and_later_ones_are_extra_work()
    {
        Assert.Equal(QuotationKinds.Main, QuotationKinds.For(null));
        Assert.Equal(QuotationKinds.Extra, QuotationKinds.For(500_00));
    }
}
