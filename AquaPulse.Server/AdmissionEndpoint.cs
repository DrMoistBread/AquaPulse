using AquaPulse.Application;
using FastEndpoints;

namespace AquaPulse.Server;

public abstract class AdmissionEndpoint<T>(AdmissionService service) : Endpoint<T, IResult> where T : notnull
{
    protected AdmissionService Service => service;
    protected AccessSession Session => AdmissionGuard.Session(HttpContext);

    protected static IResult Respond(AccessResponse response) => response.Result switch
    {
        AccessResult.Success when response.Directory != null => Results.Ok(response.Directory),
        AccessResult.Success when response.Token != null => Results.Ok(new { response.Token }),
        AccessResult.Success => Results.NoContent(),
        AccessResult.Forbidden => Results.Problem(statusCode: 403),
        AccessResult.Missing => Results.Problem(statusCode: 404),
        _ => Results.Problem(statusCode: 409)
    };
}
