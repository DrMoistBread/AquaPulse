namespace AquaPulse.Application;

public sealed record PendingInvite(Guid Id, string Email, DateTimeOffset Expires);
