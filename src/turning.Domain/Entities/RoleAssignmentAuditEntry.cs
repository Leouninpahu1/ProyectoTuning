using Turning.Domain.Common;

namespace Turning.Domain.Entities;

/// <summary>
/// Registro de un cambio de rol hecho por un administrador.
/// </summary>
public sealed class RoleAssignmentAuditEntry : BaseEntity
{
    private RoleAssignmentAuditEntry() { }

    public Guid ActorUserId { get; private set; }
    public Guid TargetUserId { get; private set; }
    public string PreviousRole { get; private set; } = string.Empty;
    public string NewRole { get; private set; } = string.Empty;
    public DateTime OccurredAtUtc { get; private set; }

    public static RoleAssignmentAuditEntry Create(Guid actorUserId, Guid targetUserId, string previousRole, string newRole)
    {
        var now = DateTime.UtcNow;
        return new()
        {
            Id = Guid.NewGuid(),
            ActorUserId = actorUserId,
            TargetUserId = targetUserId,
            PreviousRole = previousRole,
            NewRole = newRole,
            OccurredAtUtc = now,
            CreatedAt = now
        };
    }
}
