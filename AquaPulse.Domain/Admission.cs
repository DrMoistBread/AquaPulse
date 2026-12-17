namespace AquaPulse.Domain;

public sealed record Admission(Guid Id, ProviderIdentity Identity, bool IsAdmin, bool Suspended = false,
    string? Email = null, bool Revoked = false, long SessionVersion = 0)
{
    public string Status => Revoked ? "revoked" : Suspended ? "suspended" : "active";
}
