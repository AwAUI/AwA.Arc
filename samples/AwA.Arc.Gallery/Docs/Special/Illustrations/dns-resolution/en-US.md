---
title: "DNS resolution"
summary: "A browser asks its recursive resolver for a domain name; the resolver walks from a root server to the domain's authoritative name server, caches the answer for its TTL, and replies from cache next time."
---

<Demo name="DnsResolution" />

## When to use

`DnsResolution` illustrates everything that happens between typing a domain name and reaching an IP address. A browser queries its recursive resolver; finding nothing in its cache, the resolver walks down from the top—first asking a root server for a referral to the top-level domain (`.dev`), then asking the TLD server for the domain's authoritative name server, and finally receiving the IP address and its time to live (`TimeToLive`). The resolver caches the answer, returns it to the browser, and serves a repeat lookup directly from cache in a single round trip. Packets glide along Bézier curves between nodes while a live message log and round-trip/latency readouts track progress. All addresses and timings are illustrative.

- **Networking docs and interactive courses**: Explain recursive vs. authoritative DNS resolution step by step inside "how domains work" guides.
- **Hosting, CDN, and registrar product pages**: Pair explanatory copy about DNS caching, resolvers, or edge routing with a live visual diagram.
- **Troubleshooting and TTL guides**: Show visually why updating a DNS record takes up to `TimeToLive` seconds to propagate while resolvers serve cached answers.

## When not to use

- **Real DNS lookups or live monitoring**: `DnsResolution` does not perform network queries. Display real lookup results or query telemetry in a [Table](/arc/table).
- **Multi-record DNS debugging (MX, TXT, CNAME)**: The diagram tells the story of one address lookup (`A` record); use [Domain verify](/arc/domain-verify) for real domain verification workflows.
- **Multiple playing diagrams on one screen**: Each playing instance animates on `UIClock`. Keep one active card per view or pause secondary cards with `AutoPlay="false"`.

## Usage

Install `AwAUI.Arc.Special` and register the theme and Special visuals controls once at startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

With no properties set, `DnsResolution` looks up the documentation domain `docs.lumen-garden.dev` and resolves it to `203.0.113.42` with a `300s` TTL, followed by a repeat cached lookup.

```xml
@using AwA.Arc.Special

<DnsResolution Domain="status.paper-kite.io"
               Address="198.51.100.7"
               TimeToLive="60"
               IsRepeatLookupShown="false"
               IsLooping="true" />
```

Wire `OnStepChanged` (or the `StepChanged` event), `OnFinished`, and `OnReady` in C# to log chapters or drive playback externally:

```csharp
using AwA.Arc.Special;

var dns = new DnsResolution
{
    Title = "Looking up the status page",
    Domain = "status.paper-kite.io",
    Address = "198.51.100.7",
    TimeToLive = 60,
    AutoPlay = false,
    OnStepChanged = step => Console.WriteLine($"Entered chapter: {step}"),
    OnFinished = () => Console.WriteLine("Lookup finished"),
};
```

### The story chapters

| Chapter | What happens |
| --- | --- |
| `Query` | The browser asks the recursive resolver; the resolver checks its cache and finds nothing (`CacheEmpty`). |
| `Root` | The root server refers the resolver to the top-level domain's servers (e.g., `.dev`). |
| `Tld` | The TLD server refers the resolver to the domain's authoritative name server (`ns1.` plus the last two domain labels). |
| `Authoritative` | The authoritative server responds with `Address` and `TimeToLive`. |
| `Answer` | The resolver stores the answer in its cache, starts the TTL countdown, and returns the address to the browser. |
| `Cached` | When `IsRepeatLookupShown` is `true`, a second query is answered directly from the resolver's cache in one round trip. |

Each chapter ends at a stop point, so calling `StepForward()` (or clicking Next step) advances cleanly one chapter at a time. `Domain` must contain at least two labels (e.g., `example.dev`), and `TimeToLive` is clamped to `0..604800` seconds.

### Playback, speed, and localization

- **Imperative methods**: Capture the mounted instance via `OnReady` to call `Play()`, `Pause()`, `StepForward()`, `Restart()`, or `SetSpeed(double)` (`0` to `4`).
- **Footer controls**: Play/Pause, Next step, Restart, and a `0.5×` / `1×` / `2×` speed segmented control (hidden when `AreControlsVisible` is `false`).
- **Localization**: Supply a custom `DnsResolutionLabels` instance for diagram titles, server names, log templates, and readouts, and `DnsResolutionPlaybackLabels` for button labels.

