using System.Text.RegularExpressions;
using VishwakarmaKaushal.Application.Admin.Abstractions;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Admin;

/// <summary>Create: Category, NameEn and NameHi are required. Update: send only the fields to change.</summary>
public sealed record EvidenceTypeInput(
    string? Category, bool? IsRequired, bool? IsActive, int? SortOrder, string? NameEn, string? NameHi, string? HelpEn, string? HelpHi,
    bool? HindiReviewed = null);

/// <summary>
/// The documents professionals upload for verification. Which ones are required is data (CLAUDE.md); locked types
/// (the full Aadhaar card) always stay required and active. Changes apply to applications submitted afterwards.
/// </summary>
public sealed partial class AdminEvidenceTypeCommands(IAdminWriteRepository repository, IAuditLog audit, IUnitOfWork unitOfWork, ICurrentUser currentUser, IClock clock)
{
    private static readonly HashSet<string> Categories = new(StringComparer.Ordinal) { "identity", "community", "skill", "business" };

    public async Task<Result<Guid>> CreateAsync(EvidenceTypeInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var adminId = currentUser.RequireUserId();
        var type = new AdminEvidenceType(Guid.CreateVersion7(clock.UtcNow), CodeOf(input.NameEn), input.Category ?? "",
            input.IsRequired ?? false, input.IsActive ?? true, IsLocked: false, input.SortOrder ?? 100,
            input.NameEn?.Trim() ?? "", input.NameHi?.Trim() ?? "", Clean(input.HelpEn), Clean(input.HelpHi), HindiReviewed: true, 0);
        if (!IsValid(type)) return AdminErrors.InvalidEvidenceType;
        if (await repository.EvidenceTypeCodeExistsAsync(type.Code, ct).ConfigureAwait(false)) return AdminErrors.EvidenceTypeExists;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.CreateEvidenceTypeAsync(type, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "evidence_type.created", "evidence_type", type.Id,
            new { type.Code, type.Category, type.IsRequired, type.NameEn }), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return type.Id;
    }

    public async Task<Result> UpdateAsync(Guid id, EvidenceTypeInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var adminId = currentUser.RequireUserId();
        var existing = await repository.GetEvidenceTypeAsync(id, ct).ConfigureAwait(false);
        if (existing is null) return AdminErrors.EvidenceTypeNotFound;

        var updated = existing with
        {
            Category = input.Category ?? existing.Category,
            IsRequired = input.IsRequired ?? existing.IsRequired,
            IsActive = input.IsActive ?? existing.IsActive,
            SortOrder = input.SortOrder ?? existing.SortOrder,
            NameEn = input.NameEn?.Trim() ?? existing.NameEn,
            NameHi = input.NameHi?.Trim() ?? existing.NameHi,
            HelpEn = input.HelpEn is null ? existing.HelpEn : Clean(input.HelpEn),
            HelpHi = input.HelpHi is null ? existing.HelpHi : Clean(input.HelpHi),
            HindiReviewed = existing.HindiReviewed || input.HindiReviewed == true,
        };
        if (updated.NameHi != existing.NameHi || updated.HelpHi != existing.HelpHi) updated = updated with { HindiReviewed = true };
        if (existing.IsLocked && (!updated.IsRequired || !updated.IsActive)) return AdminErrors.EvidenceTypeLocked;
        if (!IsValid(updated)) return AdminErrors.InvalidEvidenceType;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.UpdateEvidenceTypeAsync(updated, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "evidence_type.updated", "evidence_type", id, new
        {
            existing.Code,
            Old = new { existing.Category, existing.IsRequired, existing.IsActive, existing.SortOrder, existing.NameEn, existing.NameHi, existing.HindiReviewed },
            New = new { updated.Category, updated.IsRequired, updated.IsActive, updated.SortOrder, updated.NameEn, updated.NameHi, updated.HindiReviewed },
        }), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    private static bool IsValid(AdminEvidenceType t) =>
        Categories.Contains(t.Category)
        && t.Code.Length is >= 2 and <= 60
        && t.NameEn.Length is >= 1 and <= 120
        && t.NameHi.Length is >= 1 and <= 120
        && t.HelpEn?.Length is null or <= 500
        && t.HelpHi?.Length is null or <= 500
        && t.SortOrder is >= 0 and <= 10000;

    /// <summary>"Samaj Certificate" → "samaj_certificate".</summary>
    private static string CodeOf(string? name) => NonCode().Replace((name ?? string.Empty).Trim().ToLowerInvariant(), "_").Trim('_');

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonCode();
}
