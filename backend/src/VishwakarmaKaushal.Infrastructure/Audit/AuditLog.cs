using System.Diagnostics;
using System.Text.Json;
using Dapper;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Audit;

/// <summary>Appends to audit_log, inside the current transaction when there is one.</summary>
public sealed class AuditLog(DbSession session, IClock clock) : IAuditLog
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task WriteAsync(AuditEntry entry, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var connection = await session.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        await connection.ExecuteAsync(new CommandDefinition("""
            INSERT INTO audit_log (id, occurred_at, actor_user_id, actor_role, action, entity_type, entity_id, changes, request_id)
            VALUES (@Id, @Now, @Actor, @Role, @Action, @EntityType, @EntityId, @Changes::jsonb, @RequestId)
            """, new
        {
            Id = Guid.CreateVersion7(clock.UtcNow),
            Now = clock.UtcNow,
            Actor = entry.ActorUserId,
            Role = entry.ActorRole,
            entry.Action,
            entry.EntityType,
            entry.EntityId,
            Changes = JsonSerializer.Serialize(entry.Changes ?? new { }, Json),
            RequestId = Activity.Current?.TraceId.ToString(),
        }, session.Transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);
    }
}
