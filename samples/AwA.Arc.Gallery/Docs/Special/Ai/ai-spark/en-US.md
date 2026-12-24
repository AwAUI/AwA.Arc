---
title: "AI spark"
summary: "An animated Arc AI spark mark and interactive trigger across Mark, Pill, Avatar, Button, and Inline variants: four tapered primary rays and four lighter diagonals with OKLCH luminescence, orbiting satellite particles, and smooth spring blends."
---

<Demo name="Interactive state blend & self-play" />

## When to use

`AiSpark` is the signature animated AI mark across Arc interfaces: four tapered primary rays and four lighter diagonal rays around a soft core with subtle OKLCH radial/conic luminescence. Each status—`Idle`, `Thinking`, `Writing` (`Generating`), `Done`, and `Error`—drives a distinct motion signature that blends smoothly from whatever pose and velocity the rays already hold, so transitions never hard cut.

- **Streaming reply headers**: Indicate `Thinking` while waiting for the first token and `Writing` while content streams.
- **Interactive AI action buttons**: Use `Variant="AiSparkVariant.Button"` for a 32 px capsule button with `OnClick` and keyboard activation (`Space`/`Enter`).
- **Inline prose and avatar badges**: Drop `Inline` (14 px) directly into text runs with `Tone="AiSparkTone.Inherit"` or `Avatar` (32 px tinted round tile) beside assistant messages.
- **Hero empty states and onboarding**: Scale `Mark` to 64–96 px to establish AI feature identity without layout shift.

## When not to use

- **Determinate percentage progress**: Use [Progress](/arc/progress) or [Progress ring](/arc/progress-ring) when a known percentage is available.
- **Multi-step agent runs with tool logs**: Use [Agent status](/arc/agent-status) or [Agent plan](/arc/agent-plan) when users inspect individual steps, approvals, and elapsed durations.
- **Plain shimmering text without an emblem**: Use [Text shimmer](/arc/text-shimmer) for text-only loading hints.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMascotsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

In `.awaui` markup, mount `<AiSpark>` with its `Variant`, `Status`, `Tone`, and optional `Label`:

```xml
@using AwA.Arc.Special.Ai

<AiSpark
    Variant="AiSparkVariant.Pill"
    Status="AiSparkStatus.Thinking"
    Tone="AiSparkTone.Accent"
    Label="Analyzing specs" />
```

In C#, map your request lifecycle to `Status` (`Thinking` → `Writing` / `Generating` → `Done` / `Error` → `Idle`), or leave `Status` `null` to run automatic self-play (`EffectiveStatus` reports the active step):

```csharp
var spark = new AiSpark
{
    Variant = AiSparkVariant.Button,
    Tone = AiSparkTone.Accent,
    Label = "Summarize",
    OnClick = async () =>
    {
        spark.Status = AiSparkStatus.Thinking;
        await FetchSummaryAsync();
        spark.Status = AiSparkStatus.Done;
    },
};
```

### Anatomy

1. **Primary rays**: Four tapered rays along the cardinal axes in `MarkColor` or the active `Tone`.
2. **Diagonal rays**: Four shorter, lighter rays between axes—simplifying into crisp dots below 18 px.
3. **Core & OKLCH luminescence**: Soft radial core and optional radial/conic aura (`Luminescence`, default `true`).
4. **Satellite particles**: Two orbiting spark dots that fade in around the rays during `Writing` at `40 px` and larger.
5. **Capsule / tile chrome**: Variant-specific 28 px bordered `Pill`, 32 px `Avatar` tile, interactive 32 px `Button`, or 14 px `Inline` flow with crossfading shimmering labels.

### All five variants

<Demo name="All five variants" />

| `Variant` | Default `Size` | Presentation |
| --- | --- | --- |
| `Mark` | `24 px` | Standalone animated spark mark with zero outer chrome. |
| `Pill` | `28 px` (16 px mark) | Quiet bordered capsule pairing the spark with a crossfading, shimmering status label. |
| `Avatar` | `32 px` (56% mark) | Circular OKLab tinted tile sized for message headers and compact badges. |
| `Button` | `32 px` (16 px mark) | Interactive capsule button with hover luminescence boost, press feedback, `OnClick`, and `Space`/`Enter` activation. |
| `Inline` | `14 px` | Frameless inline spark + label designed to sit cleanly inside prose. |

