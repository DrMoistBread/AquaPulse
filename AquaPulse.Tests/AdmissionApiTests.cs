using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using AquaPulse.Server;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AquaPulse.Tests;

public sealed class AdmissionApiTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory().FullName;
    public void Dispose() => Directory.Delete(_root, true);

    [Fact]
    public async Task SuspendAsync_TwoIndependentSessions_BlocksBothOnNextRequest()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = _root });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Configuration["Access:AdminIssuer"] = "test";
        builder.Configuration["Access:AdminSubject"] = "admin";
        builder.RegisterAdmissions();
        await using var app = builder.Build();
        app.Use(async (context, next) =>
        {
            var device = context.Request.Headers["Test-Device"].ToString();
            if (device != "")
            {
                var subject = device == "admin" ? "admin" : "user";
                context.User = new ClaimsPrincipal(new ClaimsIdentity(new Claim[]
                {
                    new("iss", "test"), new("sub", subject), new("access_version", "0"),
                    new("email", "guest@example.test"), new("email_verified", device == "unverified" ? "false" : "true"),
                    new(ClaimTypes.NameIdentifier, subject), new("device", device)
                }, "Test"));
            }
            await next();
        });
        await app.MapAdmissionsAsync();
        await app.StartAsync();

        HttpClient Client(string? device = null)
        {
            var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single() + "/api/access/") };
            if (device != null)
            {
                client.DefaultRequestHeaders.Add("Test-Device", device);
            }
            return client;
        }

        using var anonymous = Client();
        using var admin = Client("admin");
        using var desktop = Client("desktop");
        using var mobile = Client("mobile");
        using var unverified = Client("unverified");
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("directory")).StatusCode);
        var invite = new { email = "guest@example.test" };
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PostAsJsonAsync("invitations", invite)).StatusCode);
        await SetProofAsync(admin, "session");
        using var issued = await admin.PostAsJsonAsync("invitations", invite);
        issued.EnsureSuccessStatusCode();
        var token = (await issued.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
        await SetProofAsync(unverified, "invitations/proof");
        var acceptance = new { token, isAdmin = true, email_verified = true };
        Assert.Equal(HttpStatusCode.Forbidden, (await unverified.PostAsJsonAsync("invitations/accept", acceptance)).StatusCode);
        await SetProofAsync(desktop, "invitations/proof");
        Assert.Equal(HttpStatusCode.NoContent, (await desktop.PostAsJsonAsync("invitations/accept", acceptance)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await desktop.GetAsync("directory")).StatusCode);
        var user = (await desktop.GetFromJsonAsync<JsonElement>("session")).GetProperty("member");
        Assert.False(user.GetProperty("isAdmin").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, (await mobile.GetAsync("session")).StatusCode);
        var suspend = new { id = user.GetProperty("id").GetGuid(), action = "suspend" };
        Assert.Equal(HttpStatusCode.Forbidden, (await desktop.PostAsJsonAsync("members", suspend)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync("members", suspend)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await desktop.GetAsync("session")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await mobile.GetAsync("session")).StatusCode);
        var audit = await File.ReadAllTextAsync(Path.Combine(_root, "App_Data", "access", "audit.jsonl"));
        Assert.Contains("suspend", audit);
        Assert.DoesNotContain(token, audit);
        Assert.DoesNotContain(invite.email, audit);
    }

    private static async Task SetProofAsync(HttpClient client, string path)
    {
        var proof = await client.GetFromJsonAsync<JsonElement>(path);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", proof.GetProperty("csrf").GetString());
    }
}
