using FastEndpoints;
using FluentValidation;

namespace AquaPulse.Server;

public sealed class AcceptValidator : Validator<AcceptRequest>
{
    public AcceptValidator() => RuleFor(request => request.Token).NotEmpty().Matches("^[A-F0-9]{64}$");
}
