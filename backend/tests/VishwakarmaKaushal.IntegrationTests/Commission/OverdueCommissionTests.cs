using System.Net;
using Microsoft.Extensions.DependencyInjection;
using VishwakarmaKaushal.Application.Commission;
using VishwakarmaKaushal.IntegrationTests.Infrastructure;

namespace VishwakarmaKaushal.IntegrationTests.Commission;

public sealed class OverdueCommissionTests(ApiFactory factory)
{
    private readonly World _world = new(factory);

    /// <summary>What the hourly job runs.</summary>
    private async Task CheckEveryoneAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<CommissionStanding>().CheckAllAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task An_overdue_platform_fee_pauses_new_work_until_it_is_paid()
    {
        var admin = await _world.SuperAdminAsync();
        var professional = await _world.ProfessionalAsync();
        var customer = await _world.CustomerAsync();
        await World.CompleteAsync(customer, professional, await World.BookAsync(customer, professional));
        var accepted = await World.BookAsync(customer, professional, 10);
        await professional.User.PostAsync($"bookings/{accepted}/accept", new { timeSlot = "10-12" });
        var other = await _world.CustomerAsync();

        // On the due date itself (3 days later) nothing is paused.
        using (factory.Clock.MoveForward(TimeSpan.FromDays(3)))
        {
            await CheckEveryoneAsync();
            Assert.False((await professional.User.GetAsync("me/provider/commission")).GetProperty("blocked").GetBoolean());
        }

        using (factory.Clock.MoveForward(TimeSpan.FromDays(4)))
        {
            await CheckEveryoneAsync();
            var summary = await professional.User.GetAsync("me/provider/commission");
            Assert.True(summary.GetProperty("blocked").GetBoolean());
            Assert.Equal(250_00, summary.Paise("overduePaise"));

            // No new work: customers no longer find them. The accepted job goes on.
            Assert.False(await _world.IsFoundAsync(professional));
            await professional.User.PostAsync($"bookings/{accepted}/start");
            await other.User.RefusedAsync(HttpStatusCode.BadRequest, "booking.service_unavailable", "bookings", World.BookingOf(other, professional, 12));

            var payments = $"admin/providers/{professional.ProviderId}/commission/payments";
            await admin.PostAsync(payments, new { amountPaise = 100_00, method = "upi", reference = "TEST-3", paidOn = World.Day(0) });
            Assert.True((await professional.User.GetAsync("me/provider/commission")).GetProperty("blocked").GetBoolean()); // only part is paid

            await admin.PostAsync(payments, new { amountPaise = 150_00, method = "upi", reference = "TEST-4", paidOn = World.Day(0) });
            Assert.False((await professional.User.GetAsync("me/provider/commission")).GetProperty("blocked").GetBoolean());
            Assert.True(await _world.IsFoundAsync(professional));
            await World.BookAsync(other, professional, 12);
        }

        var told = (await professional.User.GetAsync("me/notifications?pageSize=50")).Items().Select(n => n.Text("type")).ToList();
        Assert.Contains("commission.payment_due", told);
        Assert.Contains("commission.blocked", told);
        Assert.Contains("commission.unblocked", told);
    }

    [Fact]
    public async Task A_paused_professional_cannot_accept_a_waiting_request()
    {
        var professional = await _world.ProfessionalAsync();
        var customer = await _world.CustomerAsync();
        await World.CompleteAsync(customer, professional, await World.BookAsync(customer, professional));

        using (factory.Clock.MoveForward(TimeSpan.FromDays(4)))
        {
            var waiting = await World.BookAsync(customer, professional, 10); // sent just before the hourly check
            await CheckEveryoneAsync();
            await professional.User.RefusedAsync(HttpStatusCode.Conflict, "commission.blocked", $"bookings/{waiting}/accept", new { timeSlot = "10-12" });
        }
    }

    [Fact]
    public async Task A_payment_entered_by_mistake_is_reversed_once()
    {
        var admin = await _world.SuperAdminAsync();
        var professional = await _world.ProfessionalAsync();
        var customer = await _world.CustomerAsync();
        await World.CompleteAsync(customer, professional, await World.BookAsync(customer, professional));
        var ledger = $"admin/providers/{professional.ProviderId}/commission";
        await admin.PostAsync($"{ledger}/payments", new { amountPaise = 250_00, method = "cash", paidOn = World.Day(0) });
        var payment = (await admin.GetAsync($"{ledger}/entries")).Items().Single(e => e.Text("kind") == "payment").Id();
        var reversal = new { kind = "reversal", amountPaise = 0, reason = "Entered twice", reversesId = payment };

        await admin.PostAsync($"{ledger}/corrections", reversal);

        Assert.Equal(250_00, (await admin.GetAsync(ledger)).Paise("balancePaise"));
        await admin.RefusedAsync(HttpStatusCode.Conflict, "commission.cannot_reverse", $"{ledger}/corrections", reversal);
    }
}
