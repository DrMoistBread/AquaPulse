# AquaPulse product and backend roadmap

A reference for future implementation, agreed on 11 October 2026. The feature proposals and shared backend are planned work, not implemented functionality. The browser cache described below is already implemented. Priorities updated on 3 December 2026: security first, followed by backend ownership of all provider integrations and shared quota protection, before new product features.

AquaPulse is a personal Madeira fishing and spearfishing planner, with possible sharing among friends later. Prioritize useful decisions, low API consumption, and clear distinctions between forecasts and observations.

Detailed specification: [functional requirements and acceptance criteria](FUNCTIONAL_REQUIREMENTS.md), including dependencies and implementation order.

## Priority 1. Security before sharing

**Purpose:** Protect provider credentials, access to the application, and API credits before adding users.

- Replace the Stormglass key currently present in public browser configuration and remove it from frontend configuration and build output. Treat the exposed key as compromised; removing it from the file alone is insufficient. Never record the replacement in source control.
- Store provider secrets only in server configuration or environment secrets. Exclude secrets from responses, logs, error messages, and repository history.
- Require authentication for the shared app and authorize backend access. Use HTTPS, validate inputs, and enforce server-side request limits and provider budgets. Browser controls and CORS do not enforce a credit budget.
- Expose only the specific AquaPulse operations needed by the app; do not create an arbitrary provider URL proxy or accept client-controlled provider credentials, variables, or refresh overrides.

**Done when:** Frontend assets and API responses contain no provider secrets, the exposed key has been replaced, unauthorized requests cannot trigger provider calls, and abuse or repeated refreshes cannot bypass server budgets. Complete this together with Priority 2 before sharing the app.

### Authentication and authorization scope

Before sharing, deliver invitation-only admission, controlled administrator setup, identity-provider login, session expiry/logout and immediate suspension across devices. Enforce administrator/user permissions and ownership on every backend operation, including export/import; users cannot manage quotas or read another user's private observations. Shared forecast caches remain reusable across authorized users, independently of private data. See RF-AUT-01–03 in the requirements document.

## Priority 2. All provider APIs in the backend; minimize credits

**Purpose:** Make API consumption depend on shared data freshness, rather than the number of users, browsers, or sessions. Minimizing provider credits, especially Stormglass, is a primary design constraint.

