namespace AquaPulse.Domain;

public sealed record Invitation(string Digest, ProviderIdentity? Recipient, DateTimeOffset Expires,
    Guid Id = default, string? Email = null);
