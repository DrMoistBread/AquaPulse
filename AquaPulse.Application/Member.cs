namespace AquaPulse.Application;

public sealed record Member(Guid Id, string? Email, bool IsAdmin, string Status);
