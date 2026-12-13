using System.Net;
using AquaPulse.Server;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AquaPulse.Tests;

public sealed class TideGatewayTests : IDisposable
{
    private const string Secret = "test-secret-not-a-real-key";
    private const string Good = """{"data":[{"time":"2026-12-12T12:00:00Z","height":1.2,"type":"high"}],"secret":"test-secret-not-a-real-key"}""";
    private readonly string root = Path.Combine(Path.GetTempPath(), "aquapulse-tests-" + Guid.NewGuid());

    [Fact]
    public async Task MissingSecretMakesNoRequestOrReservation()
    {
        var handler = new Handler(_ => new(HttpStatusCode.OK));
        var result = await Gateway(handler, null).GetAsync();
        Assert.Equal(503, result.Status);
        Assert.Equal(0, handler.Calls);
        Assert.False(Directory.Exists(Path.Combine(root, "App_Data")));
    }

    [Fact]
    public async Task SecretIsServerHeaderOnlyAndCachedAcrossRestarts()
    {
        var handler = new Handler(request =>
        {
            Assert.Equal(Secret, request.Headers.GetValues("Authorization").Single());
            Assert.Equal("api.stormglass.io", request.RequestUri!.Host);
            Assert.DoesNotContain(Secret, request.RequestUri.ToString());
            return new(HttpStatusCode.OK) { Content = new StringContent(Good) };
        });
        var gateway = Gateway(handler, Secret);
        var replies = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => gateway.GetAsync()));
        Assert.All(replies, reply => { Assert.Equal(200, reply.Status); Assert.DoesNotContain(Secret, reply.Json!); });
        Assert.Equal(1, handler.Calls);
        var restarted = await Gateway(handler, Secret).GetAsync();
        Assert.Equal(replies[0].Json, restarted.Json);
        Assert.Equal(1, handler.Calls);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FailureDoesNotLeakSecretOrRetryAfterRestart(bool throws)
    {
        var handler = new Handler(_ => throws
            ? throw new HttpRequestException(Secret)
            : new(HttpStatusCode.Forbidden) { Content = new StringContent(Secret) });
        var first = await Gateway(handler, Secret).GetAsync();
        var second = await Gateway(handler, Secret).GetAsync();
        Assert.Equal(503, first.Status);
        Assert.Equal(503, second.Status);
        Assert.DoesNotContain(Secret, first.Message!);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task UnavailableLedgerPreventsProviderCall()
    {
        Directory.CreateDirectory(root);
        await File.WriteAllTextAsync(Path.Combine(root, "App_Data"), "blocked");
        var handler = new Handler(_ => new(HttpStatusCode.OK));
        Assert.Equal(503, (await Gateway(handler, Secret).GetAsync()).Status);
        Assert.Equal(0, handler.Calls);
    }

    [Theory]
    [InlineData("{\"data\":[{\"time\":\"bad\",\"height\":1,\"type\":\"high\"}]}")]
    [InlineData("{\"data\":[{\"time\":\"2026-12-12T12:00:00Z\",\"height\":null,\"type\":\"high\"}]}")]
    [InlineData("not json")]
    public async Task InvalidPayloadIsNotCached(string payload)
    {
        var handler = new Handler(_ => new(HttpStatusCode.OK) { Content = new StringContent(payload) });
        Assert.Equal(503, (await Gateway(handler, Secret).GetAsync()).Status);
        Assert.Empty(Directory.GetFiles(Path.Combine(root, "App_Data", "tides"), "*.json"));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task GetAsync_ProviderHttpError_LogsOnlyStatusCode(HttpStatusCode statusCode)
    {
        var logger = new RecordingLogger();
        var handler = new Handler(_ => new(statusCode) { Content = new StringContent(Secret) });

        var reply = await Gateway(handler, Secret, logger).GetAsync();

        Assert.Equal(503, reply.Status);
        Assert.Equal("Tide provider is unavailable.", reply.Message);
        Assert.Null(reply.Json);
        Assert.Equal(1, handler.Calls);
        Assert.Equal((LogLevel.Warning, $"Stormglass returned HTTP {(int)statusCode}."), Assert.Single(logger.Entries));
    }

    private TideGateway Gateway(Handler handler, string? key, ILogger<TideGateway>? logger = null) => new(new HttpClient(handler),
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Stormglass:ApiKey"] = key }).Build(),
        new Environment(root), new Clock(), logger ?? NullLogger<TideGateway>.Instance);

    private sealed class RecordingLogger : ILogger<TideGateway>
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add((logLevel, formatter(state, exception)));
        }
    }

    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public int Calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Interlocked.Increment(ref Calls);
            return Task.FromResult(respond(request));
        }
    }
    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);
    }
    private sealed class Environment(string path) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "Test";
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = path;
        public string WebRootPath { get; set; } = path;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }
    public void Dispose() { if (Directory.Exists(root)) Directory.Delete(root, true); }
}