### Optical weight hinting & satellite particles

<Demo name="Optical weight hinting & satellite particles" />

`AiSpark` stays sharp from `12 px` to `120 px+`. Ray stroke weight scales logarithmically below `32 px` (1.3× thicker at `16 px`), diagonals convert to crisp dots below `18 px`, and at `40 px` and up two orbiting satellite sparks bloom during `Writing`. The bounding box stays fixed across every status so surrounding layouts never shift.

### Semantic tones & custom MarkColor

<Demo name="Semantic tones & custom MarkColor" />

`Tone` selects `Accent`, `Foreground`, `Muted`, `Soft`, or `Inherit` (reading `InheritColor` or surrounding foreground), while `MarkColor` overrides `Tone` with any custom color. Diagonals, core, luminescence, and avatar tiles are derived automatically in OKLab; `Error` always eases toward a muted danger tone.

### Motion levels (Full, Reduced, Off)

<Demo name="Motion levels (Full, Reduced, Off)" />

Under `Full` motion, every status runs its continuous kinematics; under `Reduced`, states blend over 200 ms into crisp still poses without spin, shake, or shimmer; under `Off`, states snap immediately with zero active timers. Use `Speed` to scale loop pace, `IsPaused` to freeze on the exact current frame, and `Advance(seconds)` for deterministic frame stepping in tests.

### Composition and shell properties

`AiSpark` supports standard AwAUI composition hooks: `Class` merges utility classes onto the root container, `Rest` forwards unmatched attributes, and `Ref` exposes the mounted `Element`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Continuous status signatures**: `Idle` breathes over 6.4 s with diagonal twinkle (`Twinkle="true"`); `Thinking` sends a ripple crest around the ring every 1.9 s while turning at 26°/s; `Writing` pulses with a 1.04 s lub-dub heartbeat at 46°/s and orbiting particles; `Done` gathers rays over 170 ms and settles home over 510 ms; `Error` executes a single 460 ms decaying shake.
- **Velocity-preserving blends**: Changing `Status` mid-flight blends smoothly over ~480 ms from the current ray pose and velocity.
- **Crossfading labels**: In `Pill`, `Button`, and `Inline`, status labels crossfade (`100 ms` out / `160 ms` in + 2 px rise) while capsule width eases smoothly.
- **Theme & clock compliance**: Honors `ArcThemeManager.MotionLevel` (`Full`, `Reduced`, `Off`) and `MotionLevelOverride`, driven through AwAUI's `UIClock` and pausing automatically off-screen or once settled.

## Accessibility and keyboard

- **Polite live announcements**: When `Status` is explicitly set and `Announce="true"`, transitions announce once via `aria-live="polite"` using `SpokenName` (`AccessibleName`, visible label, or `AiSparkLabels` phrase). Set `Announce="false"` on decorative duplicates.
- **Non-color state cues**: Each status changes ray geometry, diagonal weight, and motion pose alongside text labels in `Pill`, `Button`, and `Inline`.
- **Interactive vs indicator roles**: `Button` participates in tab navigation and fires `OnClick` on pointer click or keyboard activation; non-interactive variants (`Mark`, `Pill`, `Avatar`, `Inline`) render as status images/indicators without stealing focus.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Focuses `AiSpark` when `Variant="Button"` (non-interactive variants take no focus). |
| `Enter` / `Space` | Activates `OnClick` when `Variant="Button"` has keyboard focus. |

## API reference