### Composition and design tokens

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`.

Tokens referenced by this component: `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`.

## Responsive behavior

- **Wide (`≥ 520px`, `WideWidth`)**: The Root, TLD, and Authoritative servers stack vertically in a column to the right of the resolver.
- **Narrow (`< 520px`)**: The three upstream servers rearrange into a horizontal row beneath the resolver, shrinking node labels to fit cleanly.
- **Card sizing and padding**: Max width is `760px`. Padding steps down from `24px` (`≥ 560px`) to `20px` (`420px–559px`) and `16px` (`< 420px`), while the `"Speed"` text label hides below `420px` (retaining its accessible name).

## Motion

- Driven by AwAUI's `UIClock` and painted onto a single `DrawingSurface` with zero per-frame DOM rebuilds; the clock automatically pauses when off screen.
- In **Full** motion (`ArcThemeManager.MotionLevel`), packets with a soft trail travel each Bézier curve in `0.9s`, active nodes glow with an accent ring, log lines rise `6px` and fade in over `240ms`, lookup time counts up over `0.5s`, and the cache border flashes on hits.
- Under **Reduced** or **Off** motion (or `MotionLevelOverride = ArcMotionLevel.Reduced`), the card opens on its finished state; Play and Next step still work in place without travelling packets.

## Accessibility and keyboard

- The card root uses `role="group"` named by `Title`, while the diagram surface uses `role="img"` with a live `aria-label` summarizing the latest message and both readouts.
- A polite live region speaks the chapter caption only when the user actively steps, pauses, or restarts—staying silent during autonomous playback.
- Color is never the sole indicator: the message log names every sender, receiver, and payload, and status pairs an icon with words (`Ready`, `Resolving`, `Paused`, `Resolved`).

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Move between Play/Pause, Next step, Restart, and the Speed segmented control |
| `Enter` / `Space` | Activate Play/Pause, Next step, or Restart |
| `ArrowLeft` / `ArrowRight` | Cycle between `0.5×`, `1×`, and `2×` on the Speed control |
| `Home` / `End` | Select `0.5×` or `2×` on the Speed control |

## API reference

Public properties and callbacks on `DnsResolution`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Address` | `string` | `"203.0.113.42"` | IP address returned by the authoritative server. |
| `AreControlsVisible` | `bool` | `true` | Shows or hides the footer playback and speed controls. |
| `AutoPlay` | `bool` | `true` | Starts playback automatically on mount under Full motion. |
| `Domain` | `string` | `"docs.lumen-garden.dev"` | Domain name resolved in the diagram (must have at least two labels). |
| `IsLooping` | `bool` | `false` | Automatically replays the story 4 seconds after completion. |
| `IsRepeatLookupShown` | `bool` | `true` | Appends a second lookup answered directly from the resolver's cache. |
| `Labels` | `DnsResolutionLabels` | `DnsResolutionLabels` | Localization strings and formatters for diagram nodes, statuses, and log messages. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (e.g., `ArcMotionLevel.Reduced`). |
| `PlaybackLabels` | `DnsResolutionPlaybackLabels` | `DnsResolutionPlaybackLabels` | Labels and accessible names for Play, Pause, Replay, Step, and Restart buttons. |
| `Speed` | `double` | `1` | Story playback speed multiplier (`0` to `4`). |
| `TimeToLive` | `int` | `300` | Simulated TTL in seconds (`0` to `604800`). |
| `Title` | `string` | `"DNS resolution"` | Card heading and accessible group name. |
| `OnFinished` | `Action?` | `null` | Invoked each time the lookup story finishes. |
| `OnReady` | `Action<DnsResolution>?` | `null` | Invoked on mount with the live `DnsResolution` instance for imperative control. |
| `OnSpeedChanged` | `Action<double>?` | `null` | Invoked when the user selects a new playback speed. |
| `OnStepChanged` | `Action<DnsResolutionStep>?` | `null` | Invoked when the story enters each chapter (including `Done`). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CanStep` | `bool` | `—` | Read-only flag indicating whether `StepForward()` can advance. |
| `EffectiveSpeed` | `double` | `—` | Read-only active speed multiplier currently applied. |
| `IsFinished` | `bool` | `—` | Read-only flag indicating whether the story reached `Done`. |
| `IsPlaying` | `bool` | `—` | Read-only playback state. |
| `IsStepping` | `bool` | `—` | Read-only flag indicating whether a single-chapter step is in progress. |
| `Step` | `DnsResolutionStep` | `—` | Read-only current story chapter. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full Bézier packet flight, glow rings, and rolling lookup readouts. |
| `Reduced` | `1` | Reduced motion: opens finished and applies chapters in place without packets. |
| `Off` | `2` | Motion disabled: all chapter transitions snap instantaneously. |

### `DnsResolutionLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Ready` | `string` | `"Ready"` | Header status before playback begins. |
| `Resolving` | `string` | `"Resolving"` | Header status while playing or stepping. |
| `Paused` | `string` | `"Paused"` | Header status when paused mid-story. |
| `Resolved` | `string` | `"Resolved"` | Header status once the story finishes. |
| `Speed` | `string` | `"Speed"` | Label and accessible name for the footer speed control. |
| `Client` | `string` | `"Browser"` | Display name for the client node. |
| `Resolver` | `string` | `"Recursive resolver"` | Display name for the resolver node. |
| `ResolverNote` | `string` | `—` | Subtitle under the recursive resolver node. |
| `Root` | `string` | `"Root server"` | Display name for the root name server node. |
| `Tld` | `string` | `—` | Display name for the top-level domain server node. |
| `Authoritative` | `string` | `—` | Display name for the authoritative name server node. |
| `Cache` | `string` | `"Cache"` | Heading inside the resolver cache panel. |
| `CacheEmpty` | `string` | `—` | Placeholder text inside the cache panel before a record is stored. |
| `RoundTrips` | `string` | `"Round trips"` | Label for the round-trip counter readout. |
| `LookupTime` | `string` | `"Lookup time"` | Label for the simulated latency readout. |
| `Ask` | `Func<string, string>` | `—` | Query message formatter accepting the domain name. |
| `NotCached` | `string` | `—` | Resolver message when the cache misses. |
| `FoundInCache` | `string` | `—` | Resolver message when the cache hits. |
| `ReferToTld` | `Func<string, string>` | `—` | Root server referral formatter accepting the TLD (e.g., `".dev"`). |
| `ReferToZone` | `Func<string, string>` | `—` | TLD referral formatter accepting the authoritative server host. |

### `DnsResolutionPlaybackLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Play` | `string` | `"Play"` | Label for the Play button when ready or paused. |
| `Pause` | `string` | `"Pause"` | Label for the Pause button while playing. |
| `Replay` | `string` | `"Play again"` | Label for the Play button after finishing. |
| `Step` | `string` | `"Next step"` | Label for the chapter-step button. |
| `Restart` | `string` | `"Restart"` | Label for the Restart button. |

### `DnsResolutionStep` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Ready` | `0` | Initial idle state before the first query is sent. |
| `Query` | `1` | Browser sends the query to its recursive resolver and misses the cache. |
| `Root` | `2` | Root name server refers the resolver to the top-level domain servers. |
| `Tld` | `3` | TLD server refers the resolver to the domain's authoritative name server. |
| `Authoritative` | `4` | Authoritative name server responds with the IP address and TTL. |
| `Answer` | `5` | Resolver caches the record for its TTL and returns the address to the client. |
| `Cached` | `6` | Second lookup is answered directly from the resolver's cache. |
| `Done` | `7` | Resolution story has completed. |
| `ClientQuery` | `100` | Backwards-compatible legacy alias for initial client query. |
| `CacheMiss` | `101` | Backwards-compatible legacy alias for resolver cache miss. |
| `RootQuery` | `102` | Backwards-compatible legacy alias for querying the root server. |
| `RootReferral` | `103` | Backwards-compatible legacy alias for the root server referral. |
| `TldQuery` | `104` | Backwards-compatible legacy alias for querying the TLD server. |
| `TldReferral` | `105` | Backwards-compatible legacy alias for the TLD server referral. |
| `AuthQuery` | `106` | Backwards-compatible legacy alias for querying the authoritative server. |
| `AuthAnswer` | `107` | Backwards-compatible legacy alias for receiving the authoritative answer. |
| `CacheStore` | `108` | Backwards-compatible legacy alias for storing the answer in cache. |
| `ClientAnswer` | `109` | Backwards-compatible legacy alias for returning the answer to the client. |
| `RepeatCached` | `110` | Backwards-compatible legacy alias for the repeat cached lookup. |

## Related

- [Payment flow](/arc/payment-flow): Animated multi-party card authorization and settlement diagram.
- [Multi-region failover](/arc/multi-region-failover): Traffic shifting and health recovery across regions.
- [Data flow](/arc/data-flow): Events moving through a multi-stage processing pipeline.
- [Domain verify](/arc/domain-verify): Interactive DNS record verification workflow.

## Source

- `src/AwA.Arc.Special.Visuals/Illustrations/DnsResolution.cs`
- NuGet package: `AwAUI.Arc.Special`
