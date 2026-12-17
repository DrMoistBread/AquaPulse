using System.Net.Mail;

namespace AquaPulse.Domain;

public sealed record AdmissionState(List<Admission> Accounts, List<Invitation> Invitations, List<AuditEvent> Events)
{
    public Admission? Active(ProviderIdentity identity, long version) =>
        Accounts.SingleOrDefault(a => a.Identity == identity && a.SessionVersion == version && !a.Suspended && !a.Revoked);

    public void Bootstrap(ProviderIdentity identity, DateTimeOffset now)
    {
        if (!identity.IsValid)
        {
            throw new ArgumentException("Invalid administrator identity.");
        }
        if (Accounts.Count == 0)
        {
            var admin = new Admission(Guid.NewGuid(), identity, true);
            Accounts.Add(admin);
            Events.Add(new("bootstrap", admin.Id, admin.Id, now));
        }
    }

    private static bool Same(string? first, string second) =>
        string.Equals(first, second, StringComparison.OrdinalIgnoreCase);

    public static bool ValidEmail(string? email) =>
        email is { Length: > 0 and <= 254 } && MailAddress.TryCreate(email, out var address)
        && address.Address == email && !email.Any(char.IsWhiteSpace);

    public bool Issue(Guid actor, string email, string digest, DateTimeOffset now, TimeSpan lifetime, Guid? previous)
    {
        if (!ValidEmail(email) || lifetime <= TimeSpan.Zero || Accounts.Any(a => Same(a.Email, email)))
        {
            return false;
        }
        var pending = Invitations.SingleOrDefault(i => Same(i.Email, email) && i.Expires > now);
        if (pending?.Id != previous)
        {
            return false;
        }
        Invitations.RemoveAll(i => Same(i.Email, email) || i.Expires <= now);
        var id = Guid.NewGuid();
        Invitations.Add(new(digest, null, now.Add(lifetime), id, email));
        Events.Add(new(previous.HasValue ? "reissue" : "invite", actor, id, now));
        return true;
    }

    public bool Cancel(Guid actor, Guid id, DateTimeOffset now)
    {
        if (id == Guid.Empty || Invitations.RemoveAll(i => i.Id == id && i.Expires > now) != 1)
        {
            return false;
        }
        Events.Add(new("cancel", actor, id, now));
        return true;
    }

    public bool Accept(ProviderIdentity identity, string email, string digest, DateTimeOffset now)
    {
        var invitation = Invitations.SingleOrDefault(i => i.Digest == digest && i.Expires > now);
        if (invitation is null || !identity.IsValid || !ValidEmail(email)
            || (invitation.Recipient is not null && invitation.Recipient != identity)
            || (invitation.Email is not null && !Same(invitation.Email, email))
            || (invitation.Email is null && invitation.Recipient is null)
            || Accounts.Any(a => a.Identity == identity || Same(a.Email, email)))
        {
            return false;
        }
        Invitations.Remove(invitation);
        var account = new Admission(Guid.NewGuid(), identity, false, Email: email);
        Accounts.Add(account);
        Events.Add(new("accept", account.Id, invitation.Id == Guid.Empty ? account.Id : invitation.Id, now));
        return true;
    }

    public bool Change(Guid actor, Guid target, AccessChange change, DateTimeOffset now)
    {
        var index = Accounts.FindIndex(a => a.Id == target && !a.IsAdmin && !a.Revoked);
        if (index < 0)
        {
            return false;
        }
        var account = Accounts[index];
        var updated = change switch
        {
            AccessChange.Suspend when !account.Suspended => account with
            {
                Suspended = true, SessionVersion = checked(account.SessionVersion + 1)
            },
            AccessChange.Reactivate when account.Suspended => account with { Suspended = false },
            AccessChange.Revoke => account with { Revoked = true },
            _ => null
        };
        if (updated is null)
        {
            return false;
        }
        Accounts[index] = updated;
        Events.Add(new(change.ToString().ToLowerInvariant(), actor, target, now));
        return true;
    }
}
