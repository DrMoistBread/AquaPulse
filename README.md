# AquaPulse

A personal Madeira weather, marine conditions, and tide dashboard for planning fishing and spearfishing days. Built with Blazor WebAssembly on .NET 10.

## Run

Run the server project in Debug; it builds and serves both the Blazor client and the API on the same origin. No publish step or second process is needed:

```sh
dotnet run --project AquaPulse.Server/AquaPulse.Server.csproj --launch-profile http
```

Open `http://localhost:5156`. In Rider or Visual Studio, select `AquaPulse.Server` as the startup project and the `http` launch profile, then Debug. Backend breakpoints run in the server process. The development profile also exposes the Blazor WebAssembly debugging proxy for IDE/browser configurations that support client-side .NET debugging; attaching to the server alone does not attach a browser debugger. Browser debugging support depends on the IDE and browser.

For rebuilding during development:

```sh
dotnet watch --project AquaPulse.Server/AquaPulse.Server.csproj run --launch-profile http
```

The server references the client project and uses the Blazor hosting middleware/static web assets, so source styles, client framework files and the API are served together. Running the standalone browser project does not provide `/api/tides`.

For a deployable build, publish the server project; the referenced client assets are included automatically:

```sh
dotnet publish AquaPulse.Server/AquaPulse.Server.csproj -c Release
```

Publishing is not needed for local debugging. The local-only access restriction below still applies to published output until authentication/authorization are implemented.

Weather and marine forecasts still use Open-Meteo directly pending RF-API-01. Real tides now go through the server; the browser never receives a Stormglass key. Set `UseMockTides` to `true` in browser configuration for mock tides and republish.

The first restore downloads `Microsoft.AspNetCore.Components.WebAssembly.Server` (10.0.16, matching the client). An Internet connection to NuGet is required unless this package is already cached.

For local development only, create `AquaPulse.Server/appsettings.Local.json` (ignored by Git and excluded from publish output):

```json
{
  "Stormglass": {
    "ApiKey": "YOUR_API_KEY_HERE"
  }
}
```

For deployed configuration use the server environment variable `Stormglass__ApiKey`. Never put it in `wwwroot`, client configuration, a command committed to Git, or logs. Environment configuration overrides the local file. The previously local key was moved to the ignored file without printing it; replace it there locally, or set the environment variable in the eventual hosting service. Without a configured key, tides return a generic 503 and make no provider request; weather and marine remain independent.

**Local development only:** the current tide endpoint rejects non-loopback clients and cross-site browser requests. Authentication, authorization, monthly credit budgets and the full shared-cache policy are not implemented. Do not deploy or open this endpoint to other users yet. RF-SEG-01 is not fully accepted until credential exposure/replacement and deployed configuration are verified.

A minimal persistent reservation in `AquaPulse.Server/App_Data/tides` allows at most one Stormglass attempt per Madeira day, including failures, and shares successful responses within that day. It fails closed when storage is unavailable. Keep this folder outside public files and persistent across restarts; deleting it permits another attempt. This is a credential-protection migration, not completion of RF-API-02/03: shared weekly cache, stale-data provenance and provider credit budgets remain planned.

## Admission service (RF-AUT-01, in progress)

The server can initialize one administrator from the server-only settings `Access__AdminIssuer` and `Access__AdminSubject`. Leave both unset during normal local development. Set both only after confirming the provider's exact issuer and stable subject for the intended account. Changing them later does not grant another administrator role. The invitation lifetime defaults to one day and accepts a positive duration such as `Access__InvitationLifetime=00:30:00`.

Keep `AquaPulse.Server/App_Data/access` private and persistent. This single-instance store contains account identifiers, invitation hashes and suspension history. Removing it resets admission state. The service has no public endpoints yet. Future handlers must derive actor IDs and recipient identities from validated sessions and provider claims, and check active membership on each protected request. Keep the app local until access enforcement is complete.

## Data reliability

