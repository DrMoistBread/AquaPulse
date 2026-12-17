using AquaPulse.Application;

namespace AquaPulse.Server;

public sealed class AcceptEndpoint(AdmissionService service) : AdmissionEndpoint<AcceptRequest>(service)
{
    public override void Configure() => Post("/api/access/invitations/accept");

    public override async Task<IResult> ExecuteAsync(AcceptRequest request, CancellationToken cancellation) =>
        Respond(await Service.AcceptAsync(Session, request.Token, cancellation));
}
