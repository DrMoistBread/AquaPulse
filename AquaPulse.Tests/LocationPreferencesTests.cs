using System.Reflection;
using AquaPulse.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AquaPulse.Tests;

public partial class WeatherServiceTests
{
    [Fact]
    public async Task LocationOverridesPersistAndResetOnlyTheSelectedCity()
    {
        var storage = new Storage();
        var preferences = new LocationPreferences(storage);
        await preferences.SaveAsync(new() { Id = "funchal", Name = "My reef", Latitude = 32.7, Longitude = -16.9 });
        await preferences.SaveAsync(new() { Id = "calheta", Name = "Harbour", Latitude = 32.8, Longitude = -17.2 });
        var restored = await new LocationPreferences(storage).LoadAsync();
        Assert.Equal("My reef", restored.Locations[0].Name);
        Assert.Equal(32.7, restored.Locations[0].Latitude);
        restored.Locations[0].Latitude = 0;
        Assert.Equal(32.7, (await preferences.LoadAsync()).Locations[0].Latitude);
        await preferences.ResetAsync("funchal");
        restored = await new LocationPreferences(storage).LoadAsync();
        Assert.Equal(32.6669, restored.Locations[0].Latitude);
        Assert.Equal("Funchal", restored.Locations[0].Name);
        Assert.Equal("Harbour", restored.Locations.Single(l => l.Id == "calheta").Name);
    }

    [Theory]
    [InlineData("", "32", "-16")]
    [InlineData("Spot", "91", "-16")]
    [InlineData("Spot", "32", "181")]
    [InlineData("Spot", "NaN", "-16")]
    [InlineData("Spot", "32", "Infinity")]
    [InlineData("Spot", "32,7", "-16")]
    public void InvalidLocationInputIsRejected(string name, string latitude, string longitude)
    {
        Assert.False(LocationPreferences.TryCreate("funchal", name, latitude, longitude, out _, out var error));
        Assert.NotNull(error);
    }

    [Fact]
    public async Task MissingSavedCoordinatesUseDefaultsWithoutDiscardingOtherSpots()
    {
        var storage = new Storage();
        storage.Values["aquapulse:locations:v1"] = """
            {"funchal":{"name":"Broken"},"calheta":{"name":"Valid","latitude":32.7,"longitude":-17.1}}
            """;
        var result = await new LocationPreferences(storage).LoadAsync();
        Assert.Equal(32.6669, result.Locations[0].Latitude);
        Assert.Equal("Valid", result.Locations.Single(l => l.Id == "calheta").Name);
        Assert.NotNull(result.Message);
    }

    [Fact]
    public async Task UnavailableStorageStillKeepsLocationForTheSession()
    {
        var preferences = new LocationPreferences(new Storage { FailReads = true, FailWrites = true });
        var result = await preferences.SaveAsync(new() { Id = "funchal", Name = "Reef", Latitude = 32.7, Longitude = -16.9 });
        Assert.Contains("this session", result.Message);
        Assert.Equal("Reef", (await preferences.LoadAsync()).Locations[0].Name);
    }

    [Fact]
    public async Task SavedSpotLoadsBeforeForecastAndRenameDoesNotFetch()
    {
        var storage = new Storage();
        var preferences = new LocationPreferences(storage);
        await preferences.SaveAsync(new() { Id = "funchal", Name = "Reef", Latitude = 32.7, Longitude = -16.9 });
        var handler = new Handler(_ => Json(Forecast));
        var activator = new RecordingActivator();
        using var provider = new ServiceCollection().AddLogging().AddSingleton(preferences)
            .AddSingleton(ServiceFor(handler)).AddSingleton<IComponentActivator>(activator).BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        await renderer.Dispatcher.InvokeAsync(() => renderer.RenderComponentAsync<Home>());
        Assert.Equal(3, handler.Calls);
        Assert.All(handler.Urls.Where(url => !url.EndsWith("/api/tides")), url => Assert.Contains("latitude=32.7", url));
        Assert.Single(handler.Urls.Where(url => url.EndsWith("/api/tides")));
        var save = typeof(Home).GetMethod("SaveLocationAsync", BindingFlags.NonPublic | BindingFlags.Instance)!;
        async Task Save(Location location) => await renderer.Dispatcher.InvokeAsync(async () =>
            await (Task)save.Invoke(activator.Home, new object[] { location })!);
        await Save(new() { Id = "funchal", Name = "Renamed reef", Latitude = 32.7, Longitude = -16.9 });
        Assert.Equal(3, handler.Calls);
        await Save(new() { Id = "funchal", Name = "Another reef", Latitude = 32.8, Longitude = -16.8 });
        Assert.Equal(5, handler.Calls);
        await Save(new() { Id = "funchal", Name = "Original reef", Latitude = 32.7, Longitude = -16.9 });
        Assert.Equal(5, handler.Calls); // Reuse the original spot's fresh forecast caches.
        Assert.Equal("Original reef", (await preferences.LoadAsync()).Locations[0].Name);
    }
}
