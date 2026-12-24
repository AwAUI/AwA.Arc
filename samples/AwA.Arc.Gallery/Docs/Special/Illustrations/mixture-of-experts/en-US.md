---
title: "Mixture of experts"
summary: "Sparse MoE token router with glowing probability ribbons and photon trails."
---

<Demo name="MixtureOfExperts" />

## When to use

`MixtureOfExperts` — Sparse MoE token router with glowing probability ribbons and photon trails.

- Use when you need sparse MoE token router with glowing probability ribbons and photon trails.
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

`MixtureOfExperts` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Animated explainer of a sparse Mixture-of-Experts layer ported 1:1 from official `AwA.Arc`.
- Tokens enter one at a time; a router scores every expert with animated bars and percentages; packets with two-part arc-length trails travel to the Top-K experts (stopping 5 px short of full experts); active tiles light in first/second choice colors and roll their counters; outputs curve along cubic Béziers to a merge joint and slide into the output chip.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `group`, `radio`, `radiogroup`.
- **ARIA attributes**: `aria-checked`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: Hovering or pinning any token or expert holds the story on its route or load.
- **Performance**: Rendered natively via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `MixtureOfExperts`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AreControlsVisible` | `bool` | `true` | Shows the Play / Pause / Route again control button in the header (default true). |
| `AutoPlay` | `bool` | `true` | Starts the story automatically in full motion (default true). |
| `CapacityFactor` | `double` | `1` | Capacity factor scaling `ceil(factor * tokens * k / experts)` (default 1.0). Pass PositiveInfinity to never drop tokens. |
| `CardWidthHint` | `float?` | `null` | Optional initial card width hint (e.g. 360 for narrow previews) to avoid initial-frame breakpoint jump. |
| `FirstChoiceColor` | `Color?` | `null` | Optional override color for the first-choice expert (defaults to `Series1`). |
| `IsLooping` | `bool` | `true` | Restarts automatically after the summary hold in full motion (default true). |
| `Labels` | `MixtureOfExpertsLabels` | `MixtureOfExpertsLabels` | Label and localization strings consumed by the component. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional motion level override (used by the Reduced motion showcase tab). |
| `Parameters` | `MixtureOfExpertsParameters?` | `null` | Full model parameter breakdown (Total, Shared, PerExpert in billions); defaults to (480, 6, 12). |
| `SecondChoiceColor` | `Color?` | `null` | Optional override color for the second-choice expert (defaults to `Series2`). |
| `Speed` | `double` | `1` | Story playback speed multiplier (0..4, default 1.0). |
| `Title` | `string` | `"Mixture of experts routing"` | Accessible title of the illustration card. |
| `TopK` | `int` | `2` | Number of experts activated per token: 1 or 2 (default 2). |
| `TotalParametersB` | `double` | `480` | Legacy total parameter count in billions (used only when Parameters is null). |
| `Experts` | `IReadOnlyList<MixtureOfExpertsExpert>?` | `null` | Experts (2..12); null or fewer than 2 falls back to the 8 official default experts. |
| `Tokens` | `IReadOnlyList<MixtureOfExpertsToken>?` | `null` | Tokens to route in order; null or empty falls back to the 15 official default tokens. |
| `OnReady` | `Action<MixtureOfExperts>?` | `null` | Callback fired once mounted so host demos can call Restart or inspect readouts. |
| `OnRouted` | `Action<MixtureOfExpertsTokenRoute>?` | `null` | Official callback fired when a token leaves the router with its full MixtureOfExpertsTokenRoute. |
| `OnTokenRouted` | `Action<int, IReadOnlyList<MixtureOfExpertsRoute>>?` | `null` | Backwards-compatible callback fired when a token leaves the router with its edge records. |
| `OnTopKChanged` | `Action<int>?` | `null` | Callback fired when the user switches between Top 1 and Top 2. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveParameters` | `double` | `not extracted` | Read-only active parameters state exposed by the component. |
| `Capacity` | `int?` | `not extracted` | Read-only capacity state exposed by the component. |
| `CurrentTokenIndex` | `int` | `not extracted` | Read-only current token index state exposed by the component. |
| `FooterLineText` | `string` | `not extracted` | Read-only footer line text state exposed by the component. |
| `FooterNoteText` | `string` | `not extracted` | Read-only footer note text state exposed by the component. |
| `InspectedExpertIndex` | `int` | `not extracted` | Read-only inspected expert index state exposed by the component. |
| `InspectedTokenIndex` | `int` | `not extracted` | Read-only inspected token index state exposed by the component. |
| `IsFinished` | `bool` | `not extracted` | Read-only is finished state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | Read-only is playing state exposed by the component. |
| `IsReducedRun` | `bool` | `not extracted` | Read-only is reduced run state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | Read-only last announcement state exposed by the component. |
| `LoadBalance` | `double?` | `not extracted` | Read-only load balance state exposed by the component. |
| `PlannedRoutes` | `IReadOnlyList<MixtureOfExpertsTokenRoute>` | `not extracted` | Read-only planned routes state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `MixtureOfExpertsExpert` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Description` | `string` | `—` | Human-readable descriptive text. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Handles` | `string?` | `—` | Text data supplied by the consuming application. |

