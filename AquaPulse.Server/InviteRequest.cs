namespace AquaPulse.Server;

public sealed record InviteRequest(string Email, Guid? Previous);
