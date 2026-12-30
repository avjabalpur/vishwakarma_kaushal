using System.Net;
using VishwakarmaKaushal.IntegrationTests.Infrastructure;

namespace VishwakarmaKaushal.IntegrationTests.Bookings;

public sealed class BookingRulesTests(ApiFactory factory)
{
    private readonly World _world = new(factory);

    private static async Task<string?> StatusAsync(Customer customer, Guid booking) =>
        (await customer.User.GetAsync($"bookings/{booking}")).Text("status");

    [Fact]
    public async Task A_declined_request_stays_closed_and_shares_no_contacts()
    {
        var professional = await _world.ProfessionalAsync();
        var customer = await _world.CustomerAsync();
        var booking = await World.BookAsync(customer, professional);

        await professional.User.PostAsync($"bookings/{booking}/decline", new { reason = "Away that day" });

        var declined = await customer.User.GetAsync($"bookings/{booking}");
        Assert.Equal("declined", declined.Text("status"));
        Assert.Equal("Away that day", declined.Text("reason"));
        Assert.True(declined.IsEmpty("providerPhone"));
        await professional.User.RefusedAsync(HttpStatusCode.Conflict, "booking.wrong_status", $"bookings/{booking}/accept", new { timeSlot = "10-12" });
        await customer.User.RefusedAsync(HttpStatusCode.Conflict, "booking.wrong_status", $"bookings/{booking}/cancel", new { reason = "Too late" });
    }

    [Fact]
    public async Task A_customer_can_cancel_until_the_work_starts()
    {
        var professional = await _world.ProfessionalAsync();
        var customer = await _world.CustomerAsync();
        var first = await World.BookAsync(customer, professional, day: 3);
        await customer.User.RefusedAsync(HttpStatusCode.BadRequest, "booking.reason_required", $"bookings/{first}/cancel", new { reason = " " });
        await customer.User.PostAsync($"bookings/{first}/cancel", new { reason = "Plans changed" });
        Assert.Equal("cancelled", await StatusAsync(customer, first));

        var second = await World.BookAsync(customer, professional, day: 4);
        await professional.User.PostAsync($"bookings/{second}/accept", new { timeSlot = "10-12" });
        await professional.User.PostAsync($"bookings/{second}/start");
        await customer.User.RefusedAsync(HttpStatusCode.Conflict, "booking.wrong_status", $"bookings/{second}/cancel", new { reason = "Too late" });
    }

    [Fact]
    public async Task Work_priced_on_inspection_needs_an_accepted_quotation_before_it_can_finish()
    {
        var professional = await _world.ProfessionalAsync(World.OnInspection(await _world.ServiceAsync()));
        var customer = await _world.CustomerAsync();
        var booking = await World.BookAsync(customer, professional);
        await professional.User.PostAsync($"bookings/{booking}/accept", new { timeSlot = "14-16" });
        await professional.User.PostAsync($"bookings/{booking}/start");
        var code = (await customer.User.GetAsync($"bookings/{booking}")).Text("completionCode");
        await professional.User.RefusedAsync(HttpStatusCode.Conflict, "booking.price_not_agreed", $"bookings/{booking}/complete", new { code });

        await professional.User.PostAsync($"bookings/{booking}/quotation", new { amountPaise = 9000_00, includesMaterial = false });
        await customer.User.PostAsync($"bookings/{booking}/quotation/answer", new { accept = false });
        await customer.User.RefusedAsync(HttpStatusCode.Conflict, "booking.no_quotation_waiting", $"bookings/{booking}/quotation/answer", new { accept = true });
        await professional.User.PostAsync($"bookings/{booking}/quotation", new { amountPaise = 8000_00, includesMaterial = false });
        await customer.User.PostAsync($"bookings/{booking}/quotation/answer", new { accept = true });
        await professional.User.PostAsync($"bookings/{booking}/complete", new { code });

        Assert.Equal(8000_00, (await customer.User.GetAsync($"bookings/{booking}")).Paise("totalPaise"));
    }

    [Fact]
    public async Task A_full_time_slot_cannot_be_booked_or_accepted_again()
    {
        var professional = await _world.ProfessionalAsync();
        var (first, second, third) = (await _world.CustomerAsync(), await _world.CustomerAsync(), await _world.CustomerAsync());
        var accepted = await World.BookAsync(first, professional, 5, "10-12");
        var waiting = await World.BookAsync(second, professional, 5, "10-12");
        await professional.User.RefusedAsync(HttpStatusCode.BadRequest, "booking.slot_not_offered", $"bookings/{accepted}/accept", new { timeSlot = "14-16" });

        await professional.User.PostAsync($"bookings/{accepted}/accept", new { timeSlot = "10-12" });

        await professional.User.RefusedAsync(HttpStatusCode.Conflict, "booking.slot_full", $"bookings/{waiting}/accept", new { timeSlot = "10-12" });
        await third.User.RefusedAsync(HttpStatusCode.Conflict, "booking.slots_unavailable", "bookings", World.BookingOf(third, professional, 5, "10-12"));
        var day = (await _world.Nobody.GetAsync($"providers/{professional.ProviderId}/availability?from={World.Day(5)}&days=1"))[0];
        Assert.Equal("busy", day.GetProperty("slots").EnumerateArray().Single(s => s.Text("slot") == "10-12").Text("state"));
    }

