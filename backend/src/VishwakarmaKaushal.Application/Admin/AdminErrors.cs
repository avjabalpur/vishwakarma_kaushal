using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Admin;

public static class AdminErrors
{
    public static readonly Error AccountTypeRequestNotFound = Error.NotFound("admin.account_type_request_not_found", "Request not found.");

    public static readonly Error AccountTypeRequestDecided = Error.Conflict(
        "admin.account_type_request_decided", "This request was already answered or withdrawn. Refresh the page.");

    public static readonly Error AccountTypeRequestReasonRequired = Error.Validation(
        "admin.account_type_request_reason", "Give a reason of 5 to 500 characters for a rejection (up to 500 for an approval); the professional sees it.");

    public static readonly Error VisitFeeRequestNotFound = Error.NotFound("admin.visit_fee_request_not_found", "Request not found.");

    public static readonly Error VisitFeeRequestDecided = Error.Conflict(
        "admin.visit_fee_request_decided", "This request was already answered or withdrawn. Refresh the page.");

    public static readonly Error InvalidVisitFeeChange = Error.Validation(
        "admin.visit_fee_invalid",
        "Enter a visit charge different from the current one (₹1 to ₹1,00,000, or empty for free visits; the work amount needs a visit charge) and a reason of 5 to 500 characters.");

    public static readonly Error VisitFeeRequestWaiting = Error.Conflict(
        "admin.visit_fee_request_waiting", "This professional has a visit charge request waiting. Approve or reject it in Visit charge requests first.");

    public static readonly Error InvalidAccountTypeChange = Error.Validation(
        "admin.account_type_invalid",
        "Choose a different account type and give a reason (5-500 characters). For a business, enter the business name (2-120 characters), "
        + "the team size, and confirm the owner accepted responsibility for the workers they send.");

    public static readonly Error UserNotFound = Error.NotFound("admin.user_not_found", "User not found.");

    public static readonly Error UnknownRole = Error.Validation("admin.unknown_role", "One or more roles do not exist.");

    public static readonly Error UnknownPermission = Error.Validation("admin.unknown_permission", "One or more permissions do not exist.");

    public static readonly Error CannotRemoveOwnSuperAdmin = Error.Conflict(
        "admin.cannot_remove_own_super_admin", "You cannot remove your own Super Admin role. Another Super Admin has to do it.");

    public static readonly Error LastSuperAdmin = Error.Conflict(
        "admin.last_super_admin", "This is the last active Super Admin. Make someone else a Super Admin first.");

    public static readonly Error SuperAdminOnly = Error.Forbidden(
        "admin.super_admin_only", "Only a Super Admin can block or unblock an admin.");

    public static readonly Error SuperAdminRoleLocked =
        Error.Conflict("admin.super_admin_role_locked", "The Super Admin role cannot be changed.");

    public static readonly Error ReservedPermission = Error.Validation(
        "admin.reserved_permission", "Managing roles and changing settings are reserved for the Super Admin role.");

    public static readonly Error CannotBlockSelf = Error.Conflict("admin.cannot_block_self", "You cannot block your own account.");

    public static readonly Error RoleNotFound = Error.NotFound("admin.role_not_found", "Role not found.");

    public static readonly Error RoleExists = Error.Conflict("admin.role_exists", "A role with this code already exists.");

    public static readonly Error InvalidRoleCode =
        Error.Validation("admin.invalid_role_code", "Use lowercase letters and underscores only (max 60), e.g. samaj_verifier.");

    public static readonly Error InvalidRoleText =
        Error.Validation("admin.invalid_role_text", "Enter a name of up to 60 characters; the description can have up to 500.");

    public static readonly Error SystemRoleLocked =
        Error.Conflict("admin.system_role_locked", "System roles cannot be deleted, and the admin role's permissions cannot be reduced.");

    public static readonly Error RoleInUse = Error.Conflict("admin.role_in_use", "Remove this role from all users before deleting it.");

    public static readonly Error CategoryNotFound = Error.NotFound("admin.category_not_found", "Category not found.");

    public static readonly Error CategorySlugExists = Error.Conflict("admin.category_slug_exists", "A category with this slug already exists.");

    public static readonly Error InvalidCategory = Error.Validation(
        "admin.invalid_category",
        "Slug must use lowercase letters, digits and hyphens (max 60 characters).");

    public static readonly Error InvalidCategoryNames =
        Error.Validation("admin.invalid_category_names", "Enter both the English and the Hindi name (max 120 characters each).");

    public static readonly Error InvalidCategoryIcon =
        Error.Validation("admin.invalid_category_icon", "The icon name can have up to 60 characters.");

    public static readonly Error InvalidCategoryOrder =
        Error.Validation("admin.invalid_category_order", "The order must be a whole number from 0 to 10000.");

    public static readonly Error ProviderNotFound = Error.NotFound("admin.provider_not_found", "Professional not found.");

    public static readonly Error PmVishwakarmaCertificateMissing = Error.Conflict(
        "admin.pm_vishwakarma_missing", "This professional has not uploaded a PM Vishwakarma certificate or ID card.");

    public static readonly Error ProviderNotApproved =
        Error.Conflict("admin.provider_not_approved", "Only approved professionals can be suspended.");

    public static readonly Error ProviderNotSuspended = Error.Conflict("admin.provider_not_suspended", "This professional is not suspended.");

    public static readonly Error SuspensionReasonRequired =
        Error.Validation("admin.suspension_reason_required", "Give a reason (5-500 characters). The professional will see it.");

    public static readonly Error InvalidJoiningFee = Error.Validation(
        "admin.invalid_joining_fee",
        "Choose received or waived. For received, enter an amount above ₹0, how it was paid and the date (from 2026 on, not in the future).");

    public static readonly Error InvalidWelcomeKit = Error.Validation(
        "admin.invalid_welcome_kit",
        "Choose sent or delivered with a sent date (from 2026 on, not in the future); delivered also needs a delivery date on or after it.");

    public static readonly Error WelcomeKitNeedsApproval =
        Error.Conflict("admin.welcome_kit_needs_approval", "A welcome kit can only be recorded for an approved professional.");

    public static readonly Error EvidenceTypeNotFound = Error.NotFound("admin.evidence_type_not_found", "Document type not found.");

    public static readonly Error EvidenceTypeLocked = Error.Conflict(
        "admin.evidence_type_locked", "This document type is always required and cannot be made optional or turned off.");

    public static readonly Error EvidenceTypeExists = Error.Conflict("admin.evidence_type_exists", "A document type with this name already exists.");

    public static readonly Error InvalidEvidenceType = Error.Validation(
        "admin.invalid_evidence_type",
        "Choose identity, community or skill; English and Hindi names are required (max 120 characters); help texts up to 500 characters.");

    public static readonly Error RegionNotFound = Error.NotFound("admin.region_not_found", "City not found.");

    public static readonly Error InvalidCity = Error.Validation(
        "admin.invalid_city",
        "English and Hindi names are required (max 120 characters), the centre must be in India (latitude 6-38, longitude 68-98) and the service radius 1-200 km.");

    public static readonly Error CityExists = Error.Conflict("admin.city_exists", "This state already has a city with this name.");

    public static readonly Error InvalidRegionStatus =
        Error.Validation("admin.invalid_region_status", "Status must be hidden, onboarding or live.");

    public static readonly Error InvalidRegionServices = Error.Validation(
        "admin.invalid_region_services",
        "Choose all services, or at least one trade or service from the active list.");

    public static readonly Error InvalidCategoryParent =
        Error.Validation("admin.invalid_category_parent", "Services can only be added under a top-level trade.");
}