Move all external weather, marine, and tide API integration into the backend: requests, credentials, response validation, timeouts, retries, cooldowns, quota accounting, and persistent caches. The frontend calls only the AquaPulse API; its optional display cache cannot authorize provider requests. See [Shared backend and API cache](#shared-backend-and-api-cache) for the architecture.

- Reuse the same cached snapshot across users and sessions. Opening the app, changing day, or clicking refresh must not bypass freshness rules or consume credits when suitable data is cached.
- Keep provider fetching on demand, with no background polling or location preloading. Request only the variables and forecast horizon required; do not add provider calls for new product features when cached data is sufficient.
- Stormglass tides use one shared Funchal reference for all users and spots. Enforce **at most one upstream attempt per Madeira day for the whole application**, including failures, with no automatic retry or user force-refresh bypass. Reuse a still-valid snapshot without making that daily attempt when it already covers the required period.
- Persist and atomically reserve the Stormglass attempt before sending the request. Concurrent requests, process restarts, or multiple server instances must not spend that allowance again. If the persistent quota ledger is unavailable, do not call Stormglass.
- Configure hard provider credit budgets, with Stormglass daily and monthly limits evaluated before every attempt. Count failed attempts conservatively and track provider quota units separately from HTTP requests; never assume one request always costs one credit. Confirm the account's charging rules during implementation.
- When a budget is exhausted or a provider fails, serve a valid cached response, label permitted stale data, or show unavailable data under the existing freshness limits. Do not spend extra credits to hide an outage.
- Show server-side usage and remaining budgets without exposing secrets. Confirm quota usage from provider responses or account information where available; keep estimates explicit.

**Done when:** Multiple users share one upstream refresh, Stormglass allowances survive restarts and concurrency, exhausted budgets block requests, and browser actions cannot force additional provider consumption. Prove these cases with automated tests before adding users.

## 1. Spot exposure and shelter

**Purpose:** Interpret forecasts for the actual fishing or spearfishing spot.

Extend saved locations with coastline orientation, exposed swell directions, known shelter, and notes about entry and exit. Interpret wind and swell direction relative to that spot. Include swell period when explaining conditions rather than relying on wave height alone.

Start with manually entered spot information and transparent rules. A spot assessment should explain its assumptions; shelter and coastal effects are estimates, not guarantees of actual conditions.

**API impact:** No extra provider requests for the spot metadata or calculations. Forecast fetching retains the existing coordinate cache policy.

**Done when:** A spot can save exposure information, and its assessment explains how forecast wind and swell interact with that exposure.

## 2. Best hourly windows

**Purpose:** Answer “when does the forecast look most favorable?” without requiring a full table scan.

Identify consecutive favorable hours for the selected day and activity. Show the window and the reasons, such as lower wind early in the morning or increasing swell afterward. If no window meets the selected limits, say so. Missing essential data must prevent a confident recommendation.

Use the existing cached hourly forecasts. Describe windows as forecast suitability, not confirmation that entering the water is safe.

**API impact:** No extra requests.

**Done when:** A day shows its most favorable window, its main constraints, and an explanation consistent with the hourly table.

## 3. Activity profiles and personal limits

**Purpose:** Assess conditions according to how the spot will be used.

Support shore fishing, boat fishing, and spearfishing profiles, with configurable limits for wind, gusts, swell height, swell period, and current where data is available. Keep individual factors visible alongside the overall assessment. A poor critical factor should not be hidden by an otherwise favorable average.

Start with understandable user settings rather than universal safety thresholds. Profile rules should be visible and editable.

### Preferred overall fishing conditions

Personal fishing preferences recorded on 12 October 2026. Use these as the target combination for the best overall fishing conditions when implementing fishing assessments and hourly windows:

- **Wind direction:** Set the favorable direction for each chosen fishing spot, based on its exposure and shelter. There is no single preferred direction across all spots.
- **Wind force:** Preferred range of **Beaufort force 3–7**, inclusive, across all spots.
- **Atmospheric pressure:** **Below 1010 hPa**, across all spots.
- **Moon timing:** Favor the **three days before a new moon or full moon**, across all spots.

Wind force, atmospheric pressure, and moon timing are shared fishing preferences; only favorable wind direction depends on the selected spot. These are planned personal suitability rules, not changes to the current scoring implementation or spearfishing defaults. Future assessments should show which preferences are met and leave unavailable factors unknown. Atmospheric pressure must be added to the forecast data before it can be evaluated.

**API impact:** No extra requests; use available cached readings.

**Done when:** Changing the activity or limits changes the assessment and hourly windows, with a clear explanation of which factors caused the change.

## 4. Underwater visibility observations

**Purpose:** Keep atmospheric visibility distinct from visibility in the water.

Label the existing forecast reading explicitly as air visibility. Allow a manual underwater visibility estimate, in metres or a qualitative category, when the user actually has that information. Surface observations must not be treated as measurements of underwater visibility.

Do not present a precise underwater visibility forecast without an appropriate source and validation. A future experimental indicator could use observations and conditions, but must explain uncertainty and remain distinct from measured visibility.

**API impact:** No extra requests for manual observations. Evaluate any new data source separately before introducing it.

**Done when:** Air visibility and underwater observations cannot be confused, and unknown underwater visibility stays unknown.

## 5. Anytime sea observations and optional trip journal

**Purpose:** Learn how forecasts compare with local reality, even without a fishing trip.

The user can add feedback on any day and at any time when they can see the sea. Going fishing or spearfishing is not required. A trip journal is an optional extension of this observation system, not a prerequisite.

### Quick observation

Record:

- Spot and actual observation date/time, defaulting to now but allowing an earlier time.
- “Better / about the same / worse than forecast,” with a visible reference to the forecast being compared.
- Optional notes or specific observations, such as calmer waves, stronger wind, or more shore break than expected.
- Observation context: viewing from land, on a boat, or in the water.
- Underwater visibility or current only when the user has information to report; all detailed fields remain optional.

The comparison means **observed sea conditions versus the forecast for that spot and time**, not fishing success or fish abundance. Permit multiple observations for a spot on the same day. Keep observation time distinct from the time the entry was saved.

Offer a fast entry from the selected spot. If no matching forecast is available, still allow an observation and notes, but do not invent a forecast comparison.

### Preserve the comparison

Save the relevant forecast values and their fetch times with the observation when available. Later forecast refreshes must not change what the original feedback referred to. For a backdated observation, use a retained matching snapshot if available; otherwise explain that the original forecast is unavailable.

Save only observations and compact associated forecast snapshots initially, rather than continuously archiving every forecast. Observation storage may start in the browser with an export/import option for backup; this does not delay the provider backend, which is an earlier priority. Shared observation storage can follow separately.

### Optional trip details

An observation can optionally be associated with a fishing or spearfishing session, adding activity, duration, and notes. Keep the quick sea-feedback flow usable without these fields.

### Future learning

Use accumulated observations to reveal recurring differences at each spot. Begin with summaries that the user can inspect. Do not automatically recalibrate scores from a few subjective entries; consider observation context, sample size, and contradictory reports first.

**API impact:** Recording feedback must not trigger provider requests. Attach existing cached forecast data when available.

**Done when:** The user can quickly record sea feedback without a trip, revisit the original comparison, and add multiple observations at different times without spending API quota.

## 6. Forecast changes since the last check

**Purpose:** Show whether a planned outing's forecast has improved or deteriorated.

Compare successive cached forecasts for the same spot and forecast hours. Highlight meaningful changes such as tomorrow morning's increased swell or decreased wind. Show the old and new values, their fetch times, and the period affected.

Retain a compact previous snapshot during normal refreshes. Do not compare different locations, shifted daily indexes, or daily averages against hourly values. Establish meaningful change thresholds to avoid noisy notices. Do not imply a trend when either snapshot lacks the necessary data.

**API impact:** No extra requests or background polling; compare results of existing scheduled-by-cache refreshes.

**Done when:** A normal forecast refresh can explain meaningful changes for matching times, with no notice when nothing materially changed.

## 7. Desktop planning experience

Provide a desktop web presentation for detailed planning: day/hour exploration, activity rules, spot configuration and explanations. Save personal settings and the selected spot/day/profile in the backend so the same user can resume on a phone. Version writes to prevent silent overwrites between devices. The desktop uses the same shared snapshots and does not add provider calls for navigation or rule changes. See RF-DESK-01–03.

## 8. Mobile quick-check experience

Provide a responsive mobile web presentation for quick checks of the selected spot and day, essential conditions, assessment and per-source freshness, with touch-accessible hourly detail. Show unavailable/stale data clearly and keep refresh subject to global cache and credit limits. Reuse the same account, backend and rules as desktop. Confirmed delivery preference: launch and validate the responsive web version first. Evaluate an installable PWA (home-screen shortcut and standalone window where supported) as a later web enhancement, without promising offline support. Reconsider dedicated iOS/Android apps and native widgets only if adoption and demonstrated usefulness justify them. Native apps and guaranteed offline operation are outside the current scope. See RF-MOB-01–03.

### PWA roadmap after responsive web validation

- **PWA-01 — Installation.** Add a web app manifest, icons and a service worker. Test installation and standalone launch on Android and iOS.
- **PWA-02 — Offline access and updates.** Cache application assets and reuse locally saved forecasts within existing freshness limits. Show offline status and timestamps per source. Test offline startup, reconnection and app updates without bypassing provider quotas.
- **PWA-03 — Optional alerts.** Evaluate opt-in push notifications for selected spots and personal conditions where supported.

## Cross-feature requirements

- Preserve the current low-consumption approach: daily seven-day snapshots, three-hour today/tomorrow caches, and no provider calls just for browsing or submitting observations.
- Keep Stormglass tides separate from hourly forecasts. After migration, enforce the attempt policy globally in the backend, never per user or browser.
- Clearly label tides as the shared Funchal reference. Do not infer local slack current solely from high/low tide times.
- Distinguish forecast suitability, observed conditions, and uncertainty. Missing data must remain visible.
- Complete security and shared provider caching before new product features or access by additional users; see [Shared backend and API cache](#shared-backend-and-api-cache).

## Suggested implementation order

1. Security: replace the exposed key, protect server secrets, and enforce authenticated access and request limits.
2. Move all provider integrations into the backend with persistent shared caches and hard credit budgets, especially Stormglass. Deliver and validate steps 1–2 together before sharing.
3. Spot exposure and shelter. Authentication and authorization flows must already be accepted as part of security.
4. Activity profiles and personal limits, providing the rules needed by hourly windows.
5. Best hourly windows. Deliver desktop planning and mobile quick checks as their dependencies become available, including secure cross-device context and settings.
6. Anytime sea observations, including clear air/underwater visibility distinctions.
7. Forecast change comparisons.
8. Observation summaries and optional trip details as real observations accumulate.

After the two mandatory priorities, product features can be implemented independently where practical. Update this document with implementation status and decisions as work progresses.

## Shared backend and API cache

The current app uses a persistent browser cache: today/tomorrow refresh no more often than every three hours, the seven-day snapshot refreshes once each Madeira day, and tides get at most one request attempt per Madeira day. A first seven-day request also fills the today/tomorrow cache, avoiding duplicate initial requests. This is per source, per visited location, per browser. No towns are preloaded and no background polling runs.

### Required backend migration (Priority 2)

Add a small ASP.NET Core API beside the Blazor app. Preserve forecast freshness and hourly display while moving all provider integration logic and caches into that API. The existing per-browser limits become application-wide server limits. The browser requests AquaPulse data from the API, and many users then reuse the same upstream snapshots.

Suggested routes:

- `GET /api/conditions/{location}`: weather and marine snapshots plus separate fetch timestamps for the week and today/tomorrow. Resolve the saved spot to its effective coordinates. Key forecast caches by provider, validated coordinates, requested variables, and forecast window so equivalent requests share snapshots even when spot names or users differ. Renaming a spot must not invalidate its forecast cache. Validate coordinate ranges and limit creation or refresh of distinct coordinate keys so custom spots cannot exhaust the upstream budget. Decide coordinate precision explicitly before implementation; rounding must not silently move a coastal spot between land and sea.
- `GET /api/tides`: one island-wide tide snapshot, reused by everyone.

Persist the week/near snapshots and tide-attempt ledger in SQLite on the server. Keep a small in-memory copy for fast reads. Persistence matters: server restarts must not spend the same day's tide allowance again. Serialize refreshes for each cache key so simultaneous friends trigger one upstream request. Enforce tide reservations and budget updates atomically in persistent storage; a process-local lock alone is insufficient across multiple instances. If scaling beyond one instance, use shared storage and coordination before enabling additional instances. For one application instance, this needs no Redis or separate database server.

Keep refresh on demand. The first visitor after expiry updates the appropriate window; subsequent visitors reuse it. A daily seven-day fetch seeds the three-hour cache. Later visits refresh only today and tomorrow. Failed Open-Meteo requests have a cooldown and respect the provider's `Retry-After`; failed tide requests wait until the next Madeira day.

Move the Stormglass key into server configuration or an environment secret. It must not be returned in the browser response. For access by friends, add simple authentication and a server request budget; client-side cache TTLs alone cannot enforce quotas across users. Track each provider separately and distinguish HTTP requests from the provider's weighted quota units.

### Expected request pattern

Under successful operation, continuously visiting one location through a day needs up to eight HTTP requests per Open-Meteo source: one seven-day fetch followed by at most seven two-day fetches. Opening a location occasionally uses fewer. Many users sharing that location would reuse those same requests. All locations and users would share at most one Stormglass attempt per Madeira day, and fewer when valid cached coverage or a hard budget prevents a request. This is a ceiling, not a daily polling schedule.

This is an HTTP-request estimate, not a promise of identical provider quota usage: Open-Meteo can count larger variable selections as multiple API calls. See [its call-count rules](https://open-meteo.com/en/pricing). Retries and failed refreshes also consume upstream requests.

### Hosting decision

The server needs to remain accessible to friends, with persistent storage. Choose hosting when the shared version is ready, based on what you already have available. No new server, hosting subscription, or deployment is introduced by the current hourly feature.

### Migration checks

Prove that multiple users cause one refresh, restarts retain daily tide attempts, daily rollover seeds both caches, failures cannot create a retry storm, and later-day data stays unchanged during two-day refreshes. Also prove that unauthenticated requests, repeated refresh clicks, new sessions, budget exhaustion, and an unavailable quota ledger cannot trigger extra Stormglass calls. Verify that no browser asset, response, or log contains secrets. Retain the browser's missing-data handling and readable freshness labels.

## Background references

- [Met Office: beach forecasts and tide times](https://weather.metoffice.gov.uk/guides/coast-and-sea/beach-and-tide-times): distinction between offshore forecasts and coastal conditions, and the relevance of swell period.
- [Divers Alert Network: Giant Stride guide](https://dan.org/wp-content/uploads/2020/08/giant-stride-updated-2018.pdf): site planning and factors influencing underwater visibility.
