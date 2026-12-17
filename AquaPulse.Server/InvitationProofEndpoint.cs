using AquaPulse.Application;
using FastEndpoints;
using Microsoft.AspNetCore.Antiforgery;

namespace AquaPulse.Server;

public sealed class InvitationProofEndpoint(AdmissionService service, IAntiforgery antiforgery)
    : AdmissionEndpoint<EmptyRequest>(service)
{
    public override void Configure() => Get("/api/access/invitations/proof");

    public override Task<IResult> ExecuteAsync(EmptyRequest request, CancellationToken cancellation) =>
        Task.FromResult(Results.Ok(new { csrf = antiforgery.GetAndStoreTokens(HttpContext).RequestToken }));
}