Public properties and callbacks on `AiSpark`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccessibleName` | `string?` | `null` | Explicit accessible name override; `null` uses the visible label or spoken status phrase. |
| `Announce` | `bool` | `true` | Announces status changes in a polite live region when `Status` is explicitly set. |
| `InheritColor` | `Color?` | `null` | Inherited foreground color used when `Tone` is `AiSparkTone.Inherit`. |
| `IsPaused` | `bool` | `false` | Freezes the animation on the current frame and resumes from the exact phase. |
| `Label` | `string?` | `null` | Custom label override for `Pill`, `Button`, and `Inline` variants (e.g., `"Reading 12 files"`). |
| `Labels` | `AiSparkLabels` | `Default` | Localization strings for status labels and spoken accessible phrases. |
| `Luminescence` | `bool` | `true` | Enables soft OKLCH radial and conic luminescence behind the rays. |
| `MarkColor` | `Color?` | `null` | Explicit color override taking precedence over `Tone`. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion override (`Full`, `Reduced`, or `Off`). |
| `Size` | `float` | `NaN` | Side length in logical px; `NaN` uses the variant default (`24` / `16` / `32` / `16` / `14`). |
| `Speed` | `double` | `1` | Speed multiplier applied to loops and rotations (`1.0` is default pace). |
| `Status` | `AiSparkStatus?` | `null` | Explicit status (`Idle`, `Thinking`, `Writing`/`Generating`, `Done`, `Error`), or `null` for self-play. |
| `Tone` | `AiSparkTone` | `Accent` | Semantic color source (`Accent`, `Foreground`, `Muted`, `Soft`, `Inherit`). |
| `Twinkle` | `bool` | `true` | Enables slow diagonal breathing twinkle while `Idle`. |
| `Variant` | `AiSparkVariant` | `Mark` | Visual presentation (`Mark`, `Pill`, `Avatar`, `Button`, `Inline`). |
| `OnClick` | `Action?` | `null` | Raised when the spark is clicked or activated via `Space`/`Enter` (`Button` variant). |
| `OnReady` | `Action<AiSpark>?` | `null` | Raised once on mount with the mounted `AiSpark` instance. |
| `OnStatusChanged` | `Action<AiSparkStatus>?` | `null` | Raised whenever `EffectiveStatus` changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `0` | Read-only structural build counter for diagnostics. |
| `EffectiveStatus` | `AiSparkStatus` | `Idle` | Read-only active status currently displayed on screen. |
| `IsLabelCrossfading` | `bool` | `false` | Read-only flag indicating whether the capsule label is currently crossfading. |
| `IsLabelShimmering` | `bool` | `false` | Read-only flag indicating whether the label is currently shimmering. |
| `IsLoopActive` | `bool` | `false` | Read-only flag indicating whether the `UIClock` animation loop is active. |
| `LabelText` | `string` | `""` | Read-only resolved label text currently rendered. |
| `Mark` | `AiSparkMark` | `computed` | Read-only live geometry and color snapshot for diagnostics and custom painting. |
| `ResolvedSize` | `float` | `computed` | Read-only resolved pixel size after applying variant defaults. |
| `SpokenName` | `string` | `computed` | Read-only resolved accessible name (`AccessibleName`, `LabelText`, or spoken phrase). |

## Supporting types

### `AiSparkLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Ready` | `string` | `"Ready"` | Capsule/inline label while `Idle`. |
| `Thinking` | `string` | `"Thinking"` | Capsule/inline label while `Thinking`. |
| `Writing` | `string` | `"Writing"` | Capsule/inline label while `Writing` / `Generating`. |
| `Done` | `string` | `"Done"` | Capsule/inline label once `Done`. |
| `Error` | `string` | `"Couldn't finish"` | Capsule/inline label on `Error`. |
| `ReadyPhrase` | `string` | `"AI ready"` | Spoken accessible phrase while `Idle`. |
| `ThinkingPhrase` | `string` | `"AI is thinking"` | Spoken accessible phrase while `Thinking`. |
| `WritingPhrase` | `string` | `"AI is writing"` | Spoken accessible phrase while `Writing` / `Generating`. |
| `DonePhrase` | `string` | `"AI finished"` | Spoken accessible phrase once `Done`. |
| `ErrorPhrase` | `string` | `"AI hit an error"` | Spoken accessible phrase on `Error`. |

### `AiSparkMark` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `EffectiveStatus` | `AiSparkStatus` | `—` | Current effective status rendered by the mark engine. |
| `IsSelfPlaying` | `bool` | `—` | True when `Status` is unset and self-play tour mode is active. |
| `RequestedStatus` | `AiSparkStatus?` | `—` | Explicitly requested `Status` property value, if any. |
| `IsTile` | `bool` | `—` | True when rendered inside an `Avatar` tile variant. |
| `Angle` | `double` | `—` | Current rotation angle in degrees. |
| `SpinSpeedNow` | `double` | `—` | Current angular velocity in degrees per second. |
| `IsBlending` | `bool` | `—` | True while transitioning smoothly between status poses. |
| `ErrorMix` | `double` | `—` | Normalized `[0, 1]` OKLab blend factor toward danger tone. |
| `ParticleOpacity` | `double` | `—` | Current opacity `[0, 1]` of the orbiting satellite particles. |
| `GatherNow` | `double` | `—` | Normalized gather interpolation factor during `Done` transition. |
| `ShakeNow` | `double` | `—` | Current decaying horizontal shake offset during `Error`. |
| `Pose` | `ReadOnlySpan<double>` | `—` | Interpolated ray extension weights for the eight spark rays. |
| `RayColor` | `Color` | `—` | Resolved primary ray color. |
| `SoftColor` | `Color` | `—` | Resolved lighter core and diagonal ray color. |
| `DimColor` | `Color` | `—` | Resolved secondary muted ray color. |
| `TileColor` | `Color` | `—` | Resolved circular background tile color for `Avatar` variant. |
| `EffectiveMotionLevel` | `ArcMotionLevel` | `—` | Active motion level governing this frame's calculation. |
| `MarkSide` | `double` | `—` | Computed spark mark bounding side in logical pixels. |
| `HoverBoost` | `double` | `—` | Hover luminescence boost `[0, 1]` applied on interactive variants. |

### `AiSparkStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Ready state with a slow 6.4 s breath and diagonal twinkle. |
| `Thinking` | `1` | Thinking state with a 1.9 s ripple crest and 26°/s spin. |
| `Writing` | `2` | Writing/generating state with a 1.04 s heartbeat, 46°/s spin, and satellite particles (`>= 40 px`). |
| `Generating` | `2` | Alias for `Writing`. |
| `Done` | `3` | Completion state where rays gather inward and settle smoothly home. |
| `Error` | `4` | Failure state with a decaying shake, shortened rays, and muted danger tone. |

