---
title: "Payment flow"
summary: "Two-rail card authorization and next-business-day settlement with chips slipping under cards and live fee deduction."
---

<Demo name="Authorization & next-business-day settlement" />

## When to use

`PaymentFlow` — Two-rail card authorization and next-business-day settlement with chips slipping under cards and live fee deduction.

- Use when you need two-rail card authorization and next-business-day settlement with chips slipping under cards and live fee deduction.
- **Technical landing pages and empty states**: explain architecture, routing, or data pipelines visually using theme-reactive motion.
- **Interactive docs walkthroughs**: let readers inspect state transitions and packet flows directly inside documentation.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### EUR settlement (reduced-motion still frame)

Under Reduced motion, PaymentFlow renders the settled frame right after the processor fee is deducted ($40.97 heading into Your balance).

<Demo name="EUR settlement (reduced-motion still frame)" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Official Arc animated Payment Flow illustration: four horizontal stops (`Checkout → Stripe → Mastercard → Bank`) plus a bottom-left `Your balance` payout card connected via a two-rail authorization & settlement topology.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `PaymentFlow`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Controls the accent color setting. |
| `Amount` | `decimal` | `42.5` | Gross payment charge (default 42.50). |
| `AuthorizationMs` | `int` | `1340` | Authorization time counted to in the left progress step. |
| `Badge` | `string?` | `null` | Short badge text rendered by the component. |
| `CanvasHeight` | `float` | `220` | Controls the canvas height setting. |
| `CanvasWidth` | `float` | `560` | Controls the canvas width setting. |
| `Caption` | `string?` | `null` | Caption text rendered with the component. |
| `CardLast4` | `string` | `"4242"` | Last four digits of the card (kept for API compatibility). |
| `Currency` | `string` | `"USD"` | ISO currency code or symbol for all formatted amounts. |
| `DeclineEvery` | `int` | `0` | Decline every N-th payment when > 0 (default 0, matching official Arc where every loop approves and settles). |
| `DefaultPlaying` | `bool` | `true` | Controls the default playing behavior or state. |
| `Fee` | `decimal` | `1.53` | Processor fee deducted at settlement (default 1.53). |
| `HideSteps` | `bool` | `false` | Hides the bottom Authorization / Settlement progress bar row. |
| `InitialBalance` | `decimal` | `1284.1` | Starting merchant balance before payouts accumulate (default 1,284.10). |
| `IsCaptionVisible` | `bool` | `true` | Controls whether the component is in the caption visible state. |
| `IsPlaybackButtonVisible` | `bool` | `true` | Controls whether the component is in the playback button visible state. |
| `IsPlaying` | `bool?` | `null` | Controls the is playing setting. |
| `Label` | `string?` | `null` | Visible label text rendered by the control. |
| `Labels` | `PaymentFlowLabels` | `PaymentFlowLabels` | Label and localization strings consumed by the component. |
| `MerchantName` | `string` | `"Your balance"` | Optional merchant card title override (default `"Your balance"`). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-component override for Arc motion intensity. |
| `Paused` | `bool?` | `null` | Controls the paused setting. |
| `ShowControls` | `bool` | `true` | Controls whether the controls is visible. |
| `Speed` | `double` | `1` | Controls the speed setting. |
| `Title` | `string?` | `null` | Primary title displayed by the component. |
| `IsPlayingChanged` | `Action<bool>?` | `null` | Invoked after is playing changes; inspect the delegate signature for the updated value or event payload. |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | Invoked when the paint event occurs; inspect the delegate signature for its event payload. |
| `OnPaymentCompleted` | `Action<PaymentOutcome, decimal>?` | `null` | Callback invoked with outcome and updated balance on each decision. |
| `OnStepChanged` | `Action<int, string>?` | `null` | Invoked after step changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Balance` | `decimal` | `not extracted` | Read-only balance state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `CurrentCaption` | `string` | `not extracted` | Read-only current caption state exposed by the component. |
| `CurrentlyPlaying` | `bool` | `not extracted` | Read-only currently playing state exposed by the component. |
| `HoveredNodeId` | `string?` | `not extracted` | Read-only hovered node id state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | Read-only is animating state exposed by the component. |
| `IsPoster` | `bool` | `not extracted` | Read-only is poster state exposed by the component. |
| `NetAmount` | `decimal` | `not extracted` | Read-only net amount state exposed by the component. |
| `PacketCount` | `int` | `not extracted` | Read-only packet count state exposed by the component. |
| `PaintCount` | `int` | `not extracted` | Read-only paint count state exposed by the component. |
| `PaymentCount` | `int` | `not extracted` | Read-only payment count state exposed by the component. |
| `SceneNodeCount` | `int` | `not extracted` | Read-only scene node count state exposed by the component. |
| `StaticLayerRebuildCount` | `int` | `not extracted` | Read-only static layer rebuild count state exposed by the component. |
| `Step` | `int` | `not extracted` | Read-only step state exposed by the component. |
| `StepCount` | `int` | `not extracted` | Read-only step count state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `IllustrationPalette` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Background` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Surface` | `Color` | `—` | Structured data supplied by the consuming application. |
| `SurfaceMuted` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Border` | `Color` | `—` | Structured data supplied by the consuming application. |
| `BorderStrong` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Ink` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Secondary` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Muted` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Accent` | `Color` | `—` | Structured data supplied by the consuming application. |
| `AccentSubtle` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Success` | `Color` | `—` | Structured data supplied by the consuming application. |
| `SuccessSubtle` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Warning` | `Color` | `—` | Structured data supplied by the consuming application. |
| `WarningSubtle` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Danger` | `Color` | `—` | Structured data supplied by the consuming application. |
| `DangerSubtle` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Series1` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Series2` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Series3` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Series4` | `Color` | `—` | Structured data supplied by the consuming application. |

### `PaymentFlowLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Terminal` | `string` | `—` | Text data supplied by the consuming application. |
| `TerminalMeta` | `string` | `—` | Text data supplied by the consuming application. |
| `TerminalHover` | `string` | `—` | Text data supplied by the consuming application. |
| `Processor` | `string` | `—` | Text data supplied by the consuming application. |
| `ProcessorMeta` | `string` | `—` | Text data supplied by the consuming application. |
| `ProcessorHover` | `string` | `—` | Text data supplied by the consuming application. |
| `Network` | `string` | `—` | Text data supplied by the consuming application. |
| `NetworkMeta` | `string` | `—` | Text data supplied by the consuming application. |
| `NetworkHover` | `string` | `—` | Text data supplied by the consuming application. |
| `Issuer` | `string` | `—` | Text data supplied by the consuming application. |
| `IssuerMeta` | `string` | `—` | Text data supplied by the consuming application. |
| `IssuerHover` | `string` | `—` | Text data supplied by the consuming application. |
| `Merchant` | `string` | `—` | Text data supplied by the consuming application. |
| `MerchantHover` | `string` | `—` | Text data supplied by the consuming application. |
| `Authorizing` | `string` | `—` | Text data supplied by the consuming application. |
| `CheckingRisk` | `string` | `—` | Text data supplied by the consuming application. |
| `RiskChecked` | `string` | `—` | Text data supplied by the consuming application. |
| `RoutedToBank` | `string` | `—` | Text data supplied by the consuming application. |
| `FundsHeld` | `string` | `—` | Text data supplied by the consuming application. |
| `Approved` | `string` | `—` | Text data supplied by the consuming application. |

### `PaymentOutcome` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Approved` | `0` |  |
| `Declined` | `1` |  |

## Related

- [Illustration](/arc/illustration): Reusable retained DrawingSurface host for animated Arc architectural illustrations.
- [Data flow](/arc/data-flow): Sources feed hollow dots into a Transform core where they morph into solid accent squares and fan out to destinations.
- [Multi-region failover](/arc/multi-region-failover): 2.5D isometric global load balancer with 6-instance regions, parabolic request arcs, health checks, and 6-step scrubber.
- [Vector search](/arc/vector-search): Tilted 2.5D embedding plane where documents cluster by topic, link neighbors, hop graph paths, and rank Top-K matches.

## Source

- `src/AwA.Arc.Extras/Illustrations/PaymentFlow.cs`
- NuGet package: `AwAUI.Arc`
