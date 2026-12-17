using FastEndpoints;
using FluentValidation;

namespace AquaPulse.Server;

public sealed class InviteValidator : Validator<InviteRequest>
{
    public InviteValidator() => RuleFor(request => request.Email).NotEmpty().MaximumLength(254).EmailAddress();
}
