using AquaPulse.Domain;

namespace AquaPulse.Application;

public sealed record AccessSession(string Issuer, string Subject, long Version, string? VerifiedEmail = null)
{
    internal ProviderIdentity Identity => new(Issuer, Subject);
}
