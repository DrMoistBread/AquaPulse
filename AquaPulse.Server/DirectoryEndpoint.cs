using AquaPulse.Application;
using FastEndpoints;

namespace AquaPulse.Server;

public sealed class DirectoryEndpoint(AdmissionService service) : AdmissionEndpoint<EmptyRequest>(service)
{
    public override void Configure() => Get("/api/access/directory");

    public override async Task<IResult> ExecuteAsync(EmptyRequest request, CancellationToken cancellation) =>
        Respond(await Service.ListAsync(Session, cancellation));
}
