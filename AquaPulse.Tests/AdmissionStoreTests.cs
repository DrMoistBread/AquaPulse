using System.Text.Json;
using AquaPulse.Application;
using AquaPulse.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AquaPulse.Tests;

public sealed class AdmissionStoreTests : IDisposable
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = DateTimeOffset.UnixEpoch;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private const string Email = "guest@example.test";
    private readonly Clock _clock = new();
    private readonly string _directory = Directory.CreateTempSubdirectory().FullName;
    private readonly AccessSession _admin = new("issuer", "owner", 0);
    private readonly AccessSession _user = new("issuer", "guest", 0, Email);
    private string PathName => Path.Combine(_directory, "admissions.json");

    private AdmissionService Open() => new(new JsonAdmissionStore(_directory, NullLogger<JsonAdmissionStore>.Instance),
        _clock, TimeSpan.FromDays(1));

    private async Task<AdmissionService> StartAsync()
    {
        var service = Open();
        await service.BootstrapAsync(_admin.Issuer, _admin.Subject);
        return service;
    }

    public void Dispose() => Directory.Delete(_directory, true);

    [Fact]
    public async Task BootstrapAsync_SecondIdentity_DoesNotGrantAccess()
    {
        var service = Open();
        Assert.Equal(AccessResult.Forbidden, (await service.InviteAsync(_user, Email)).Result);
        await StartAsync();
        await Open().BootstrapAsync(_user.Issuer, _user.Subject);
        Assert.Null(await service.CurrentAsync(_user));
        Assert.True((await service.CurrentAsync(_admin))!.IsAdmin);
        Assert.Equal(AccessResult.Forbidden, (await service.AcceptAsync(_user, new string('0', 64))).Result);
    }

    [Fact]
    public async Task AcceptAsync_LegacyInvitation_RequiresOriginalIssuerAndSubject()
    {
        var token = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        var digest = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));
        var legacy = new
        {
            Accounts = Array.Empty<object>(), Events = Array.Empty<object>(),
            Invitations = new[] { new { Digest = digest, Recipient = new { _user.Issuer, _user.Subject }, Expires = _clock.Now.AddDays(1) } }
        };
        await File.WriteAllTextAsync(PathName, JsonSerializer.Serialize(legacy));
        var service = await StartAsync();
        Assert.Equal(AccessResult.Forbidden, (await service.AcceptAsync(_user with { Issuer = "other" }, token)).Result);
        Assert.Equal(AccessResult.Forbidden, (await service.AcceptAsync(_user with { Subject = "other" }, token)).Result);
        Assert.Equal(AccessResult.Success, (await service.AcceptAsync(_user, token)).Result);
    }

    [Fact]
    public async Task AcceptAsync_WrongUnverifiedOrExpiredEmail_RefusesAdmission()
    {
        var service = await StartAsync();
        var token = (await service.InviteAsync(_admin, Email)).Token!;
        Assert.DoesNotContain(token, await File.ReadAllTextAsync(PathName));
        Assert.Equal(AccessResult.Forbidden, (await service.AcceptAsync(_user with { VerifiedEmail = null }, token)).Result);
        Assert.Equal(AccessResult.Forbidden, (await service.AcceptAsync(_user with { VerifiedEmail = "other@example.test" }, token)).Result);
        _clock.Now = _clock.Now.AddDays(1);
        Assert.Equal(AccessResult.Forbidden, (await service.AcceptAsync(_user, token)).Result);
        Assert.Null(await service.CurrentAsync(_user));
        Assert.Empty((await service.ListAsync(_admin)).Directory!.Invitations);
    }

    [Fact]
    public async Task InviteAsync_ReissuedToken_SucceedsOnlyOnceUnderContention()
    {
        var service = await StartAsync();
        var old = (await service.InviteAsync(_admin, Email)).Token!;
        var pending = Assert.Single((await service.ListAsync(_admin)).Directory!.Invitations);
        var token = (await service.InviteAsync(_admin, Email, pending.Id)).Token!;
        Assert.Equal(AccessResult.Forbidden, (await service.AcceptAsync(_user, old)).Result);
        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => service.AcceptAsync(_user, token)));
        Assert.Single(results, result => result.Result == AccessResult.Success);
        Assert.Equal(AccessResult.Forbidden, (await Open().AcceptAsync(_user, token)).Result);
        Assert.False((await service.CurrentAsync(_user))!.IsAdmin);
    }

    [Fact]
    public async Task CancelAsync_PendingInvitation_InvalidatesLink()
    {
        var service = await StartAsync();
        var token = (await service.InviteAsync(_admin, Email)).Token!;
        var pending = Assert.Single((await service.ListAsync(_admin)).Directory!.Invitations);
        Assert.Equal(AccessResult.Success, (await service.CancelAsync(_admin, pending.Id)).Result);
        Assert.Equal(AccessResult.Forbidden, (await Open().AcceptAsync(_user, token)).Result);
    }

    [Fact]
    public async Task ChangeAsync_Suspension_PersistsAndAuditsWithoutToken()
    {
        var service = await StartAsync();
        var owner = (await service.CurrentAsync(_admin))!.Id;
        var token = (await service.InviteAsync(_admin, Email)).Token!;
        Assert.Equal(AccessResult.Success, (await service.AcceptAsync(_user, token)).Result);
        var guest = (await service.CurrentAsync(_user))!.Id;
        Assert.Equal(AccessResult.Forbidden, (await service.InviteAsync(_user, "other@example.test")).Result);
        Assert.Equal(AccessResult.Forbidden, (await service.ChangeAsync(_user, owner, "suspend")).Result);
        Assert.Equal(AccessResult.Forbidden, (await service.ChangeAsync(_user, guest, "suspend")).Result);
        Assert.Equal(AccessResult.Conflict, (await service.ChangeAsync(_admin, owner, "suspend")).Result);
        Assert.Equal(AccessResult.Success, (await Open().ChangeAsync(_admin, guest, "suspend")).Result);
        Assert.Null(await service.CurrentAsync(_user));
        Assert.Null(await Open().CurrentAsync(_user));
        Assert.Equal(AccessResult.Conflict, (await service.InviteAsync(_admin, Email)).Result);
        var json = await File.ReadAllTextAsync(PathName);
        Assert.DoesNotContain(token, json);
        using var doc = JsonDocument.Parse(json);
        var audit = doc.RootElement.GetProperty("Events")[3];
        Assert.Equal("suspend", audit.GetProperty("Action").GetString());
        Assert.Equal(owner, audit.GetProperty("Actor").GetGuid());
        Assert.Equal(guest, audit.GetProperty("Target").GetGuid());
        Assert.Equal(_clock.Now, audit.GetProperty("At").GetDateTimeOffset());
        Assert.Equal(AccessResult.Success, (await service.ChangeAsync(_admin, guest, "reactivate")).Result);
        Assert.Null(await service.CurrentAsync(_user));
        var fresh = _user with { Version = 1 };
        Assert.Equal(guest, (await Open().CurrentAsync(fresh))!.Id);
        Assert.Equal(AccessResult.Success, (await service.ChangeAsync(_admin, guest, "revoke")).Result);
        Assert.Null(await service.CurrentAsync(fresh));
        Assert.Equal(AccessResult.Conflict, (await service.ChangeAsync(_admin, guest, "reactivate")).Result);
        Assert.Equal("revoked", (await service.ListAsync(_admin)).Directory!.Accounts.Single(a => a.Id == guest).Status);
    }

    [Fact]
    public async Task InviteAsync_WriteFailure_PreservesPriorStateAndAudit()
    {
        var service = await StartAsync();
        var before = await File.ReadAllBytesAsync(PathName);
        Directory.CreateDirectory(PathName + ".tmp");
        await Assert.ThrowsAnyAsync<UnauthorizedAccessException>(() => service.InviteAsync(_admin, Email));
        Assert.Equal(before, await File.ReadAllBytesAsync(PathName));
    }
}
