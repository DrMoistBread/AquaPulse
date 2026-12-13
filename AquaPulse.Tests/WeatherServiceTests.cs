using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.JSInterop;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using AquaPulse.Pages;
using System.Reflection;
using Xunit;

namespace AquaPulse.Tests;

public partial class WeatherServiceTests
{
    private static readonly string Forecast = """
        {"current":{"time":"2026-10-11T12:00","temperature_2m":22,"wind_speed_10m":null},
         "daily":{"time":["2026-10-11","2026-10-12"],"temperature_2m_max":[23]},
         "hourly":{"time":["2026-10-11T12:00","broken","2026-10-11T14:00"],"visibility":[null,5000,10000],"uv_index":[4]}}
        """;

    [Fact]
    public async Task NullableAndShortSeriesArePreservedWithoutInventingZeroes()
    {
        var (service, _, _) = Create(_ => Json(Forecast));
        var result = await service.GetWeatherAsync(32.6, -16.9);
        var data = Assert.IsType<WeatherResponse>(result.Data);
        Assert.Null(data.Current.WindSpeed);
        Assert.Equal(2, data.Daily.TempMax.Count);
        Assert.Null(data.Daily.TempMax[1]);
        Assert.Null(data.Daily.WindSpeedMax[0]);
        Assert.Equal((4d, (double?)null), service.GetCurrentHourlyReadings(data));
        Assert.Equal(10d, service.ComputeDailyVisibility(data)[new DateTime(2026, 10, 11)]);
        Assert.Equal("Unavailable", ScoreCalculator.Spearfishing(null, 0, 0, 0, null).Label);
    }

    [Fact]
    public async Task TransientFailureRetriesAndRecovers()
    {
        var (service, handler, _) = Create(n => n == 1 ? new(HttpStatusCode.ServiceUnavailable) : Json(Forecast));
        var result = await service.GetWeatherAsync(32.6, -16.9);
        Assert.NotNull(result.Data);
        Assert.Equal(2, handler.Calls);
    }

