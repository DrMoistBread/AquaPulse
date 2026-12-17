namespace AquaPulse.Domain;

public sealed record ProviderIdentity(string Issuer, string Subject)
{
    public bool IsValid => !string.IsNullOrWhiteSpace(Issuer) && !string.IsNullOrWhiteSpace(Subject);
}
