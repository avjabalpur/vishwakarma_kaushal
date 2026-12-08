using System.Security.Cryptography;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Promotions;

/// <summary>Scanning a QR code, and admin changes to QR codes (audited as entity_type "promo_link").</summary>
public sealed class PromoLinkCommands(
    IPromoLinkRepository repository,
    IAuditLog audit,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    /// <summary>Letters and digits that are not easily confused when typed from print (no 0/O, 1/I/L).</summary>
    private const string CodeAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    private const int CodeLength = 6;

    /// <summary>Where an active code points now, counting the scan; Unavailable for unknown, paused or out-of-date codes.</summary>
    public async Task<Result<PromoLinkTarget>> ScanAsync(string? code, CancellationToken ct)
    {
        var normalized = code?.Trim().ToUpperInvariant();
        if (normalized is not { Length: CodeLength } || normalized.Any(c => !CodeAlphabet.Contains(c, StringComparison.Ordinal)))
        {
            return PromoLinkErrors.Unavailable;
        }

        var target = await repository.ScanAsync(normalized, clock.UtcNow, ct).ConfigureAwait(false);
        return target is null ? PromoLinkErrors.Unavailable : new PromoLinkTarget(target);
    }

    public async Task<Result<Guid>> CreateAsync(PromoLinkInput input, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        var clean = Validate(input);
        if (clean is null) return PromoLinkErrors.Invalid;

        var code = await NewCodeAsync(ct).ConfigureAwait(false);
        var id = Guid.CreateVersion7(clock.UtcNow);
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.CreateAsync(id, code, clean, adminId, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "promo_link.created", "promo_link", id, new { Code = code, clean.Name, clean.TargetPath }), ct)
            .ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return id;
    }

    /// <summary>Changes name, target, dates or on/off. The code never changes: it is printed.</summary>
    public async Task<Result> UpdateAsync(Guid id, PromoLinkInput input, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        var existing = await repository.GetAsync(id, clock.UtcNow, ct).ConfigureAwait(false);
        if (existing is null) return PromoLinkErrors.NotFound;

        var clean = Validate(input);
        if (clean is null) return PromoLinkErrors.Invalid;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.UpdateAsync(id, clean, adminId, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "promo_link.updated", "promo_link", id, new
        {
            existing.Code,
            Old = new { existing.Name, existing.TargetPath, existing.IsActive, existing.StartsAt, existing.EndsAt },
            New = clean,
        }), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    private static PromoLinkInput? Validate(PromoLinkInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var clean = input with
        {
            Name = input.Name?.Trim(),
            TargetPath = input.TargetPath?.Trim(),
            IsActive = input.IsActive ?? true,
            StartsAt = input.StartsAt?.ToUniversalTime(),
            EndsAt = input.EndsAt?.ToUniversalTime(),
        };
        var valid = clean.Name is { Length: >= 1 and <= 120 }
            && SitePaths.IsInternal(clean.TargetPath)
            && (clean.StartsAt is null || clean.EndsAt is null || clean.StartsAt < clean.EndsAt);
        return valid ? clean : null;
    }

    /// <summary>A random unused code. 31^6 ≈ 887 million codes, so a clash is rare; a few retries cover it.</summary>
    private async Task<string> NewCodeAsync(CancellationToken ct)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var code = RandomNumberGenerator.GetString(CodeAlphabet, CodeLength);
            if (!await repository.CodeExistsAsync(code, ct).ConfigureAwait(false)) return code;
        }

        throw new InvalidOperationException("Could not find an unused QR code after 10 attempts.");
    }
}
