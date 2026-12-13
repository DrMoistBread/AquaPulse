using AquaPulse.Server;
using Xunit;

namespace AquaPulse.Tests;

public sealed class AdmissionStoreTests : IDisposable
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = DateTimeOffset.UnixEpoch;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private readonly Clock clock = new();
    private readonly string directory = Directory.CreateTempSubdirectory().FullName;
    private readonly ProviderIdentity admin = new("issuer", "owner");
    private readonly ProviderIdentity user = new("issuer", "guest");
    private AdmissionStore Open() => new(directory, clock, TimeSpan.FromMinutes(30));
    public void Dispose() => Directory.Delete(directory, true);

    [Fact]
    public void BootstrapOnlyOnceAndDenyUnknownActors()
    {
        var store = Open();
        Assert.Null(store.Invite(Guid.NewGuid(), user));
        store.Bootstrap(admin);
        Open().Bootstrap(user);
        Assert.Null(store.FindActive(user));
        Assert.True(store.FindActive(admin)!.IsAdmin);
        Assert.False(store.Accept(user, new string('0', 64)));
    }

    [Fact]
    public void InvitationBoundToIssuerAndSubjectExpiresAtDeadline()
    {
        var store = Open();
        store.Bootstrap(admin);
        var token = store.Invite(store.FindActive(admin)!.Id, user)!;
        Assert.DoesNotContain(token, File.ReadAllText(Path.Combine(directory, "admissions.json")));
        Assert.False(store.Accept(new("other", user.Subject), token));
        Assert.False(store.Accept(new(user.Issuer, "other"), token));
        clock.Now = clock.Now.AddMinutes(30);
        Assert.False(store.Accept(user, token));
        Assert.Null(store.FindActive(user));
    }

    [Fact]
    public void ReissueReplacesTokenAndOnlyOneAcceptanceSucceeds()
    {
        var store = Open();
        store.Bootstrap(admin);
        var owner = store.FindActive(admin)!.Id;
        var old = store.Invite(owner, user)!;
        var token = store.Invite(owner, user)!;
        Assert.False(store.Accept(user, old));
        var accepted = 0;
        Parallel.For(0, 8, _ =>
        {
            if (store.Accept(user, token)) Interlocked.Increment(ref accepted);
        });
        Assert.Equal(1, accepted);
        Assert.False(Open().Accept(user, token));
        Assert.False(store.FindActive(user)!.IsAdmin);
    }

    [Fact]
    public void SuspensionPersistsAndAuditsWithoutToken()
    {
        var store = Open();
        store.Bootstrap(admin);
        var owner = store.FindActive(admin)!.Id;
        var token = store.Invite(owner, user)!;
        Assert.True(store.Accept(user, token));
        var guest = store.FindActive(user)!.Id;
        Assert.Null(store.Invite(guest, new("issuer", "other")));
        Assert.False(store.Suspend(guest, owner));
        Assert.False(store.Suspend(guest, guest));
        Assert.True(Open().Suspend(owner, guest));
        Assert.Null(store.FindActive(user));
        Assert.Null(Open().FindActive(user));
        Assert.Null(store.Invite(owner, user));
        var json = File.ReadAllText(Path.Combine(directory, "admissions.json"));
        Assert.DoesNotContain(token, json);
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var audit = doc.RootElement.GetProperty("Events")[1];
        Assert.Equal("suspend", audit.GetProperty("Action").GetString());
        Assert.Equal(owner, audit.GetProperty("Actor").GetGuid());
        Assert.Equal(guest, audit.GetProperty("Target").GetGuid());
        Assert.Equal(clock.Now, audit.GetProperty("At").GetDateTimeOffset());
    }
}
