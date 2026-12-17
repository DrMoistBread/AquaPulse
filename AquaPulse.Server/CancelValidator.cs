using FastEndpoints;
using FluentValidation;

namespace AquaPulse.Server;

public sealed class CancelValidator : Validator<CancelRequest>
{
    public CancelValidator() => RuleFor(request => request.Id).NotEmpty();
}