### `AiSparkTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Accent` | `0` | Uses the active theme accent color. |
| `Foreground` | `1` | Uses the theme foreground ink color. |
| `Muted` | `2` | Uses the muted secondary ink color. |
| `Soft` | `3` | Softened accent tone mixed toward the surface background. |
| `Inherit` | `4` | Uses `InheritColor` or the surrounding text color. |

### `AiSparkVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Mark` | `0` | Standalone spark mark (`24 px` default). |
| `Pill` | `1` | Bordered 28 px capsule pairing a 16 px mark with a crossfading shimmering label. |
| `Avatar` | `2` | Circular tinted 32 px tile with a centered 56%-ratio mark. |
| `Button` | `3` | Interactive 32 px capsule button with hover luminescence and keyboard activation. |
| `Inline` | `4` | Frameless inline 14 px mark + label aligned with surrounding text flow. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full continuous loops, spring blends, satellite orbits, and label crossfades. |
| `Reduced` | `1` | Reduced motion: 200 ms calm transitions to crisp still poses without spin or shake. |
| `Off` | `2` | Instant state transitions with no animations or active timers. |

## Related

- [AiMascot](/arc/ai-mascot): Expressive animated pebble assistant character.
- [Agent status](/arc/agent-status): Compact live agent activity pill with steps and elapsed timer.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments and result card.
- [Agent plan](/arc/agent-plan): Step-by-step editable and executable agent plan checklist.
- [Text shimmer](/arc/text-shimmer): Lightweight shimmering text indicator without an emblem.

## Source

- `src/AwA.Arc.Special.Ai.Mascots/Ai/AiSpark.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
