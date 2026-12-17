using AquaPulse.Application;
using FastEndpoints;
using Microsoft.AspNetCore.Antiforgery;

namespace AquaPulse.Server;

public sealed class SessionEndpoint(AdmissionService service, IAntiforgery antiforgery)
    : AdmissionEndpoint<EmptyRequest>(service)
{
    public override void Configure() => Get("/api/access/session");

    public override async Task<IResult> ExecuteAsync(EmptyRequest request, CancellationToken cancellation)
    {
        var member = await Service.CurrentAsync(Session, cancellation);
        if (member is null)
        {
            return Results.Problem(statusCode: 403);
        }
        return Results.Ok(new { member, csrf = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });
    }
}
