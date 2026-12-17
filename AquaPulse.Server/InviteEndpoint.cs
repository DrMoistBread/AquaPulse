using AquaPulse.Application;

namespace AquaPulse.Server;

public sealed class InviteEndpoint(AdmissionService service) : AdmissionEndpoint<InviteRequest>(service)
{
    public override void Configure() => Post("/api/access/invitations");

    public override async Task<IResult> ExecuteAsync(InviteRequest request, CancellationToken cancellation) =>
        Respond(await Service.InviteAsync(Session, request.Email, request.Previous, cancellation));
}
