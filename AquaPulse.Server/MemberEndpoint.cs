using AquaPulse.Application;

namespace AquaPulse.Server;

public sealed class MemberEndpoint(AdmissionService service) : AdmissionEndpoint<MemberRequest>(service)
{
    public override void Configure() => Post("/api/access/members");

    public override async Task<IResult> ExecuteAsync(MemberRequest request, CancellationToken cancellation) =>
        Respond(await Service.ChangeAsync(Session, request.Id, request.Action, cancellation));
}
