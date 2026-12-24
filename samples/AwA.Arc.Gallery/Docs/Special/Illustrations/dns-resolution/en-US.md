---
title: "DNS resolution"
summary: "Animated recursive DNS resolver packet flow diagram."
---

<Demo name="DnsResolution" />

## When to use

`DnsResolution` — Animated recursive DNS resolver packet flow diagram.

- Use when you need animated recursive DNS resolver packet flow diagram.
- **Signature brand interactions**: add tactile glass, dock magnification, physics particles, or kinetic surfaces sparingly to hero flows.
- **High-craft product showcases**: elevate marketing pages, onboarding moments, or interactive explorers without breaking dark/light tokens.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`DnsResolution` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Animated recursive DNS resolver packet flow diagram.
- An animated explainer of how a domain name is resolved: the browser asks its recursive resolver, the resolver finds nothing in its cache and walks the name servers from the top (a root server refers it to the top-level domain's servers, those refer it to the domain's own name servers, which answer with the address), stores the answer for its time to live and hands it back; asked again, it answers from the cache.
- Play, pause, step, restart and a 0.5× / 1× / 2× speed control drive it; under reduced motion it opens on its end and steps apply in place.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `group`, `img`.
- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: An animated explainer of how a domain name is resolved: the browser asks its recursive resolver, the resolver finds nothing in its cache and walks the name servers from the top (a root server refers it to the top-level domain's servers, those refer it to the domain's own name servers, which answer with the address), stores the answer for its time to live and hands it back; asked again, it answers from the cache.

## API reference

Public properties and callbacks on `DnsResolution`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Address` | `string` | `"203.0.113.42"` | The address the authoritative server answers with (default 203.0.113.42, a documentation address). |
| `AreControlsVisible` | `bool` | `true` | Shows the playback and speed controls in the footer (default true). |
| `AutoPlay` | `bool` | `true` | Starts the story automatically on mount under full motion (default true). |
| `Domain` | `string` | `"docs.lumen-garden.dev"` | The name being looked up (default an invented "docs.lumen-garden.dev"). Use a name with at least two labels. |
| `IsLooping` | `bool` | `false` | Plays the story again 4 seconds after it ends (default false). |
| `IsRepeatLookupShown` | `bool` | `true` | Ends the story with a second lookup answered from the cache (default true). |
| `Labels` | `DnsResolutionLabels` | `DnsResolutionLabels` | Label and localization strings consumed by the component. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional motion level override for isolated demos/tests (e.g. Reduced). |
| `PlaybackLabels` | `DnsResolutionPlaybackLabels` | `DnsResolutionPlaybackLabels` | Controls the playback labels setting. |
| `Speed` | `double` | `1` | Multiplies the pace of the story (0 to 4; default 1.0). |
| `TimeToLive` | `int` | `300` | How long, in seconds, the resolver may keep the answer (default 300, clamped to 0..604800). |
| `Title` | `string` | `"DNS resolution"` | The card's title, also its accessible name. |
| `OnFinished` | `Action?` | `null` | Raised each time the story reaches its end. |
| `OnReady` | `Action<DnsResolution>?` | `null` | Optional callback receiving this component instance on mount for programmatic control. |
| `OnSpeedChanged` | `Action<double>?` | `null` | Raised when the user selects a new speed from the footer segmented control. |
| `OnStepChanged` | `Action<DnsResolutionStep>?` | `null` | Raised when the story enters a chapter (also at the end, with Done). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CanStep` | `bool` | `not extracted` | Read-only can step state exposed by the component. |
| `EffectiveSpeed` | `double` | `not extracted` | Read-only effective speed state exposed by the component. |
| `IsFinished` | `bool` | `not extracted` | Read-only is finished state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | Read-only is playing state exposed by the component. |
| `IsStepping` | `bool` | `not extracted` | Read-only is stepping state exposed by the component. |
| `Step` | `DnsResolutionStep` | `not extracted` | Read-only step state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `DnsResolutionLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Ready` | `string` | `—` | The status before the story starts. |
| `Resolving` | `string` | `—` | The status while the story plays or steps. |
| `Paused` | `string` | `—` | The status while paused. |
| `Resolved` | `string` | `—` | The status once the story has ended. |
| `Speed` | `string` | `—` | The words before the speed control, also its accessible name. |
| `Client` | `string` | `—` | The browser's name in the diagram. |
| `Resolver` | `string` | `—` | The recursive resolver's name. |
| `ResolverNote` | `string` | `—` | The note under the resolver's name. |
| `Root` | `string` | `—` | The root server's name. |
| `Tld` | `string` | `—` | The top-level domain server's name. |
| `Authoritative` | `string` | `—` | The authoritative server's name. |
| `Cache` | `string` | `—` | The cache box's heading. |
| `CacheEmpty` | `string` | `—` | The cache box while it holds nothing for the domain. |
| `RoundTrips` | `string` | `—` | The readout of round trips the resolver made. |
| `LookupTime` | `string` | `—` | The readout of the time the lookup took. |
| `Ask` | `Func<string, string>` | `—` | The question every query asks; the argument is the domain. |
| `NotCached` | `string` | `—` | The resolver's note when its cache has nothing. |
| `FoundInCache` | `string` | `—` | The resolver's note when its cache has the answer. |
| `ReferToTld` | `Func<string, string>` | `—` | The root server's referral; the argument is the top-level domain with its dot (".dev"). |
| `ReferToZone` | `Func<string, string>` | `—` | The top-level domain server's referral; the argument is the domain's name server. |

### `DnsResolutionPlaybackLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Play` | `string` | `—` | The play button while the story is paused or ready. |
| `Pause` | `string` | `—` | The play button while the story plays. |
| `Replay` | `string` | `—` | The play button once the story has finished. |
| `Step` | `string` | `—` | The chapter the story entered. |
| `Restart` | `string` | `—` | The restart button. |

### `DnsResolutionStep` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Ready` | `0` | The status before the story starts. |
| `Query` | `1` | The browser asks its resolver, which finds nothing in its cache. |
| `Root` | `2` | The root server's name. |
| `Tld` | `3` | The top-level domain server's name. |
| `Authoritative` | `4` | The authoritative server's name. |
| `Answer` | `5` | The authoritative answer; the arguments are the address and the time to live in seconds. |
| `Cached` | `6` | A second lookup is answered from the resolver's cache. |
| `Done` | `7` | The story has ended. |
| `ClientQuery` | `100` |  |
| `CacheMiss` | `101` |  |
| `RootQuery` | `102` |  |
| `RootReferral` | `103` |  |
| `TldQuery` | `104` |  |
| `TldReferral` | `105` |  |
| `AuthQuery` | `106` |  |
| `AuthAnswer` | `107` |  |
| `CacheStore` | `108` |  |
| `ClientAnswer` | `109` |  |
| `RepeatCached` | `110` |  |

## Related

- [Agent loop](/arc/agent-loop): Animated observe-think-act-reflect autonomous agent loop with comet glow trail.
- [Branch graph](/arc/branch-graph): Interactive branching execution/commit graph illustration.
- [Observability trace](/arc/observability-trace): Distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map.
- [Mixture of experts](/arc/mixture-of-experts): Sparse MoE token router with glowing probability ribbons and photon trails.
- [Model training](/arc/model-training): Live loss curve & gradient descent step training diagram.

## Source

- `src/AwA.Arc.Special.Visuals/Illustrations/DnsResolution.cs`
- NuGet package: `AwAUI.Arc.Special`