    [Theory]
    [InlineData(400)]
    [InlineData(401)]
    [InlineData(403)]
    public async Task PermanentErrorsAreNotRetried(int status)
    {
        var (service, handler, _) = Create(_ => new((HttpStatusCode)status));
        var result = await service.GetWeatherAsync(32.6, -16.9);
        Assert.Null(result.Data);
        Assert.NotNull(result.Message);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task LongRetryAfterDoesNotHoldPageOrRetryEarly()
    {
        var (service, handler, _) = Create(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            response.Headers.RetryAfter = new(TimeSpan.FromMinutes(1));
            return response;
        });
        var result = await service.GetWeatherAsync(32.6, -16.9);
        Assert.Contains("limit", result.Message);
        Assert.Equal(1, handler.Calls);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{\"daily\":{\"time\":[\"bad\"]}}")]
    [InlineData("{\"daily\":{\"time\":[\"2026-10-12\",\"2026-10-11\"]}}")]
    public async Task InvalidPayloadReturnsAnError(string payload)
    {
        var (service, handler, _) = Create(_ => Json(payload));
        var result = await service.GetWeatherAsync(32.6, -16.9);
        Assert.Null(result.Data);
        Assert.NotNull(result.Message);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task CorruptOrBlockedStorageDoesNotBreakNetworkData()
    {
        var (service, _, storage) = Create(_ => Json(Forecast));
        storage.Corrupt = true;
        storage.FailWrites = true;
        Assert.NotNull((await service.GetWeatherAsync(32.6, -16.9)).Data);
        storage.FailReads = true;
        Assert.NotNull((await service.GetWeatherAsync(32.7, -16.9)).Data);
    }

    [Fact]
    public async Task ThreeHourCacheAvoidsRequestsAndRefreshesOnlyNearDays()
    {
        var clock = new Clock();
        var (service, handler, _) = Create(_ => Json(Forecast), clock);
        await service.GetWeatherAsync(32.6, -16.9);
        var cached = await service.GetWeatherAsync(32.6, -16.9);
        Assert.NotNull(cached.Data);
        Assert.False(cached.IsStale);
        Assert.Equal(1, handler.Calls);
        clock.Advance(TimeSpan.FromHours(3));
        await service.GetWeatherAsync(32.6, -16.9);
        Assert.Contains("forecast_days=2", handler.LastUrl);
        Assert.Equal(2, handler.Calls);
        await service.GetWeatherAsync(32.7, -17.1);
        Assert.Equal(3, handler.Calls);
    }

    [Fact]
    public async Task FailedRefreshUsesOnlyMatchingSavedDataAndMarksItStale()
    {
        var clock = new Clock();
        var (service, handler, _) = Create(n => n == 1 ? Json(Forecast) : new(HttpStatusCode.BadRequest), clock);
        await service.GetWeatherAsync(32.6, -16.9);
        clock.Advance(TimeSpan.FromHours(3));
        var stale = await service.GetWeatherAsync(32.6, -16.9);
        Assert.NotNull(stale.Data);
        Assert.True(stale.IsStale);
        Assert.Contains("saved", stale.Message);
        Assert.Null((await service.GetWeatherAsync(32.7, -17.1)).Data);
        Assert.Equal(3, handler.Calls);
    }

    [Fact]
    public async Task PersistentCacheWorksAcrossServiceInstances()
    {
        var (service, _, storage) = Create(_ => Json(Forecast));
        await service.GetWeatherAsync(32.6, -16.9);
        var handler = new Handler(_ => new(HttpStatusCode.BadRequest));
        var reloaded = new WeatherService(new HttpClient(handler), new ConfigurationBuilder().Build(), storage, new Clock());
        var result = await reloaded.GetWeatherAsync(32.6, -16.9);
        Assert.NotNull(result.Data);
        Assert.False(result.IsStale);
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task OldPersistentCacheIsLabeledWhenNetworkFails()
    {
        var (service, _, storage) = Create(_ => new(HttpStatusCode.BadRequest));
        storage.Values["aquapulse:weather:v3:latitude=32.6&longitude=-16.9:week"] =
            $"{{\"data\":{Forecast},\"updatedAt\":\"{new Clock().GetUtcNow().AddHours(-4):O}\"}}";
        var result = await service.GetWeatherAsync(32.6, -16.9);
        Assert.NotNull(result.Data);
        Assert.True(result.IsStale);
        Assert.Contains("saved", result.Message);
    }

    [Fact]
    public async Task ExpiredCacheIsNotUsedOnFailure()
    {
        var (service, _, storage) = Create(_ => new(HttpStatusCode.BadRequest));
        storage.Values["aquapulse:weather:v3:latitude=32.6&longitude=-16.9:week"] =
            $"{{\"data\":{Forecast},\"updatedAt\":\"{new Clock().GetUtcNow().AddHours(-49):O}\"}}";
        var result = await service.GetWeatherAsync(32.6, -16.9);
        Assert.Null(result.Data);
        Assert.False(result.IsStale);
    }

    [Fact]
    public async Task NetworkFailureAndTimeoutReturnAnErrorAfterBoundedAttempts()
    {
        foreach (var error in new Exception[] { new HttpRequestException(), new TaskCanceledException() })
        {
            var (service, handler, _) = Create(_ => throw error);
            var result = await service.GetWeatherAsync(32.6, -16.9);
            Assert.Null(result.Data);
            Assert.NotNull(result.Message);
            Assert.Equal(2, handler.Calls);
        }
    }

    [Fact]
    public async Task CallerCancellationStopsLoading()
    {
        var (service, handler, _) = Create(_ => Json(Forecast));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GetWeatherAsync(32.6, -16.9, cancellation.Token));
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task CoordinatesDoNotDependOnBrowserCulture()
    {
        var old = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("pt-PT");
            var (service, handler, _) = Create(_ => Json(Forecast));
            await service.GetWeatherAsync(32.6, -16.9);
            Assert.Contains("latitude=32.6&longitude=-16.9", handler.LastUrl);
        }
        finally { CultureInfo.CurrentCulture = old; }
    }

    [Fact]
    public async Task TidesDoNotRetryQuotaOrServerFailures()
    {
        var (service, handler, _) = Create(_ => new(HttpStatusCode.ServiceUnavailable));
        var result = await service.GetFunchalTidesAsync();
        Assert.Null(result.Data);
        Assert.NotNull(result.Message);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task BrowserNeverSendsProviderCredentialEvenWithLegacyConfiguration()
    {
        var handler = new Handler(_ => new(HttpStatusCode.ServiceUnavailable));
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["StormglassApiKey"] = "legacy-test-secret" }).Build();
        var service = new WeatherService(new HttpClient(handler) { BaseAddress = new("https://app.test/") },
            config, new Storage(), new Clock());
        await service.GetFunchalTidesAsync();
        Assert.Equal("https://app.test/api/tides", handler.LastUrl);
        Assert.False(handler.HadAuthorization);
    }

