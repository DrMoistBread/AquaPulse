using System.Net;
using System.Net.Http.Json;
using AquaPulse.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Xunit;

namespace AquaPulse.Tests;

public sealed class AccessPageTests
{
    private sealed class Navigation : NavigationManager
    {
        public Navigation(string path) => Initialize("https://example.test/", "https://example.test/" + path);
    }

    private sealed class Browser : IJSRuntime
    {
        public ValueTask<T> InvokeAsync<T>(string identifier, object?[]? args) => throw new NotSupportedException();
        public ValueTask<T> InvokeAsync<T>(string identifier, CancellationToken cancellation, object?[]? args) =>
            throw new NotSupportedException();
    }

    private sealed class Handler(bool authorized) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellation)
        {
            if (!authorized)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));
            }
            var content = request.RequestUri!.AbsolutePath switch
            {
                "/api/access/session" or "/api/access/invitations/proof" => JsonContent.Create(new { csrf = Guid.NewGuid() }),
                "/api/access/directory" => JsonContent.Create(new
                {
                    accounts = new[] { new { id = Guid.NewGuid(), email = "user@example.test", isAdmin = false, status = "active" } },
                    invitations = new[] { new { id = Guid.NewGuid(), email = "pending@example.test", expires = DateTimeOffset.UnixEpoch } }
                }),
                _ => throw new InvalidOperationException()
            };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }
    }

    [Theory]
    [InlineData("admin", true, "Reemitir", "Aceitar convite")]
    [InlineData("admin", false, "iniciar sessão", "Criar convite")]
    [InlineData("invite", true, "Aceitar convite", "Revogar")]
    [InlineData("invite", false, "iniciar sessão", "Aceitar convite")]
    public async Task RenderAsync_AccessRoute_ShowsOnlyAvailableActions(string path, bool authorized,
        string expected, string absent)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<NavigationManager>(new Navigation(path));
        services.AddSingleton<IJSRuntime>(new Browser());
        using var client = new HttpClient(new Handler(authorized)) { BaseAddress = new Uri("https://example.test/") };
        services.AddSingleton(client);
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var result = await renderer.RenderComponentAsync<Access>();
            return WebUtility.HtmlDecode(result.ToHtmlString());
        });
        Assert.Contains(expected, html);
        Assert.DoesNotContain(absent, html);
    }
}
