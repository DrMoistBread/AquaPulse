using System.Net;
using AquaPulse.Server;

var builder = WebApplication.CreateBuilder(args);
// Local secrets stay outside wwwroot and publish output. Environment variables take precedence.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true).AddEnvironmentVariables();
builder.Logging.AddFilter("System.Net.Http.HttpClient", LogLevel.None);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
{
    Timeout = TimeSpan.FromSeconds(12)
});
builder.Services.AddSingleton<TideGateway>();
builder.RegisterAdmissions();
var app = builder.Build();
if (app.Environment.IsDevelopment())
    app.UseWebAssemblyDebugging();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        // Temporary local-development boundary. Do not expose before RF-AUT/SEG-02/03.
        if (context.Connection.RemoteIpAddress is not { } ip || !IPAddress.IsLoopback(ip)
            || context.Request.Headers["Sec-Fetch-Site"] == "cross-site")
        {
            context.Response.StatusCode = 403;
            return;
        }
        context.Response.Headers.CacheControl = "no-store";
    }
    await next();
});
await app.MapAdmissionsAsync();
app.UseBlazorFrameworkFiles();
var contentTypes = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
contentTypes.Mappings[".wasm"] = "application/wasm";
contentTypes.Mappings[".dll"] = "application/octet-stream";
contentTypes.Mappings[".dat"] = "application/octet-stream";
contentTypes.Mappings[".blat"] = "application/octet-stream";
app.UseStaticFiles(new StaticFileOptions { ContentTypeProvider = contentTypes });
app.MapGet("/api/tides", async (TideGateway tides) =>
{
    var result = await tides.GetAsync();
    return result.Json is null
        ? Results.Json(new { message = result.Message }, statusCode: result.Status)
        : Results.Content(result.Json, "application/json");
});
app.MapFallbackToFile("index.html");
app.Run();