- Weather, ocean, and tides load independently. Each source reports failures and its last successful fetch time. Refresh checks weather and ocean freshness and respects the cache; it cannot force additional requests while data is fresh.
- Each HTTP attempt has a 12-second timeout, including reading the response body. Open-Meteo gets at most two attempts for network failures, timeouts, HTTP 408, 429, or 5xx. Permanent HTTP errors and invalid JSON are not retried. `Retry-After` is respected; delays over five seconds are reported instead of waiting or retrying early.
- Stormglass gets at most one request attempt per Madeira day in each browser cache, even when it fails. Attempts are recorded before sending, concurrent loads are serialized, and successful tide responses are cached. Mock tides do not consume quota.
- Forecast cache entries are separate for each source, exact coordinates, and time window. A seven-day hourly/daily snapshot is fetched once each Madeira day and also seeds the three-hour today/tomorrow cache. Once three hours have passed, only a two-day response is requested and merged by timestamp; later days keep the daily snapshot. Data is fetched only on visits/location loading or refresh, without background polling. Old snapshots up to 36 hours can be displayed after a failure with saved-data labels; tide fallback is limited to two days and must include today's events. Open-Meteo failures have a 15-minute cooldown (at least one hour for rate limits), extended to honor longer Retry-After headers.
- Corrupt or unavailable local storage does not prevent loading. An in-memory cache remains available for the session.
- Missing numeric readings remain nullable and display as `—`. Short daily arrays are padded with missing readings while preserving date indexes. Invalid, duplicated, or unordered forecast dates are rejected. Invalid hourly readings are skipped during daily averages.
- Weather and ocean forecast days are matched by date. Location changes cancel previous loads and reject late results. Switching clears old conditions immediately.
- Ratings require wind, swell, wind waves, and rain. Missing essential readings or stale weather/marine data for the selected day make the rating unavailable. A failed three-hour refresh does not invalidate the fresh daily snapshot for later days. Optional current and tide factors are skipped when unavailable.
- Requests and tide display use `Atlantic/Madeira`; API coordinates and SVG wind directions use culture-independent formatting. Weather visibility refers to air visibility.

The application can recover from expected network and data failures; cached data still requires an earlier successful fetch. It cannot provide live conditions when its providers are offline.

API references: [Open-Meteo weather](https://open-meteo.com/en/docs), [Open-Meteo marine](https://open-meteo.com/en/docs/marine-weather-api).

## Custom locations

Choose a city and select **Edit location** to save a spot name and decimal latitude/longitude. Overrides are stored in this browser; **Reset to city default** restores only the selected city. Saved coordinates are loaded before forecast requests, and changing only the name makes no API requests. Coordinate changes reuse fresh caches for that spot or fetch weather and marine data under the normal cache policy. Tides retain the shared Funchal reference. Cancel leaves the saved location unchanged.

## Hourly planning

Select any of the seven forecast days to compare all 24 hours in a horizontally scrollable table. The conditions column stays visible while scrolling sideways, and the hour headings stay pinned while scrolling vertically inside the table. Readings include temperature, sky, wind/gusts/direction, rain/probability, UV, air visibility, water temperature, swell and wind-wave height/period/direction, and current speed/direction. Missing readings stay as `—`. Weather and ocean series are joined by timestamp, rather than by array index. Stormglass data stays in separate tide charts and is not used in the hourly table.

Each day shows the appropriate weather and ocean fetch times: today/tomorrow use the three-hour snapshot; later days use the daily snapshot. Selecting a day or scrolling the hourly view never requests API data. The status and refresh controls remain at the bottom.

## Planned features

The first roadmap priorities are security and moving all provider integrations into a backend with persistent shared caches and credit budgets, especially for Stormglass, before sharing with additional users. These are planned changes; the current integration still runs in the browser.

See [the product and backend roadmap](docs/FEATURE_ROADMAP.md) for spot exposure, activity profiles, hourly planning windows, anytime sea observations, underwater visibility, forecast changes, and the shared API cache proposal.

The roadmap also records [preferred overall fishing conditions](docs/FEATURE_ROADMAP.md#preferred-overall-fishing-conditions): spot-specific wind direction, Beaufort force 3–7 across all spots, atmospheric pressure below 1010 hPa, and the three days before a new or full moon. These preferences are documented for future implementation.

## Verify

```sh
dotnet build AquaPulse.sln
dotnet test AquaPulse.Tests/AquaPulse.Tests.csproj
```

Tests use fake HTTP responses and browser storage without spending tide quota. They cover retry policies, cancellation, malformed and missing data, storage failures, cache freshness and isolation, tide validation, partial page outages, late responses after switching towns, three-hour expiry, daily rollover, seven-day preservation, request coalescing, failure cooldowns, hourly timestamp alignment, and browsing days without requests.
