using System.Net;
using System.Text.Json;
using AquaPulse.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AquaPulse.Tests;

public partial class WeatherServiceTests
{
    [Fact]
    public async Task WeekAndNearDayCachesDoNotOverwriteLaterDays()
    {
        var clock = new Clock();
        var today = MadeiraTime.FromUtc(clock.GetUtcNow()).Date;
        // Deliberately return seven days for the two-day fetch: merging must still protect later days.
        var (service, handler, _) = Create(n => Json(WeatherPayload(today, 7, n == 1 ? 10 : 30)), clock);
        var first = await service.GetWeatherAsync(32.6, -16.9);
        Assert.Equal(7, first.Data!.Daily.Time.Count);
        Assert.Equal(168, first.Data.Hourly.Time.Count);
        Assert.Contains("forecast_days=7", handler.Urls[0]);
        var weekUpdatedAt = first.ForecastUpdatedAt;
        clock.Advance(TimeSpan.FromHours(3));
        var refreshed = await service.GetWeatherAsync(32.6, -16.9);
        Assert.Equal(2, handler.Calls);
        Assert.Contains("forecast_days=2", handler.Urls[1]);
        Assert.Equal(weekUpdatedAt, refreshed.ForecastUpdatedAt);
        Assert.NotEqual(first.UpdatedAt, refreshed.UpdatedAt);
        Assert.Equal(30, HourlyForecastData.ForDay(today, refreshed.Data, null)[12].Temperature);
        Assert.Equal(31, HourlyForecastData.ForDay(today.AddDays(1), refreshed.Data, null)[12].Temperature);
        Assert.Equal(12, HourlyForecastData.ForDay(today.AddDays(2), refreshed.Data, null)[12].Temperature);
        Assert.Equal(16, HourlyForecastData.ForDay(today.AddDays(6), refreshed.Data, null)[23].Temperature);
        // Returning to cached days must not mutate the persisted seven-day snapshot.
        var cached = await service.GetWeatherAsync(32.6, -16.9);
        Assert.Equal(12, HourlyForecastData.ForDay(today.AddDays(2), cached.Data, null)[12].Temperature);
        Assert.Equal(2, handler.Calls);
    }

