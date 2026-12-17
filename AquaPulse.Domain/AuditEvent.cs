namespace AquaPulse.Domain;

public sealed record AuditEvent(string Action, Guid Actor, Guid Target, DateTimeOffset At);