    [Fact]
    public async Task TideRequestsAreSerializedAndShareDailyCache()
    {
        var (service, handler, _) = Create(_ => Json("""
            {"data":[{"time":"2026-10-11T12:00:00Z","height":1.2,"type":"high"},
                     {"time":"2026-10-11T18:00:00Z","height":0.3,"type":"low"}]}
            """));
        var results = await Task.WhenAll(service.GetFunchalTidesAsync(), service.GetFunchalTidesAsync());
        Assert.All(results, result => Assert.Equal(2, result.Data!.Count));
        Assert.Equal(1, handler.Calls);
        Assert.Equal("https://app.test/api/tides", handler.LastUrl);
        Assert.Equal(new DateTime(2026, 10, 11, 13, 0, 0), results[0].Data![0].Time);
    }

    [Theory]
    [InlineData("{\"data\":[{\"time\":\"2026-10-11T12:00Z\",\"type\":\"high\"}]}")]
    [InlineData("{\"data\":[{\"time\":\"bad\",\"height\":1,\"type\":\"high\"}]}")]
    [InlineData("{\"data\":[{\"time\":\"2026-10-11T12:00Z\",\"height\":1,\"type\":\"unknown\"}]}")]
    public async Task InvalidTideEventsDoNotCrash(string payload)
    {
        var (service, _, _) = Create(_ => Json(payload));
        Assert.Null((await service.GetFunchalTidesAsync()).Data);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task PageRendersPartialAndFailedSourcesWithoutCrashing(bool weatherWorks, bool marineWorks)
    {
        var handler = new AsyncHandler((request, _) => Task.FromResult(
            (request.RequestUri!.Host.StartsWith("marine") ? marineWorks : weatherWorks)
                ? Json(Forecast) : new(HttpStatusCode.BadRequest)));
        var service = ServiceFor(handler);
        using var provider = new ServiceCollection().AddLogging().AddSingleton(new LocationPreferences(new Storage())).AddSingleton(service).BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var root = await renderer.RenderComponentAsync<Home>();
            return root.ToHtmlString();
        });
        Assert.Contains("Refresh conditions", html);
        Assert.DoesNotContain("Loading conditions", html);
        if (weatherWorks) Assert.Contains("Daily forecast", html);
        else Assert.Contains("Weather is unavailable", html);
        if (!marineWorks) Assert.Contains("Ocean conditions unavailable", html);
    }

    [Fact]
    public async Task OlderLocationRequestsCannotOverwriteNewLocation()
    {
        var oldWeather = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var oldMarine = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var handler = new AsyncHandler((request, _) =>
        {
            // Ignore cancellation in the old transport to exercise late response protection.
            if (request.RequestUri!.Query.Contains("latitude=32.6489"))
                return request.RequestUri.Host.StartsWith("marine") ? oldMarine.Task : oldWeather.Task;
            return Task.FromResult(Json(Forecast.Replace("22", "42")));
        });
        var activator = new RecordingActivator();
        using var provider = new ServiceCollection().AddLogging().AddSingleton(new LocationPreferences(new Storage())).AddSingleton(ServiceFor(handler))
            .AddSingleton<IComponentActivator>(activator).BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        var root = await renderer.Dispatcher.InvokeAsync(() => renderer.RenderComponentAsync<Home>());
        var select = typeof(Home).GetMethod("SelectLocation", BindingFlags.NonPublic | BindingFlags.Instance)!;
        Task? oldLoad = null;
        await renderer.Dispatcher.InvokeAsync(() => { oldLoad = (Task)select.Invoke(activator.Home, new object[] { 1 })!; });
        await renderer.Dispatcher.InvokeAsync(async () => await (Task)select.Invoke(activator.Home, new object[] { 2 })!);
        oldWeather.SetResult(Json(Forecast.Replace("22", "31")));
        oldMarine.SetResult(Json(Forecast.Replace("22", "31")));
        await oldLoad!;
        var html = await renderer.Dispatcher.InvokeAsync(root.ToHtmlString);
        Assert.Contains("Ribeira Brava", html);
        Assert.Contains("hero-card__temp\">42", html);
        Assert.DoesNotContain("hero-card__temp\">31", html);
    }

    private static WeatherService ServiceFor(HttpMessageHandler handler) => new(
        new HttpClient(handler) { BaseAddress = new("https://app.test/") },
        new ConfigurationBuilder().Build(), new Storage(), new Clock());

    private sealed class AsyncHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            respond(request, cancellationToken);
    }

    private sealed class RecordingActivator : IComponentActivator
    {
        public Home? Home;
        public IComponent CreateInstance(Type componentType)
        {
            var instance = (IComponent)Activator.CreateInstance(componentType)!;
            if (instance is Home home) Home = home;
            return instance;
        }
    }

    private static HttpResponseMessage Json(string payload) => new(HttpStatusCode.OK)
        { Content = new StringContent(payload, System.Text.Encoding.UTF8, "application/json") };

    private static (WeatherService Service, Handler Handler, Storage Storage) Create(Func<int, HttpResponseMessage> respond, Clock? clock = null)
    {
        var handler = new Handler(respond);
        var storage = new Storage();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { }).Build();
        return (new(new HttpClient(handler) { BaseAddress = new("https://app.test/") }, config, storage, clock ?? new Clock()), handler, storage);
    }

    private sealed class Clock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 10, 11, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan duration) => _now += duration;
    }

    private sealed class Handler(Func<int, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public int Calls;
        public bool HadAuthorization;
        public string? LastUrl;
        public List<string> Urls { get; } = new();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            HadAuthorization |= request.Headers.Contains("Authorization");
            LastUrl = request.RequestUri!.ToString();
            Urls.Add(LastUrl);
            return Task.FromResult(respond(++Calls));
        }
    }

    private sealed class Storage : IJSRuntime
    {
        public Dictionary<string, string> Values { get; } = new();
        public bool Corrupt;
        public bool FailReads;
        public bool FailWrites;
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            InvokeAsync<TValue>(identifier, CancellationToken.None, args);
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            if (identifier == "localStorage.getItem")
            {
                if (FailReads) throw new JSException("Storage blocked");
                var value = Corrupt ? "broken" : Values.GetValueOrDefault((string)args![0]!);
                return ValueTask.FromResult((TValue)(object?)value!);
            }
            if (FailWrites) throw new JSException("Storage full");
            Values[(string)args![0]!] = (string)args[1]!;
            return ValueTask.FromResult(default(TValue)!);
        }
    }
}