    [Fact]
    public async Task RepeatedVisitsWithinThreeHoursDoNotConsumeQuota()
    {
        var clock = new Clock();
        var today = MadeiraTime.FromUtc(clock.GetUtcNow()).Date;
        var (service, handler, _) = Create(_ => Json(WeatherPayload(today, 7, 10)), clock);
        await service.GetWeatherAsync(32.6, -16.9);
        clock.Advance(TimeSpan.FromHours(2.99));
        for (var i = 0; i < 20; i++)
        {
            var cached = await service.GetWeatherAsync(32.6, -16.9);
            HourlyForecastData.ForDay(today.AddDays(i % 7), cached.Data, null);
        }
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task MidnightFetchesOneNewWeekAndSeedsNearDayCache()
    {
        var clock = new Clock();
        var (service, handler, _) = Create(_ => Json(WeatherPayload(MadeiraTime.FromUtc(clock.GetUtcNow()).Date, 7, 10)), clock);
        await service.GetWeatherAsync(32.6, -16.9);
        clock.Advance(TimeSpan.FromHours(12));
        var result = await service.GetWeatherAsync(32.6, -16.9);
        Assert.Equal(2, handler.Calls);
        Assert.All(handler.Urls, url => Assert.Contains("forecast_days=7", url));
        Assert.Equal(7, result.Data!.Daily.Time.Count);
        Assert.Equal("2026-10-12", result.Data.Daily.Time[0]);
        Assert.Equal(result.UpdatedAt, result.ForecastUpdatedAt);
        await service.GetWeatherAsync(32.6, -16.9);
        Assert.Equal(2, handler.Calls);
    }

    [Fact]
    public async Task MarineUsesTheSameCachePolicyAndDetailedHourlyVariables()
    {
        var clock = new Clock();
        var today = MadeiraTime.FromUtc(clock.GetUtcNow()).Date;
        var (service, handler, _) = Create(n => Json(MarinePayload(today, n == 1 ? 7 : 2, n == 1 ? 1 : 2)), clock);
        var first = await service.GetMarineAsync(32.6, -16.9);
        Assert.Equal(168, first.Data!.Hourly.Time.Count);
        await service.GetMarineAsync(32.6, -16.9);
        Assert.Equal(1, handler.Calls);
        clock.Advance(TimeSpan.FromHours(3));
        var near = await service.GetMarineAsync(32.6, -16.9);
        Assert.Equal(2, handler.Calls);
        Assert.Contains("forecast_days=2", handler.LastUrl);
        Assert.Contains("ocean_current_velocity", handler.LastUrl);
        Assert.Contains("wind_wave_period", handler.LastUrl);
        var hours = HourlyForecastData.ForDay(today, null, near.Data);
        Assert.Equal(2, hours[12].SwellHeight);
        Assert.Equal(2, hours[12].CurrentKnots);
        Assert.Equal(1, HourlyForecastData.ForDay(today.AddDays(6), null, near.Data)[12].SwellHeight);
    }

    [Fact]
    public async Task FailedNearRefreshKeepsWeekFreshAndUsesCooldown()
    {
        var clock = new Clock();
        var today = MadeiraTime.FromUtc(clock.GetUtcNow()).Date;
        var (service, handler, storage) = Create(n => n == 1 ? Json(WeatherPayload(today, 7, 10)) : new(HttpStatusCode.BadRequest), clock);
        await service.GetWeatherAsync(32.6, -16.9);
        clock.Advance(TimeSpan.FromHours(3));
        var saved = await service.GetWeatherAsync(32.6, -16.9);
        Assert.True(saved.IsStale);
        Assert.False(saved.ForecastIsStale);
        Assert.Equal(7, saved.Data!.Daily.Time.Count);
        await service.GetWeatherAsync(32.6, -16.9);
        Assert.Equal(2, handler.Calls);
        var reloaded = new WeatherService(new HttpClient(handler) { BaseAddress = new("https://app.test/") }, new ConfigurationBuilder().Build(), storage, clock);
        Assert.True((await reloaded.GetWeatherAsync(32.6, -16.9)).IsStale);
        Assert.Equal(2, handler.Calls);
        clock.Advance(TimeSpan.FromMinutes(15));
        await service.GetWeatherAsync(32.6, -16.9);
        Assert.Equal(3, handler.Calls);
    }

    [Fact]
    public async Task ConcurrentForecastLoadsReuseTheSameFetch()
    {
        var clock = new Clock();
        var today = MadeiraTime.FromUtc(clock.GetUtcNow()).Date;
        var response = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var handler = new AsyncHandler((_, _) => { calls++; return response.Task; });
        var service = new WeatherService(new HttpClient(handler) { BaseAddress = new("https://app.test/") }, new ConfigurationBuilder().Build(), new Storage(), clock);
        var first = service.GetWeatherAsync(32.6, -16.9);
        var second = service.GetWeatherAsync(32.6, -16.9);
        response.SetResult(Json(WeatherPayload(today, 7, 10)));
        var results = await Task.WhenAll(first, second);
        Assert.All(results, r => Assert.NotNull(r.Data));
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task ChangingSelectedDayRendersHourlyDataWithoutAnyNewRequests()
    {
        var today = MadeiraTime.FromUtc(new Clock().GetUtcNow()).Date;
        var calls = 0;
        var handler = new AsyncHandler((request, _) =>
        {
            calls++;
            return Task.FromResult(Json(request.RequestUri!.Host.StartsWith("marine")
                ? MarinePayload(today, 7, 1) : WeatherPayload(today, 7, 10)));
        });
        var activator = new RecordingActivator();
        var clock = new Clock();
        using var provider = new ServiceCollection().AddLogging().AddSingleton(new LocationPreferences(new Storage()))
            .AddSingleton(new WeatherService(new HttpClient(handler) { BaseAddress = new("https://app.test/") }, new ConfigurationBuilder().Build(), new Storage(), clock))
            .AddSingleton<IComponentActivator>(activator).BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        var root = await renderer.Dispatcher.InvokeAsync(() => renderer.RenderComponentAsync<AquaPulse.Pages.Home>());
        var field = typeof(AquaPulse.Pages.Home).GetField("_selectedDay", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var rerender = typeof(ComponentBase).GetMethod("StateHasChanged", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        await renderer.Dispatcher.InvokeAsync(() =>
        {
            field.SetValue(activator.Home, 6);
            rerender.Invoke(activator.Home, null);
        });
        var html = await renderer.Dispatcher.InvokeAsync(root.ToHtmlString);
        Assert.Contains("Hourly conditions", html);
        Assert.Contains("23:00", html);
        Assert.Contains("Wind waves", html);
        Assert.Equal(3, calls); // Weather, marine and one same-origin tide request; browsing adds none.
        Assert.True(html.IndexOf("data-status", StringComparison.Ordinal) > html.IndexOf("hourly-table", StringComparison.Ordinal));
    }

    [Fact]
    public void HourlyReadingsAlignSourcesByTimestampAndKeepMissingValues()
    {
        var date = new DateTime(2026, 10, 11);
        var weather = new WeatherResponse { Hourly = new()
        {
            Time = new() { "2026-10-11T12:00", "broken", "2026-10-11T13:00" },
            Temperature = new() { 22, 99, 23 }, Visibility = new() { 10000 },
        }};
        var marine = new MarineResponse { Hourly = new()
        {
            Time = new() { "2026-10-11T13:00", "2026-10-11T12:00" },
            SwellHeight = new() { 2, 1 }, OceanCurrentVelocity = new() { 1.852, 3.704 },
        }};
        var hours = HourlyForecastData.ForDay(date, weather, marine);
        Assert.Equal(24, hours.Count);
        Assert.Equal(22, hours[12].Temperature);
        Assert.Equal(1, hours[12].SwellHeight);
        Assert.Equal(2, hours[12].CurrentKnots);
        Assert.Equal(10, hours[12].AirVisibilityKm);
        Assert.Equal(23, hours[13].Temperature);
        Assert.Equal(2, hours[13].SwellHeight);
        Assert.Null(hours[13].AirVisibilityKm);
        Assert.Null(hours[0].Temperature);
    }

    [Fact]
    public async Task HourlyTableShowsAllHoursAndHasNoTideData()
    {
        using var provider = new ServiceCollection().AddLogging().AddSingleton(new LocationPreferences(new Storage())).BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var root = await renderer.RenderComponentAsync<HourlyForecast>(ParameterView.FromDictionary(new Dictionary<string, object?>
                { ["Day"] = new DateTime(2026, 10, 11) }));
            return root.ToHtmlString();
        });
        Assert.Contains("00:00", html);
        Assert.Contains("23:00", html);
        Assert.Contains("Hourly readings are unavailable", html);
        Assert.Contains("Air visibility", html);
        Assert.DoesNotContain("Tide", html);
        Assert.DoesNotContain("Stormglass", html);
    }

    [Fact]
    public async Task FailedTideAttemptCannotBeRepeatedUntilNextMadeiraDay()
    {
        var clock = new Clock();
        var (service, handler, storage) = Create(_ => new(HttpStatusCode.TooManyRequests), clock);
        Assert.Null((await service.GetFunchalTidesAsync()).Data);
        await service.GetFunchalTidesAsync();
        Assert.Equal(1, handler.Calls);
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { }).Build();
        var reloaded = new WeatherService(new HttpClient(handler) { BaseAddress = new("https://app.test/") }, config, storage, clock);
        await reloaded.GetFunchalTidesAsync();
        Assert.Equal(1, handler.Calls);
        clock.Advance(TimeSpan.FromHours(12));
        await reloaded.GetFunchalTidesAsync();
        Assert.Equal(2, handler.Calls);
    }

    [Fact]
    public async Task TideCacheDoesNotRefreshAgainAtUtcMidnight()
    {
        var clock = new Clock();
        clock.Advance(TimeSpan.FromHours(11.5)); // 00:30 Madeira on Oct 12, still Oct 11 UTC.
        var (service, handler, _) = Create(_ => Json("""
            {"data":[{"time":"2026-10-12T06:00:00Z","height":1.2,"type":"high"}]}
            """), clock);
        Assert.NotNull((await service.GetFunchalTidesAsync()).Data);
        clock.Advance(TimeSpan.FromHours(1));
        Assert.NotNull((await service.GetFunchalTidesAsync()).Data);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task ProviderRetryAfterPersistsAcrossVisits()
    {
        var clock = new Clock();
        var (service, handler, _) = Create(_ =>
        {
            var result = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            result.Headers.RetryAfter = new(TimeSpan.FromHours(2));
            return result;
        }, clock);
        await service.GetWeatherAsync(32.6, -16.9);
        clock.Advance(TimeSpan.FromHours(1.5));
        await service.GetWeatherAsync(32.6, -16.9);
        Assert.Equal(1, handler.Calls);
        clock.Advance(TimeSpan.FromHours(0.5));
        await service.GetWeatherAsync(32.6, -16.9);
        Assert.Equal(2, handler.Calls);
    }

    private static string WeatherPayload(DateTime today, int days, double temperature)
    {
        var dates = Enumerable.Range(0, days).Select(i => today.AddDays(i).ToString("yyyy-MM-dd")).ToArray();
        var times = Enumerable.Range(0, days * 24).Select(i => today.AddHours(i).ToString("yyyy-MM-ddTHH:mm")).ToArray();
        var values = Enumerable.Range(0, days * 24).Select(i => temperature + i / 24).ToArray();
        return JsonSerializer.Serialize(new
        {
            current = new { time = today.AddHours(12).ToString("yyyy-MM-ddTHH:mm"), temperature_2m = temperature },
            daily = new { time = dates, temperature_2m_max = Enumerable.Range(0, days).Select(i => temperature + i).ToArray() },
            hourly = new { time = times, temperature_2m = values, wind_speed_10m = values, precipitation = values },
        });
    }

    private static string MarinePayload(DateTime today, int days, double swell)
    {
        var dates = Enumerable.Range(0, days).Select(i => today.AddDays(i).ToString("yyyy-MM-dd")).ToArray();
        var times = Enumerable.Range(0, days * 24).Select(i => today.AddHours(i).ToString("yyyy-MM-ddTHH:mm")).ToArray();
        var heights = Enumerable.Repeat(swell, days * 24).ToArray();
        var currents = Enumerable.Repeat(swell * 1.852, days * 24).ToArray();
        return JsonSerializer.Serialize(new
        {
            current = new { time = today.AddHours(12).ToString("yyyy-MM-ddTHH:mm"), swell_wave_height = swell },
            daily = new { time = dates, swell_wave_height_max = Enumerable.Repeat(swell, days).ToArray() },
            hourly = new { time = times, swell_wave_height = heights, ocean_current_velocity = currents },
        });
    }
}
