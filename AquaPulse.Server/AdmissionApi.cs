using AquaPulse.Application;
using AquaPulse.Infrastructure;
using FastEndpoints;

namespace AquaPulse.Server;

public static class AdmissionApi
{
    public static void RegisterAdmissions(this WebApplicationBuilder builder)
    {
        builder.Services.AddAdmissions(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "access"),
            builder.Configuration.GetValue("Access:InvitationLifetime", TimeSpan.FromDays(1)));
        builder.Services.AddAuthentication();
        builder.Services.AddAuthorization();
        builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");
        builder.Services.AddFastEndpoints(options => options.Assemblies = [typeof(AdmissionApi).Assembly]);
    }

    public static async Task MapAdmissionsAsync(this WebApplication app)
    {
        var issuer = app.Configuration["Access:AdminIssuer"];
        var subject = app.Configuration["Access:AdminSubject"];
        if (issuer is not null || subject is not null)
        {
            await app.Services.GetRequiredService<AdmissionService>().BootstrapAsync(issuer ?? "", subject ?? "");
        }
        app.UseAuthentication();
        app.UseMiddleware<AdmissionGuard>();
        app.UseAuthorization();
        app.UseFastEndpoints(options => options.Errors.UseProblemDetails());
    }
}
