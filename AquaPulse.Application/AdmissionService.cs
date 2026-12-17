using System.Security.Cryptography;
using System.Text;
using AquaPulse.Domain;

namespace AquaPulse.Application;

public sealed class AdmissionService(IAdmissionStore store, TimeProvider clock, TimeSpan lifetime)
{
    public Task BootstrapAsync(string issuer, string subject, CancellationToken cancellation = default) =>
        store.ExecuteAsync(state =>
        {
            state.Bootstrap(new(issuer, subject), clock.GetUtcNow());
            return true;
        }, cancellation);

    public Task<Member?> CurrentAsync(AccessSession session, CancellationToken cancellation = default) =>
        store.ExecuteAsync(state => state.Active(session.Identity, session.Version) is { } account
            ? Describe(account) : null, cancellation);

    private static Member Describe(Admission account) =>
        new(account.Id, account.Email, account.IsAdmin, account.Status);

    private Task<AccessResponse> AdminAsync(AccessSession session,
        Func<AdmissionState, Guid, DateTimeOffset, AccessResponse> action, CancellationToken cancellation) =>
        store.ExecuteAsync(state => state.Active(session.Identity, session.Version) is { IsAdmin: true } admin
            ? action(state, admin.Id, clock.GetUtcNow()) : new AccessResponse(AccessResult.Forbidden), cancellation);

    public Task<AccessResponse> ListAsync(AccessSession session, CancellationToken cancellation = default) =>
        AdminAsync(session, (state, _, now) => new(AccessResult.Success, new(
            state.Accounts.Select(Describe).ToArray(),
            state.Invitations.Where(i => i.Email != null && i.Expires > now)
                .Select(i => new PendingInvite(i.Id, i.Email!, i.Expires)).ToArray())), cancellation);

    private static string Digest(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public Task<AccessResponse> InviteAsync(AccessSession session, string email, Guid? previous = null,
        CancellationToken cancellation = default) =>
        AdminAsync(session, (state, actor, now) =>
        {
            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            return state.Issue(actor, email, Digest(token), now, lifetime, previous)
                ? new(AccessResult.Success, Token: token) : new(AccessResult.Conflict);
        }, cancellation);

    public Task<AccessResponse> CancelAsync(AccessSession session, Guid id, CancellationToken cancellation = default) =>
        AdminAsync(session, (state, actor, now) => new(state.Cancel(actor, id, now)
            ? AccessResult.Success : AccessResult.Missing), cancellation);

    public Task<AccessResponse> AcceptAsync(AccessSession session, string token, CancellationToken cancellation = default) =>
        store.ExecuteAsync(state => new AccessResponse(session.VerifiedEmail is { } email && token is { Length: 64 }
            && state.Accept(session.Identity, email, Digest(token), clock.GetUtcNow())
            ? AccessResult.Success : AccessResult.Forbidden), cancellation);

    public Task<AccessResponse> ChangeAsync(AccessSession session, Guid id, string action,
        CancellationToken cancellation = default) =>
        AdminAsync(session, (state, actor, now) =>
        {
            if (!state.Accounts.Any(a => a.Id == id))
            {
                return new(AccessResult.Missing);
            }
            return Enum.TryParse<AccessChange>(action, true, out var change)
                && change.ToString().Equals(action, StringComparison.OrdinalIgnoreCase)
                && state.Change(actor, id, change, now)
                ? new(AccessResult.Success) : new(AccessResult.Conflict);
        }, cancellation);
}
