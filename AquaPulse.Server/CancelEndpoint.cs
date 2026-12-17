using AquaPulse.Application;

namespace AquaPulse.Server;

public sealed class CancelEndpoint(AdmissionService service) : AdmissionEndpoint<CancelRequest>(service)
{
    public override void Configure() => Post("/api/access/invitations/cancel");

    public override async Task<IResult> ExecuteAsync(CancelRequest request, CancellationToken cancellation) =>
        Respond(await Service.CancelAsync(Session, request.Id, cancellation));
}
