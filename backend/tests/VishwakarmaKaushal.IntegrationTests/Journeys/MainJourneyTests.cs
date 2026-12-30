using System.Net;
using VishwakarmaKaushal.IntegrationTests.Infrastructure;

namespace VishwakarmaKaushal.IntegrationTests.Journeys;

/// <summary>The whole product once, as the people involved use it. If this fails, the platform cannot do its job.</summary>
public sealed class MainJourneyTests(ApiFactory factory)
{
    private readonly World _world = new(factory);

    [Fact]
    public async Task From_registration_to_payment_platform_fee_and_review()
    {
        // The Super Admin appoints an admin and switches on the joining fee.
        var admin = await _world.AdminAsync();
        await using var feeOn = await _world.SettingAsync("provider.joining_fee.enabled", true);
        await using var feeAmount = await _world.SettingAsync("provider.joining_fee.amount_paise", 999_00);
        await using var feeFirst = await _world.SettingAsync("provider.joining_fee.required_before_approval", true);

        // A professional registers and sees the fee; the admin cannot approve before it is paid.
        var professional = await _world.ApplicantAsync(visitFeePaise: 200_00);
        var fee = (await professional.User.GetAsync("me/provider/onboarding")).GetProperty("joiningFee");
        Assert.Equal(999_00, fee.Paise("amountPaise"));

        var decision = $"admin/verification/applications/{professional.ApplicationId}/decision";
        await admin.RefusedAsync(HttpStatusCode.Conflict, "verification.joining_fee_required", decision, new { decision = "approve" });
        await admin.PutAsync($"admin/providers/{professional.ProviderId}/joining-fee",
            new { status = "received", amountPaise = 999_00, method = "upi", reference = "TEST-1", receivedOn = World.Day(0) });

        // Not findable until approved.
        var search = $"providers/search?categoryId={await _world.ServiceAsync()}&regionId={await _world.CityAsync()}&pageSize=50&sort=jobs&dir=desc";
        Assert.DoesNotContain((await _world.Nobody.GetAsync(search)).Items(), p => p.Id() == professional.ProviderId);
        await admin.PostAsync(decision, new { decision = "approve" });
        var found = Assert.Single((await _world.Nobody.GetAsync(search)).Items(), p => p.Id() == professional.ProviderId);
        Assert.Equal(professional.ServiceId, found.Id("providerServiceId"));

        // A new customer books; nobody sees a phone number or the exact address before the booking is confirmed.
        var customer = await _world.CustomerAsync();
        var booking = await World.BookAsync(customer, professional);
        var requested = await professional.User.GetAsync($"bookings/{booking}");
        Assert.Equal("requested", requested.Text("status"));
        Assert.True(requested.IsEmpty("customerPhone"));
        Assert.True(requested.IsEmpty("addressLine"));
        Assert.True((await customer.User.GetAsync($"bookings/{booking}")).IsEmpty("providerPhone"));

        await professional.User.PostAsync($"bookings/{booking}/accept", new { timeSlot = "10-12" });
        var confirmed = await professional.User.GetAsync($"bookings/{booking}");
        Assert.Equal("confirmed", confirmed.Text("status"));
        Assert.False(confirmed.IsEmpty("customerPhone"));
        Assert.Contains("Test House 9", confirmed.Text("addressLine"), StringComparison.Ordinal);
        Assert.True(confirmed.IsEmpty("completionCode")); // only the customer has it
        Assert.False((await customer.User.GetAsync($"bookings/{booking}")).IsEmpty("providerPhone"));

        // Extra work is quoted and accepted, then the work starts and is finished with the customer's code.
        await professional.User.PostAsync($"bookings/{booking}/start");
        await professional.User.PostAsync($"bookings/{booking}/quotation", new { amountPaise = 1000_00, includesMaterial = true, notes = "Second hinge" });
        await customer.User.PostAsync($"bookings/{booking}/quotation/answer", new { accept = true });
        var code = (await customer.User.GetAsync($"bookings/{booking}")).Text("completionCode")!;
        await professional.User.RefusedAsync(HttpStatusCode.BadRequest, "booking.wrong_code", $"bookings/{booking}/complete",
            new { code = code == "0000" ? "0001" : "0000" });
        await professional.User.PostAsync($"bookings/{booking}/complete", new { code });

        var completed = await customer.User.GetAsync($"bookings/{booking}");
        Assert.Equal("completed", completed.Text("status"));
        Assert.Equal(200_00, completed.Paise("visitChargePaise"));
        Assert.Equal(6200_00, completed.Paise("totalPaise")); // 5,000 + 1,000 extra + 200 visit

        // The customer pays in two parts and confirms; more than the total is refused.
        var payments = $"bookings/{booking}/payments";
        await professional.User.PostAsync(payments, new { amountPaise = 6000_00, method = "upi" });
        await professional.User.RefusedAsync(HttpStatusCode.BadRequest, "booking.payment_too_large", payments, new { amountPaise = 200_01, method = "cash" });
        await professional.User.PostAsync(payments, new { amountPaise = 200_00, method = "cash" });
        foreach (var payment in (await customer.User.GetAsync($"bookings/{booking}")).GetProperty("payments").EnumerateArray())
        {
            await customer.User.PostAsync($"{payments}/{payment.Id()}/answer", new { confirm = true });
        }

        Assert.Equal(6200_00, (await customer.User.GetAsync($"bookings/{booking}")).Paise("paidPaise"));

        // The platform fee: 5% of the work (6,000), without the visit charge.
        Assert.Equal(300_00, (await professional.User.GetAsync("me/provider/commission")).Paise("balancePaise"));
        var ledger = $"admin/providers/{professional.ProviderId}/commission";
        Assert.Equal(300_00, (await admin.GetAsync(ledger)).Paise("balancePaise"));
        await admin.PostAsync($"{ledger}/payments", new { amountPaise = 300_00, method = "upi", reference = "TEST-2", paidOn = World.Day(0) });
        Assert.Equal(0, (await professional.User.GetAsync("me/provider/commission")).Paise("balancePaise"));

        // The customer reviews once; the public page shows the review and the new rating.
        await customer.User.PostAsync($"bookings/{booking}/review", new { rating = 4, comment = "Good test work" });
        await customer.User.RefusedAsync(HttpStatusCode.Conflict, "review.already_reviewed", $"bookings/{booking}/review", new { rating = 5 });
        var review = Assert.Single((await _world.Nobody.GetAsync($"providers/{professional.ProviderId}/reviews")).Items());
        Assert.Equal(4, review.GetProperty("rating").GetInt32());
        var rated = Assert.Single((await _world.Nobody.GetAsync(search)).Items(), p => p.Id() == professional.ProviderId);
        Assert.Equal(4m, rated.GetProperty("ratingAvg").GetDecimal());
        Assert.Equal(1, rated.GetProperty("completedJobsCount").GetInt32());
    }

