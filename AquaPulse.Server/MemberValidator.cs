using FastEndpoints;
using FluentValidation;

namespace AquaPulse.Server;

public sealed class MemberValidator : Validator<MemberRequest>
{
    public MemberValidator()
    {
        RuleFor(request => request.Id).NotEmpty();
        RuleFor(request => request.Action).Must(action => action is "suspend" or "reactivate" or "revoke");
    }
}
