using System.Text.RegularExpressions;
using VishwakarmaKaushal.Application.Admin.Abstractions;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Admin;

public sealed record CategoryInput(Guid? ParentId, string? Slug, string? Icon, int? SortOrder, bool? IsActive, string? NameEn, string? NameHi,
    bool? HindiReviewed = null);

/// <summary>
/// Trades (top level) and services (one level below). Hindi counts as reviewed when an admin enters or changes it, or
/// confirms it as it is; other edits leave a draft a draft.
/// </summary>
public sealed partial class AdminCategoryCommands(IAdminWriteRepository repository, IAuditLog audit, IUnitOfWork unitOfWork, ICurrentUser currentUser, IClock clock)
{
    public async Task<Result<Guid>> CreateAsync(CategoryInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var adminId = currentUser.RequireUserId();
        if (!IsValid(input.Slug, input.NameEn, input.NameHi))
        {
            return AdminErrors.InvalidCategory;
        }

        if (input.ParentId is { } parentId)
        {
            var parent = await repository.GetCategoryAsync(parentId, ct).ConfigureAwait(false);
            if (parent is null || parent.ParentId is not null)
            {
                return AdminErrors.InvalidCategoryParent;
            }
        }

        var slug = input.Slug!.Trim();
        if (await repository.CategorySlugExistsAsync(slug, ct).ConfigureAwait(false))
        {
            return AdminErrors.CategorySlugExists;
        }

        var category = new AdminCategory(Guid.CreateVersion7(clock.UtcNow), input.ParentId, slug, Clean(input.Icon),
            input.SortOrder ?? 0, input.IsActive ?? true, input.NameEn!.Trim(), input.NameHi!.Trim(), HindiReviewed: true);

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.CreateCategoryAsync(category, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "category.created", "category", category.Id, new { slug, category.NameEn }), ct)
            .ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return category.Id;
    }

    public async Task<Result> UpdateAsync(Guid id, CategoryInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var adminId = currentUser.RequireUserId();
        var existing = await repository.GetCategoryAsync(id, ct).ConfigureAwait(false);
        if (existing is null)
        {
            return AdminErrors.CategoryNotFound;
        }

        var updated = existing with
        {
            NameEn = input.NameEn?.Trim() ?? existing.NameEn,
            NameHi = input.NameHi?.Trim() ?? existing.NameHi,
            Icon = input.Icon is null ? existing.Icon : Clean(input.Icon),
            SortOrder = input.SortOrder ?? existing.SortOrder,
            IsActive = input.IsActive ?? existing.IsActive,
            HindiReviewed = existing.HindiReviewed || input.HindiReviewed == true,
        };
        if (updated.NameHi != existing.NameHi) updated = updated with { HindiReviewed = true };

        if (!IsValid(updated.Slug, updated.NameEn, updated.NameHi))
        {
            return AdminErrors.InvalidCategory;
        }

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.UpdateCategoryAsync(updated, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "category.updated", "category", id,
            new { updated.NameEn, updated.NameHi, updated.HindiReviewed, updated.IsActive, updated.SortOrder }), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    private static bool IsValid(string? slug, string? nameEn, string? nameHi) =>
        slug is not null && Slug().IsMatch(slug.Trim()) && slug.Trim().Length <= 60
        && !string.IsNullOrWhiteSpace(nameEn) && nameEn.Trim().Length <= 120
        && !string.IsNullOrWhiteSpace(nameHi) && nameHi.Trim().Length <= 120;

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex Slug();
}
