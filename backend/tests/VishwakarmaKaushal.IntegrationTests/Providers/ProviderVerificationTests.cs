using System.Net;
using VishwakarmaKaushal.IntegrationTests.Infrastructure;

namespace VishwakarmaKaushal.IntegrationTests.Providers;

public sealed class ProviderVerificationTests(ApiFactory factory)
{
    private readonly World _world = new(factory);

    private static async Task<string?> StatusAsync(Professional p) =>
        (await p.User.GetAsync("me/provider/onboarding")).GetProperty("application").Text("status");

    private static async Task<string?> ProfileStatusAsync(Professional p) =>
        (await p.User.GetAsync("me/provider/onboarding")).GetProperty("profile").Text("status");

    [Fact]
    public async Task An_incomplete_application_cannot_be_sent()
    {
        var user = await _world.SignInAsync();
        await user.PostAsync("me/provider/start", new { displayName = "Test Professional" });

        await user.RefusedAsync(HttpStatusCode.Conflict, "provider.already_started", "me/provider/start", new { displayName = "Again" });
        await user.RefusedAsync(HttpStatusCode.BadRequest, "provider.incomplete", "me/provider/application/submit");
    }

    [Fact]
    public async Task Documents_need_consent_and_a_real_picture_or_pdf()
    {
        var user = await _world.SignInAsync();
        await user.PostAsync("me/provider/start", new { displayName = "Test Professional" });

        await user.RefusedAsync(HttpStatusCode.BadRequest, "provider.consent_required", "me/provider/application/documents",
            await _world.DocumentAsync(consent: false));
        await user.RefusedAsync(HttpStatusCode.BadRequest, "provider.invalid_document", "me/provider/application/documents",
            await _world.DocumentAsync(content: "MZ renamed program"u8.ToArray()));
    }

    [Fact]
    public async Task An_application_is_sent_back_fixed_refused_and_made_again()
    {
        var applicant = await _world.ApplicantAsync();
        Assert.Equal("submitted", await StatusAsync(applicant));
        await applicant.User.RefusedAsync(HttpStatusCode.Conflict, "verification.not_editable", HttpMethod.Put,
            "me/provider/application/community", new { subCommunity = "Changed" });

        var admin = await _world.AdminAsync();
        var decision = $"admin/verification/applications/{applicant.ApplicationId}/decision";
        await admin.RefusedAsync(HttpStatusCode.BadRequest, "verification.reason_required", decision, new { decision = "request_changes" });
        await admin.PostAsync(decision, new { decision = "request_changes", reason = "Please add your samaj" });
        Assert.Equal("changes_requested", await StatusAsync(applicant));

        await applicant.User.PutAsync("me/provider/application/community", new { subCommunity = "Changed", samajName = "Test Samaj" });
        await applicant.User.PostAsync("me/provider/application/submit");
        await admin.PostAsync(decision, new { decision = "reject", reason = "Not eligible (test)" });
        await admin.RefusedAsync(HttpStatusCode.Conflict, "verification.not_awaiting_decision", decision, new { decision = "approve" });

        // The new application starts empty: community details and documents are given again.
        await applicant.User.PostAsync("me/provider/application/reapply");
        await applicant.User.RefusedAsync(HttpStatusCode.BadRequest, "provider.incomplete", "me/provider/application/submit");
        await applicant.User.PutAsync("me/provider/application/community", new { subCommunity = "Test" });
        await applicant.User.PostAsync("me/provider/application/documents", await _world.DocumentAsync());
        await applicant.User.PostAsync("me/provider/application/submit");
        var again = (await applicant.User.GetAsync("me/provider/onboarding")).GetProperty("application");
        Assert.NotEqual(applicant.ApplicationId, again.Id());
        await admin.PostAsync($"admin/verification/applications/{again.Id()}/decision", new { decision = "approve" });
        Assert.Equal("approved", await ProfileStatusAsync(applicant));
    }

    [Theory]
    [InlineData("received", 0L)]
    [InlineData("received", null)]
    [InlineData("paid", 999_00L)]
    public async Task A_joining_fee_that_makes_no_sense_is_refused(string status, long? amountPaise)
    {
        var applicant = await _world.ApplicantAsync();

        await (await _world.AdminAsync()).RefusedAsync(HttpStatusCode.BadRequest, "admin.invalid_joining_fee", HttpMethod.Put,
            $"admin/providers/{applicant.ProviderId}/joining-fee", new { status, amountPaise, method = "upi", receivedOn = World.Day(0) });
    }

    [Fact]
    public async Task A_waived_joining_fee_allows_the_approval()
    {
        await using var on = await _world.SettingAsync("provider.joining_fee.enabled", true);
        await using var amount = await _world.SettingAsync("provider.joining_fee.amount_paise", 999_00);
        await using var first = await _world.SettingAsync("provider.joining_fee.required_before_approval", true);
        var applicant = await _world.ApplicantAsync();

        await (await _world.AdminAsync()).PutAsync($"admin/providers/{applicant.ProviderId}/joining-fee", new { status = "waived", note = "Test waiver" });
        await _world.DecideAsync(applicant, "approve");

        Assert.Equal("approved", await ProfileStatusAsync(applicant));
    }

    [Fact]
    public async Task A_document_is_seen_only_by_its_owner_and_reviewers()
    {
        var applicant = await _world.ApplicantAsync();
        var document = (await applicant.User.GetAsync("me/provider/onboarding")).GetProperty("documents")[0].Id();
        var path = $"me/provider/application/documents/{document}";

        await applicant.User.GetAsync(path);
        await (await _world.ApplicantAsync()).User.RefusedAsync(HttpStatusCode.NotFound, null, HttpMethod.Get, path);
        await _world.Nobody.RefusedAsync(HttpStatusCode.Unauthorized, null, HttpMethod.Get, path);
        await (await _world.CustomerAsync()).User.RefusedAsync(HttpStatusCode.Forbidden, null, HttpMethod.Get,
            $"admin/verification/applications/{applicant.ApplicationId}");
    }

    [Fact]
    public async Task After_approval_the_visit_charge_changes_only_through_a_request()
    {
        var professional = await _world.ProfessionalAsync(visitFeePaise: 200_00);

        await professional.User.RefusedAsync(HttpStatusCode.Conflict, "provider.visit_fee_locked", HttpMethod.Put, "me/provider/visit-fee",
            new { visitFeePaise = 300_00 });
        await professional.User.PostAsync("me/provider/visit-fee-request", new { visitFeePaise = 300_00, reason = "Fuel costs more" });
        await professional.User.RefusedAsync(HttpStatusCode.Conflict, "provider.visit_fee_request_pending", "me/provider/visit-fee-request",
            new { visitFeePaise = 350_00, reason = "Fuel costs more" });
    }
}
