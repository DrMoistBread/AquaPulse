using System.Security.Cryptography;
using System.Text;

namespace AquaPulse.Server;

// Only construct from validated provider claims. Subject is unique within an issuer.
public sealed record ProviderIdentity(string Issuer, string Subject)
{
    public bool IsValid => !string.IsNullOrWhiteSpace(Issuer) && !string.IsNullOrWhiteSpace(Subject);
}

public sealed record Admission(Guid Id, ProviderIdentity Identity, bool IsAdmin, bool Suspended = false);

// Single local deployment. Every operation reloads state under an exclusive file lock.
public sealed class AdmissionStore(string directory, TimeProvider clock, TimeSpan lifetime)
{
    private sealed record Invitation(string Digest, ProviderIdentity Recipient, DateTimeOffset Expires);
    private sealed record Audit(string Action, Guid Actor, Guid Target, DateTimeOffset At);
    private sealed record State(List<Admission> Accounts, List<Invitation> Invitations, List<Audit> Events);
    private readonly object gate = new();

    public void Bootstrap(ProviderIdentity identity)
    {
        if (!identity.IsValid) throw new ArgumentException("Invalid administrator identity.");
        Update(state =>
        {
            if (state.Accounts.Count != 0) return false;
            var admin = new Admission(Guid.NewGuid(), identity, true);
            state.Accounts.Add(admin);
            state.Events.Add(new("bootstrap", admin.Id, admin.Id, clock.GetUtcNow()));
            return true;
        });
    }

    public Admission? FindActive(ProviderIdentity identity) =>
        WithState(state => state.Accounts.SingleOrDefault(a => a.Identity == identity && !a.Suspended));

    public string? Invite(Guid actor, ProviderIdentity recipient)
    {
        if (!recipient.IsValid || lifetime <= TimeSpan.Zero) return null;
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        return Update(state =>
        {
            if (!IsAdmin(state, actor) || state.Accounts.Any(a => a.Identity == recipient)) return false;
            var now = clock.GetUtcNow();
            state.Invitations.RemoveAll(i => i.Recipient == recipient || i.Expires <= now);
            state.Invitations.Add(new(Digest(token), recipient, now.Add(lifetime)));
            return true;
        }) ? token : null;
    }

    public bool Accept(ProviderIdentity identity, string token) =>
        identity.IsValid && token is { Length: 64 } && Update(state =>
        {
            var digest = Digest(token);
            var now = clock.GetUtcNow();
            var invitation = state.Invitations.SingleOrDefault(i =>
                i.Recipient == identity && i.Digest == digest && i.Expires > now);
            if (invitation is null || state.Accounts.Any(a => a.Identity == identity)) return false;
            state.Invitations.Remove(invitation);
            state.Accounts.Add(new(Guid.NewGuid(), identity, false));
            return true;
        });

    public bool Suspend(Guid actor, Guid target) => Update(state =>
    {
        if (!IsAdmin(state, actor)) return false;
        var index = state.Accounts.FindIndex(a => a.Id == target && !a.IsAdmin && !a.Suspended);
        if (index < 0) return false;
        state.Accounts[index] = state.Accounts[index] with { Suspended = true };
        state.Events.Add(new("suspend", actor, target, clock.GetUtcNow()));
        return true;
    });

    private static bool IsAdmin(State state, Guid actor) =>
        state.Accounts.Any(a => a.Id == actor && a.IsAdmin && !a.Suspended);

    private static string Digest(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private bool Update(Func<State, bool> change) => WithState(state =>
    {
        if (!change(state)) return false;
        var path = Path.Combine(directory, "admissions.json");
        var temp = path + ".tmp";
        using (var stream = File.Create(temp))
        {
            System.Text.Json.JsonSerializer.Serialize(stream, state);
            stream.Flush(true);
        }
        File.Move(temp, path, overwrite: true);
        return true;
    });

    private T WithState<T>(Func<State, T> operation)
    {
        lock (gate)
        {
            Directory.CreateDirectory(directory);
            using var lease = File.Open(Path.Combine(directory, "admissions.lock"),
                FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            var path = Path.Combine(directory, "admissions.json");
            State state;
            try
            {
                using var input = File.OpenRead(path);
                state = System.Text.Json.JsonSerializer.Deserialize<State>(input)
                    ?? throw new InvalidDataException("Invalid admission state.");
            }
            catch (FileNotFoundException)
            {
                state = new([], [], []);
            }
            return operation(state);
        }
    }
}