    [Fact]
    public async Task A_day_off_cannot_be_booked()
    {
        var professional = await _world.ProfessionalAsync();
        var customer = await _world.CustomerAsync();
        await professional.User.PostAsync("me/provider/schedule/blocked-dates", new { date = World.Day(6), note = "Festival" });

        await customer.User.RefusedAsync(HttpStatusCode.Conflict, "booking.slots_unavailable", "bookings", World.BookingOf(customer, professional, 6));
    }

    [Fact]
    public async Task Another_time_is_agreed_before_the_booking_is_confirmed()
    {
        var professional = await _world.ProfessionalAsync();
        var customer = await _world.CustomerAsync();
        var booking = await World.BookAsync(customer, professional);

        await professional.User.PostAsync($"bookings/{booking}/time-proposal", new { date = World.Day(7), timeSlot = "16-18", note = "Free then" });
        await customer.User.PostAsync($"bookings/{booking}/time-proposal/answer", new { accept = true });

        var moved = await customer.User.GetAsync($"bookings/{booking}");
        Assert.Equal(("confirmed", World.Day(7), "16-18"), (moved.Text("status"), moved.Text("scheduledDate"), moved.Text("timeSlot")));
    }

    [Fact]
    public async Task After_five_wrong_codes_the_customer_gets_a_new_code()
    {
        var professional = await _world.ProfessionalAsync();
        var customer = await _world.CustomerAsync();
        var booking = await World.BookAsync(customer, professional);
        await professional.User.PostAsync($"bookings/{booking}/accept", new { timeSlot = "10-12" });
        await professional.User.PostAsync($"bookings/{booking}/start");
        for (var guess = 1; guess < 5; guess++)
        {
            await professional.User.RefusedAsync(HttpStatusCode.BadRequest, "booking.wrong_code", $"bookings/{booking}/complete", new { code = "wrong" });
        }

        await professional.User.RefusedAsync(HttpStatusCode.BadRequest, "booking.code_replaced", $"bookings/{booking}/complete", new { code = "wrong" });

        Assert.Contains((await customer.User.GetAsync("me/notifications")).Items(), n => n.Text("type") == "booking.code_replaced");
        Assert.Equal("in_progress", await StatusAsync(customer, booking));
    }

    [Fact]
    public async Task The_same_request_twice_and_too_many_requests_are_refused()
    {
        await using var limit = await _world.SettingAsync("customer.max_open_requests", 2);
        var professional = await _world.ProfessionalAsync();
        var customer = await _world.CustomerAsync();
        await World.BookAsync(customer, professional, 3);
        await customer.User.RefusedAsync(HttpStatusCode.Conflict, "booking.already_requested", "bookings", World.BookingOf(customer, professional, 3));
        await World.BookAsync(customer, professional, 4);

        await customer.User.RefusedAsync(HttpStatusCode.Conflict, "booking.too_many_open", "bookings", World.BookingOf(customer, professional, 5));
    }

    [Fact]
    public async Task Nobody_can_book_themselves_or_use_someone_elses_address()
    {
        var professional = await _world.ProfessionalAsync();
        var customer = await _world.CustomerAsync();
        var city = await _world.CityAsync();
        await professional.User.PostAsync("me/onboarding", new { displayName = "Test Professional", preferredLocale = "en", homeRegionId = city, acceptTerms = true });
        var own = (await professional.User.PostAsync("me/addresses",
            new { label = "Home", line1 = "Test House 1", locality = "Test Nagar", pincode = "302001", regionId = city })).Id();

        await professional.User.RefusedAsync(HttpStatusCode.BadRequest, "booking.own_service", "bookings",
            World.BookingOf(new Customer(professional.User, own), professional));
        await customer.User.RefusedAsync(HttpStatusCode.BadRequest, "booking.address_invalid", "bookings",
            World.BookingOf(customer with { AddressId = own }, professional));
    }

    [Fact]
    public async Task Someone_new_must_finish_the_welcome_steps_before_booking()
    {
        var professional = await _world.ProfessionalAsync();
        var newcomer = await _world.SignInAsync();

        var address = (await newcomer.PostAsync("me/addresses",
            new { label = "Home", line1 = "Test House 2", locality = "Test Nagar", pincode = "302001", regionId = await _world.CityAsync() })).Id();

        await newcomer.RefusedAsync(HttpStatusCode.Forbidden, "booking.onboarding_required", "bookings",
            World.BookingOf(new Customer(newcomer, address), professional));
    }
}
