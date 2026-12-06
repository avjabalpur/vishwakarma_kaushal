using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Domain.Verification;

/// <summary>
/// Lifecycle of a provider's verification application (database values in snake_case).
///   draft → submitted → under_review → approved | rejected | changes_requested
///   changes_requested → submitted (provider fixes and resubmits)
/// The rules live here so no endpoint or admin screen can skip a step.
/// </summary>
public static class ApplicationStatus
{
    public const string Draft = "draft";
    public const string Submitted = "submitted";
    public const string UnderReview = "under_review";
    public const string ChangesRequested = "changes_requested";
    public const string Approved = "approved";
    public const string Rejected = "rejected";
    public const string Withdrawn = "withdrawn";

    /// <summary>The provider can still edit their details and documents.</summary>
    public static bool IsEditable(string status) => status is Draft or ChangesRequested;

    public static bool IsOpen(string status) => status is Draft or Submitted or UnderReview or ChangesRequested;

    public static bool AwaitsDecision(string status) => status is Submitted or UnderReview;

    public static Result CanSubmit(string status) =>
        IsEditable(status) ? Result.Success() : VerificationErrors.NotEditable;

    public static Result CanDecide(string status) =>
        AwaitsDecision(status) ? Result.Success() : VerificationErrors.NotAwaitingDecision;
}

public static class VerificationErrors
{
    public static readonly Error NotEditable =
        Error.Conflict("verification.not_editable", "This application is with the review team and can't be changed now.");

    public static readonly Error NotAwaitingDecision =
        Error.Conflict("verification.not_awaiting_decision", "Only submitted applications can be approved, rejected or sent back.");

    public static readonly Error ReasonRequired =
        Error.Validation("verification.reason_required", "Please write a reason (at least 5 characters) for the professional.");

    public static readonly Error ApplicationNotFound = Error.NotFound("verification.application_not_found", "Application not found.");

    public static readonly Error DocumentNotFound = Error.NotFound("verification.document_not_found", "Document not found.");

    public static readonly Error JoiningFeeRequired = Error.Conflict(
        "verification.joining_fee_required",
        "Record the joining fee as received or waived before approving (Settings: fee must be received before approval).");
}
