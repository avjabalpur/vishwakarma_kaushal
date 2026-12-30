using VishwakarmaKaushal.Application.Admin.Abstractions;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Domain.Common;
using VishwakarmaKaushal.Domain.Providers;

namespace VishwakarmaKaushal.Application.Admin;

/// <summary>Received: amount, method and date are required. Waived: only an optional note.</summary>
public sealed record JoiningFeeInput(string? Status, long? AmountPaise, string? Method, string? Reference, DateOnly? ReceivedOn, string? Note);

/// <summary>
/// AccountType: individual or business. For a business: BusinessName, TeamSizeBand and TermsConfirmed (the owner
/// accepted responsibility for the workers they send). Reason: why, kept in the audit log and shown to the professional.
/// </summary>
public sealed record AccountTypeChangeInput(string? AccountType, string? BusinessName, string? TeamSizeBand, bool TermsConfirmed, string? Reason);

/// <summary>Sent: sent date. Delivered: sent and delivery dates.</summary>
public sealed record WelcomeKitInput(string? Status, DateOnly? SentOn, DateOnly? DeliveredOn, string? Note);

/// <summary>
/// Admin actions on a professional: suspend / reactivate (the professional is notified with the reason), and the
/// joining fee and welcome kit records. Every action is audited.
/// </summary>
public sealed class AdminProviderCommands(
    IAdminWriteRepository repository,
    INotificationWriter notifications,
    IAuditLog audit,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    /// <summary>The platform started in 2026: an earlier fee or kit date is a typing mistake.</summary>
    private static readonly DateOnly EarliestRecordDate = new(2026, 1, 1);

    private static readonly HashSet<string> FeeMethods = new(StringComparer.Ordinal) { "cash", "upi", "bank_transfer", "cheque", "other" };

    /// <summary>Hides an approved professional from customers and stops new work. Existing bookings are kept.</summary>
    public async Task<Result> SuspendAsync(Guid providerId, string? reason, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        var text = reason?.Trim() ?? string.Empty;
        if (text.Length is < 5 or > 500) return AdminErrors.SuspensionReasonRequired;

        var provider = await repository.GetProviderStatusAsync(providerId, ct).ConfigureAwait(false);
        if (provider is null) return AdminErrors.ProviderNotFound;
        if (provider.Value.Status != "approved") return AdminErrors.ProviderNotApproved;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.SuspendProviderAsync(providerId, text, clock.UtcNow, ct).ConfigureAwait(false);
        await notifications.AddAsync(provider.Value.UserId, "provider.suspended", new { reason = text }, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "provider.suspended", "provider", providerId, new { reason = text }), ct)
            .ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>
    /// Confirms (or removes) the PM Vishwakarma certificate after an admin has checked the uploaded document. Confirmed
    /// professionals are shown first in search with a badge.
    /// </summary>
    public async Task<Result> SetPmVishwakarmaAsync(Guid providerId, bool verified, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        if (await repository.GetProviderStatusAsync(providerId, ct).ConfigureAwait(false) is null) return AdminErrors.ProviderNotFound;
        if (verified && !await repository.HasPmVishwakarmaCertificateAsync(providerId, ct).ConfigureAwait(false))
        {
            return AdminErrors.PmVishwakarmaCertificateMissing;
        }

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.SetPmVishwakarmaAsync(providerId, verified ? adminId : null, verified ? clock.UtcNow : null, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin",
            verified ? "provider.pm_vishwakarma_verified" : "provider.pm_vishwakarma_removed", "provider", providerId), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>
    /// Switches an approved (or any) professional between individual and business (docs/architecture/business-accounts.md).
    /// Ratings, reviews, documents and past bookings stay. Bookings already confirmed keep the flow they started with:
    /// switching to business adds no worker step or start code to them; switching to individual removes their start codes.
    /// The professional is notified and the change is audited with the old and new values.
    /// </summary>
    public async Task<Result> ChangeAccountTypeAsync(Guid providerId, AccountTypeChangeInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var adminId = currentUser.RequireUserId();
        var reason = input.Reason?.Trim() ?? "";
        var name = string.IsNullOrWhiteSpace(input.BusinessName) ? null : input.BusinessName.Trim();
        var toBusiness = input.AccountType == AccountTypes.Business;
        if (input.AccountType is null || !AccountTypes.All.Contains(input.AccountType) || reason.Length is < 5 or > 500
            || (toBusiness && (name is not { Length: >= 2 and <= 120 } || input.TeamSizeBand is null
                || !TeamSizeBands.All.Contains(input.TeamSizeBand) || !input.TermsConfirmed)))
        {
            return AdminErrors.InvalidAccountTypeChange;
        }

        var provider = await repository.GetProviderStatusAsync(providerId, ct).ConfigureAwait(false);
        var current = await repository.GetAccountTypeAsync(providerId, ct).ConfigureAwait(false);
        if (provider is null || current is null) return AdminErrors.ProviderNotFound;
        if (current.Value.AccountType == input.AccountType) return AdminErrors.InvalidAccountTypeChange;

        var band = toBusiness ? input.TeamSizeBand : null;
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.ChangeAccountTypeAsync(providerId, input.AccountType, toBusiness ? name : null, band, clock.UtcNow, ct).ConfigureAwait(false);
        await notifications.AddAsync(provider.Value.UserId, "provider.account_type_changed", new { accountType = input.AccountType, reason }, ct)
            .ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "provider.account_type_changed", "provider", providerId, new
        {
            reason,
            from = new { accountType = current.Value.AccountType, businessName = current.Value.BusinessName, teamSizeBand = current.Value.TeamSizeBand },
            to = new { accountType = input.AccountType, businessName = toBusiness ? name : current.Value.BusinessName, teamSizeBand = band },
        }), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>
    /// Answers a professional's request to switch individual ⇄ business. Approving applies the switch exactly as
    /// <see cref="ChangeAccountTypeAsync"/> does (the professional accepted the business terms in the request); rejecting
    /// needs a reason. The professional is notified either way and the decision is audited.
    /// </summary>
    public async Task<Result> DecideAccountTypeRequestAsync(Guid requestId, bool approve, string? reason, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        var text = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (text is { Length: > 500 } || (!approve && text is not { Length: >= 5 })) return AdminErrors.AccountTypeRequestReasonRequired;

        var now = clock.UtcNow;
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var request = await repository.LockAccountTypeRequestAsync(requestId, ct).ConfigureAwait(false);
        if (request is null) return AdminErrors.AccountTypeRequestNotFound;
        if (request.Status != "pending") return AdminErrors.AccountTypeRequestDecided;

        var current = await repository.GetAccountTypeAsync(request.ProviderId, ct).ConfigureAwait(false);
        if (current is null) return AdminErrors.ProviderNotFound;

        if (approve && current.Value.AccountType != request.RequestedType)
        {
            await repository.ChangeAccountTypeAsync(request.ProviderId, request.RequestedType, request.BusinessName, request.TeamSizeBand, now, ct)
                .ConfigureAwait(false);
        }

        await repository.DecideAccountTypeRequestAsync(requestId, approve, adminId, text, now, ct).ConfigureAwait(false);
        await notifications.AddAsync(request.ProviderUserId,
            approve ? "provider.account_type_request_approved" : "provider.account_type_request_rejected",
            new { accountType = request.RequestedType, reason = text }, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin",
            approve ? "provider.account_type_request_approved" : "provider.account_type_request_rejected", "provider", request.ProviderId, new
            {
                requestId,
                reason = text,
                from = new { accountType = current.Value.AccountType, businessName = current.Value.BusinessName, teamSizeBand = current.Value.TeamSizeBand },
                requested = new { accountType = request.RequestedType, businessName = request.BusinessName, teamSizeBand = request.TeamSizeBand },
            }), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>
    /// Answers a professional's request to change the visit charge. Approving sets the new charge for new bookings (booked
    /// ones keep theirs); rejecting needs a reason. The professional is notified either way and the decision is audited
    /// with the old and new charge.
    /// </summary>
    public async Task<Result> DecideVisitFeeRequestAsync(Guid requestId, bool approve, string? reason, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        var text = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (text is { Length: > 500 } || (!approve && text is not { Length: >= 5 })) return AdminErrors.AccountTypeRequestReasonRequired;

        var now = clock.UtcNow;
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var request = await repository.LockVisitFeeRequestAsync(requestId, ct).ConfigureAwait(false);
        if (request is null) return AdminErrors.VisitFeeRequestNotFound;
        if (request.Status != "pending") return AdminErrors.VisitFeeRequestDecided;

        await repository.DecideVisitFeeRequestAsync(request, approve, adminId, text, now, ct).ConfigureAwait(false);
        await notifications.AddAsync(request.ProviderUserId,
            approve ? "provider.visit_fee_request_approved" : "provider.visit_fee_request_rejected",
            new { visitFeePaise = request.VisitFeePaise, waivedAbovePaise = request.WaivedAbovePaise, reason = text }, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin",
            approve ? "provider.visit_fee_request_approved" : "provider.visit_fee_request_rejected", "provider", request.ProviderId, new
            {
                requestId,
                reason = text,
                from = new { visitFeePaise = request.CurrentVisitFeePaise, waivedAbovePaise = request.CurrentWaivedAbovePaise },
                requested = new { visitFeePaise = request.VisitFeePaise, waivedAbovePaise = request.WaivedAbovePaise },
            }), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>
    /// Changes a professional's visit charge directly (null: free visits), with a reason the professional sees. Refused
    /// while they have a request waiting (answer it instead). New bookings use the new charge; booked ones keep theirs.
    /// Audited with the old and new charge.
    /// </summary>
    public async Task<Result> ChangeVisitFeeAsync(Guid providerId, long? visitFeePaise, long? waivedAbovePaise, string? reason,
        CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        var text = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (!VisitFee.IsValid(visitFeePaise, waivedAbovePaise) || text is not { Length: >= 5 and <= 500 }) return AdminErrors.InvalidVisitFeeChange;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var current = await repository.LockVisitFeeAsync(providerId, ct).ConfigureAwait(false);
        if (current is null) return AdminErrors.ProviderNotFound;
        if (current.Value.RequestWaiting) return AdminErrors.VisitFeeRequestWaiting;
        if (current.Value.VisitFeePaise == visitFeePaise && current.Value.WaivedAbovePaise == waivedAbovePaise) return AdminErrors.InvalidVisitFeeChange;

        await repository.SetVisitFeeAsync(providerId, visitFeePaise, waivedAbovePaise, ct).ConfigureAwait(false);
        await notifications.AddAsync(current.Value.UserId, "provider.visit_fee_changed",
            new { visitFeePaise, waivedAbovePaise, reason = text }, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "provider.visit_fee_changed", "provider", providerId, new
        {
            reason = text,
            from = new { visitFeePaise = current.Value.VisitFeePaise, waivedAbovePaise = current.Value.WaivedAbovePaise },
            to = new { visitFeePaise, waivedAbovePaise },
        }), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    public async Task<Result> ReactivateAsync(Guid providerId, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        var provider = await repository.GetProviderStatusAsync(providerId, ct).ConfigureAwait(false);
        if (provider is null) return AdminErrors.ProviderNotFound;
        if (provider.Value.Status != "suspended") return AdminErrors.ProviderNotSuspended;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.ReactivateProviderAsync(providerId, ct).ConfigureAwait(false);
        await notifications.AddAsync(provider.Value.UserId, "provider.reactivated", new { }, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "provider.reactivated", "provider", providerId), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>Records the joining fee as received (cash, UPI …, entered by hand) or waived.</summary>
    public async Task<Result> RecordJoiningFeeAsync(Guid providerId, JoiningFeeInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var adminId = currentUser.RequireUserId();
        var fee = input with { Reference = Clean(input.Reference), Note = Clean(input.Note) };
        var received = fee.Status == "received";
        var valid = fee.Status is "received" or "waived"
            && fee.Reference?.Length is null or <= 100
            && fee.Note?.Length is null or <= 500
            && (!received || (fee.AmountPaise is > 0 and <= 100_000_000
                              && fee.Method is not null && FeeMethods.Contains(fee.Method)
                              && fee.ReceivedOn is { } on && on >= EarliestRecordDate && on <= Tomorrow()));
        if (!valid) return AdminErrors.InvalidJoiningFee;
        if (!received) fee = fee with { AmountPaise = null, Method = null, Reference = null, ReceivedOn = null };

        var provider = await repository.GetProviderStatusAsync(providerId, ct).ConfigureAwait(false);
        if (provider is null) return AdminErrors.ProviderNotFound;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.UpsertJoiningFeeAsync(providerId, fee, adminId, clock.UtcNow, ct).ConfigureAwait(false);
        await notifications.AddAsync(provider.Value.UserId, received ? "provider.joining_fee_received" : "provider.joining_fee_waived",
            new { fee.AmountPaise }, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "provider.joining_fee_recorded", "provider", providerId,
            new { fee.Status, fee.AmountPaise, fee.Method, fee.Reference, fee.ReceivedOn }), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>Removes the record (e.g. entered by mistake); the fee counts as pending again.</summary>
    public Task<Result> ClearJoiningFeeAsync(Guid providerId, CancellationToken ct) =>
        ClearAsync(providerId, repository.DeleteJoiningFeeAsync, "provider.joining_fee_cleared", ct);

    public async Task<Result> RecordWelcomeKitAsync(Guid providerId, WelcomeKitInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var adminId = currentUser.RequireUserId();
        var kit = input with { Note = Clean(input.Note) };
        var valid = kit.Status is "sent" or "delivered"
            && kit.SentOn is { } sent && sent >= EarliestRecordDate && sent <= Tomorrow()
            && kit.Note?.Length is null or <= 500
            && (kit.Status == "sent"
                ? kit.DeliveredOn is null
                : kit.DeliveredOn is { } delivered && delivered >= sent && delivered <= Tomorrow());
        if (!valid) return AdminErrors.InvalidWelcomeKit;

        var provider = await repository.GetProviderStatusAsync(providerId, ct).ConfigureAwait(false);
        if (provider is null) return AdminErrors.ProviderNotFound;
        if (provider.Value.Status != "approved") return AdminErrors.WelcomeKitNeedsApproval;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.UpsertWelcomeKitAsync(providerId, kit, adminId, clock.UtcNow, ct).ConfigureAwait(false);
        if (kit.Status == "sent")
        {
            await notifications.AddAsync(provider.Value.UserId, "provider.welcome_kit_sent", new { }, ct).ConfigureAwait(false);
        }

        await audit.WriteAsync(new AuditEntry(adminId, "admin", "provider.welcome_kit_recorded", "provider", providerId,
            new { kit.Status, kit.SentOn, kit.DeliveredOn }), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    public Task<Result> ClearWelcomeKitAsync(Guid providerId, CancellationToken ct) =>
        ClearAsync(providerId, repository.DeleteWelcomeKitAsync, "provider.welcome_kit_cleared", ct);

    private async Task<Result> ClearAsync(Guid providerId, Func<Guid, CancellationToken, Task> delete, string action, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        if (await repository.GetProviderStatusAsync(providerId, ct).ConfigureAwait(false) is null) return AdminErrors.ProviderNotFound;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await delete(providerId, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", action, "provider", providerId), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>Latest allowed date: India is ahead of UTC, so "today" there can be tomorrow in UTC.</summary>
    private DateOnly Tomorrow() => DateOnly.FromDateTime(clock.UtcNow.UtcDateTime).AddDays(1);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