### `MixtureOfExpertsLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `TopOne` | `string` | `—` | Text data supplied by the consuming application. |
| `TopTwo` | `string` | `—` | Text data supplied by the consuming application. |
| `TopKGroup` | `string` | `—` | Text data supplied by the consuming application. |
| `ActiveParameters` | `string` | `—` | Text data supplied by the consuming application. |
| `OfTotal` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ParametersSpoken` | `Func<string, string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Input` | `string` | `—` | Text data supplied by the consuming application. |
| `Router` | `string` | `—` | Text data supplied by the consuming application. |
| `Experts` | `string` | `—` | Text data supplied by the consuming application. |
| `Output` | `string` | `—` | Text data supplied by the consuming application. |
| `Scoring` | `Func<int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ScoringNote` | `Func<int, int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Full` | `string` | `—` | Text data supplied by the consuming application. |
| `NotePair` | `Func<string, string, int, int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `NoteSingle` | `Func<string, int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `NoteDropped` | `Func<string, string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `NotePassThrough` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `And` | `Func<string, string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Summary` | `Func<int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SummaryNote` | `Func<int, int, string, string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `MixtureOfExpertsParameters` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Total` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Shared` | `double` | `—` | Numeric value supplied by the consuming application. |
| `PerExpert` | `double` | `—` | Numeric value supplied by the consuming application. |

### `MixtureOfExpertsRoute` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `TokenIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `ExpertIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Weight` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Rank` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Dropped` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `MixtureOfExpertsToken` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `Scores` | `IReadOnlyList<double>?` | `—` | The gate's normalized score for every expert (sums to 1). |

### `MixtureOfExpertsTokenRoute` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `—` | The token's position in the sequence. |
| `Token` | `string` | `—` | The token's text (including leading/trailing whitespace). |
| `Scores` | `IReadOnlyList<double>` | `—` | The gate's normalized score for every expert (sums to 1). |
| `Experts` | `IReadOnlyList<int>` | `—` | Collection data supplied by the consuming application. |
| `Weights` | `IReadOnlyList<double>` | `—` | Renormalized weights within the chosen experts, in the order of Experts. |
| `Dropped` | `IReadOnlyList<int>` | `—` | Collection data supplied by the consuming application. |
| `IsPassThrough` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Loads` | `IReadOnlyList<int>` | `—` | Cumulative token count per expert once this token has been routed. |
| `Routes` | `int` | `—` | Total accepted expert assignments up to and including this token. |
| `LoadBalance` | `double?` | `—` | Load balance once this token is routed: `(E - max / mean) / (E - 1)` clamped to [0, 1]; null while nothing has been routed. |

## Related

- [Agent loop](/arc/agent-loop): Animated observe-think-act-reflect autonomous agent loop with comet glow trail.
- [Branch graph](/arc/branch-graph): Interactive branching execution/commit graph illustration.
- [DNS resolution](/arc/dns-resolution): Animated recursive DNS resolver packet flow diagram.
- [Observability trace](/arc/observability-trace): Distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map.
- [Model training](/arc/model-training): Live loss curve & gradient descent step training diagram.

## Source

- `src/AwA.Arc.Special.Visuals/Illustrations/MixtureOfExperts.cs`
- NuGet package: `AwAUI.Arc.Special`