    [Fact]
    public async Task A_business_sends_a_confirmed_worker_who_starts_with_the_customers_code()
    {
        var business = await _world.ProfessionalAsync(business: true);
        var customer = await _world.CustomerAsync();
        var booking = await World.BookAsync(customer, business);
        await business.User.PostAsync($"bookings/{booking}/accept", new { timeSlot = "10-12" });

        await business.User.RefusedAsync(HttpStatusCode.Conflict, "booking.worker_not_confirmed", $"bookings/{booking}/start", new { code = "0000" });
        await business.User.PutAsync($"bookings/{booking}/worker", new { name = "Test Worker", phone = World.NewPhone() });
        await customer.User.PostAsync($"bookings/{booking}/worker/answer", new { confirm = false, note = "Someone else please" });
        await business.User.PutAsync($"bookings/{booking}/worker", new { name = "Second Worker", phone = World.NewPhone() });
        await customer.User.PostAsync($"bookings/{booking}/worker/answer", new { confirm = true });

        var mine = await customer.User.GetAsync($"bookings/{booking}");
        Assert.Equal("Second Worker", mine.GetProperty("worker").Text("name"));
        var startCode = mine.Text("startCode")!;
        Assert.True((await business.User.GetAsync($"bookings/{booking}")).IsEmpty("startCode"));
        await business.User.RefusedAsync(HttpStatusCode.BadRequest, "booking.wrong_start_code", $"bookings/{booking}/start",
            new { code = startCode == "0000" ? "0001" : "0000" });
        await business.User.PostAsync($"bookings/{booking}/start", new { code = startCode });
        await business.User.PostAsync($"bookings/{booking}/complete", new { code = mine.Text("completionCode") });

        // The business rate: 4% of 5,000.
        Assert.Equal(200_00, (await business.User.GetAsync("me/provider/commission")).Paise("balancePaise"));
    }
}
