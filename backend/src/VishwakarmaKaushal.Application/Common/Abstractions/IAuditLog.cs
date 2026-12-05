namespace VishwakarmaKaushal.Application.Common.Abstractions;

/// <summary>One admin or sensitive action. <see cref="Changes"/> must never contain document contents or secrets.</summary>
public sealed record AuditEntry(
    Guid? ActorUserId,
    string ActorRole,
    string Action,
    string EntityType,
    Guid EntityId,
    object? Changes = null);

/// <summary>Append-only audit log (audit_log). Written in the same transaction as the change when one is active.</summary>
public interface IAuditLog
{
    Task WriteAsync(AuditEntry entry, CancellationToken cancellationToken);
}
