using AquaPulse.Application;
using Microsoft.AspNetCore.Antiforgery;
using System.Security.Claims;
using System.Text.Json;

namespace AquaPulse.Server;

public sealed class AdmissionGuard(RequestDelegate next)
{
    public static AccessSession Session(HttpContext context) => (AccessSession)context.Items[typeof(AccessSession)]!;

    public async Task InvokeAsync(HttpContext context, IAntiforgery antiforgery)
    {
        if (!context.Request.Path.StartsWithSegments("/api/access"))
        {
            await next(context);
            return;
        }
        var identity = context.User.Identity as ClaimsIdentity;
        var issuer = identity?.FindFirst("iss")?.Value;
        var subject = identity?.FindFirst("sub")?.Value;
        if (identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(issuer)
            || string.IsNullOrWhiteSpace(subject)
            || !long.TryParse(identity.FindFirst("access_version")?.Value, out var version) || version < 0)
        {
            await Results.Problem(statusCode: 401).ExecuteAsync(context);
            return;
        }
        var email = identity.HasClaim("email_verified", "true") ? identity.FindFirst("email")?.Value : null;
        context.Items[typeof(AccessSession)] = new AccessSession(issuer, subject, version, email);
        if (!HttpMethods.IsGet(context.Request.Method) &&
            (!context.Request.HasJsonContentType() || !await antiforgery.IsRequestValidAsync(context)))
        {
            await Results.Problem(statusCode: 403).ExecuteAsync(context);
            return;
        }
        try
        {
            await next(context);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException or JsonException)
        {
            context.RequestServices.GetRequiredService<ILogger<AdmissionGuard>>()
                .LogError("Admission operation failed ({ErrorType})", error.GetType().Name);
            await Results.Problem(statusCode: 503).ExecuteAsync(context);
        }
    }
}
