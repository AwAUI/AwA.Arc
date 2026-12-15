# Payment flow

> Animated card tokenization, issuer authorization and merchant settlement flow.

## Identity

- Kind: `component`
- Section / category: `Components` / `Illustrations`
- Class: `AwA.Arc.PaymentFlow`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Extras`
- Gallery: https://awaui.com/arc/core/payment-flow
- Canonical markdown: https://awaui.com/arc/components/payment-flow.md
- Generated from AwA.Arc `0.1.9`
- React Arc design counterpart: https://uiarc.dev/components/payment-flow (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need animated card tokenization, issuer authorization and merchant settlement flow.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new PaymentFlow
{
    Amount = 42m,
    Currency = "USD",
    MerchantName = "Northwind",
    DeclineEvery = 4,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Amount` | `decimal` | `42` | `set` | `configuration` | The amount of the payment. |
| `Badge` | `string?` | `null` | `set` | `configuration` | Short badge text rendered by the component. |
| `CanvasHeight` | `float` | `220` | `set` | `configuration` | Controls the canvas height setting. |
| `CanvasWidth` | `float` | `560` | `set` | `configuration` | Controls the canvas width setting. |
| `Caption` | `string?` | `null` | `set` | `configuration` | Caption text rendered with the component. |
| `CardLast4` | `string` | `"4242"` | `set` | `configuration` | Last four digits of the payment card (default "4242"). |
| `Currency` | `string` | `"USD"` | `set` | `configuration` | ISO currency code (default "USD") or currency symbol (e.g. "$", "€"). |
| `DeclineEvery` | `int` | `4` | `set` | `configuration` | Declines every N-th payment automatically (0 disables declines). |
| `DefaultPlaying` | `bool` | `true` | `set` | `configuration` | Controls the default playing behavior or state. |
| `IsCaptionVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the caption visible state. |
| `IsPlaybackButtonVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the playback button visible state. |
| `IsPlaying` | `bool?` | `null` | `set` | `configuration` | Controls the is playing setting. |
| `Label` | `string?` | `null` | `set` | `configuration` | Visible label text rendered by the control. |
| `Labels` | `PaymentFlowLabels` | `PaymentFlowLabels` | `set` | `configuration` | Node titles, badges and caption text of the diagram. |
| `MerchantName` | `string` | `"Northwind"` | `set` | `configuration` | The merchant name shown at checkout (default "Northwind"). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional per-component override for Arc motion intensity. |
| `ShowControls` | `bool` | `true` | `set` | `configuration` | Controls whether the controls is visible. |
| `Speed` | `double` | `1` | `set` | `configuration` | Controls the speed setting. |
| `Title` | `string?` | `null` | `set` | `configuration` | Primary title displayed by the component. |
| `IsPlayingChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked after is playing changes; inspect the delegate signature for the updated value or event payload. |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | `set` | `callback` | Invoked when the paint event occurs; inspect the delegate signature for its event payload. |
| `OnPaymentCompleted` | `Action<PaymentOutcome, decimal>?` | `null` | `set` | `callback` | Invoked whenever a payment transaction completes (approved or declined) with the updated balance. |
| `OnStepChanged` | `Action<int, string>?` | `null` | `set` | `callback` | Invoked after step changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Balance` | `decimal` | `not extracted` | `get` | `read-only` | Read-only balance state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `CurrentCaption` | `string` | `not extracted` | `get` | `read-only` | Read-only current caption state exposed by the component. |
| `CurrentlyPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only currently playing state exposed by the component. |
| `HoveredNodeId` | `string?` | `not extracted` | `get` | `read-only` | Read-only hovered node id state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is animating state exposed by the component. |
| `IsPoster` | `bool` | `not extracted` | `get` | `read-only` | Read-only is poster state exposed by the component. |
| `LastOutcome` | `PaymentOutcome` | `not extracted` | `get` | `read-only` | Read-only last outcome state exposed by the component. |
| `PacketCount` | `int` | `not extracted` | `get` | `read-only` | Read-only packet count state exposed by the component. |
| `PaintCount` | `int` | `not extracted` | `get` | `read-only` | Read-only paint count state exposed by the component. |
| `PaymentCount` | `int` | `not extracted` | `get` | `read-only` | Read-only payment count state exposed by the component. |
| `SceneNodeCount` | `int` | `not extracted` | `get` | `read-only` | Read-only scene node count state exposed by the component. |
| `StaticLayerRebuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only static layer rebuild count state exposed by the component. |
| `Step` | `int` | `not extracted` | `get` | `read-only` | Read-only step state exposed by the component. |
| `StepCount` | `int` | `not extracted` | `get` | `read-only` | Read-only step count state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `IllustrationPalette` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Background` | `Color` | `` | Structured data supplied by the consuming application. |
| `Surface` | `Color` | `` | Structured data supplied by the consuming application. |
| `SurfaceMuted` | `Color` | `` | Structured data supplied by the consuming application. |
| `Border` | `Color` | `` | Structured data supplied by the consuming application. |
| `BorderStrong` | `Color` | `` | Structured data supplied by the consuming application. |
| `Ink` | `Color` | `` | Structured data supplied by the consuming application. |
| `Secondary` | `Color` | `` | Structured data supplied by the consuming application. |
| `Muted` | `Color` | `` | Structured data supplied by the consuming application. |
| `Accent` | `Color` | `` | Structured data supplied by the consuming application. |
| `AccentSubtle` | `Color` | `` | Structured data supplied by the consuming application. |
| `Success` | `Color` | `` | Structured data supplied by the consuming application. |
| `SuccessSubtle` | `Color` | `` | Structured data supplied by the consuming application. |
| `Warning` | `Color` | `` | Structured data supplied by the consuming application. |
| `WarningSubtle` | `Color` | `` | Structured data supplied by the consuming application. |
| `Danger` | `Color` | `` | Structured data supplied by the consuming application. |
| `DangerSubtle` | `Color` | `` | Structured data supplied by the consuming application. |
| `Series1` | `Color` | `` | Structured data supplied by the consuming application. |
| `Series2` | `Color` | `` | Structured data supplied by the consuming application. |
| `Series3` | `Color` | `` | Structured data supplied by the consuming application. |
| `Series4` | `Color` | `` | Structured data supplied by the consuming application. |

### `PaymentFlowLabels` (class)

Every visible word of a PaymentFlow (override for another language or domain).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Customer` | `string` | `` | Text data supplied by the consuming application. |
| `Checkout` | `string` | `` | Text data supplied by the consuming application. |
| `Gateway` | `string` | `` | Text data supplied by the consuming application. |
| `GatewayDetail` | `string` | `` | Text data supplied by the consuming application. |
| `Network` | `string` | `` | Text data supplied by the consuming application. |
| `NetworkDetail` | `string` | `` | Text data supplied by the consuming application. |
| `Issuer` | `string` | `` | Text data supplied by the consuming application. |
| `IssuerDetail` | `string` | `` | Text data supplied by the consuming application. |
| `Merchant` | `string` | `` | Text data supplied by the consuming application. |
| `MerchantDetail` | `string` | `` | Text data supplied by the consuming application. |
| `Tokenized` | `string` | `` | Text data supplied by the consuming application. |
| `Approved` | `string` | `` | Whether the issuer approved the payment. |
| `Declined` | `string` | `` | Text data supplied by the consuming application. |
| `Paid` | `string` | `` | Text data supplied by the consuming application. |
| `Failed` | `string` | `` | Text data supplied by the consuming application. |
| `Balance` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Pay` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Tokenize` | `string` | `` | Text data supplied by the consuming application. |
| `Authorize` | `string` | `` | Text data supplied by the consuming application. |
| `Check` | `string` | `` | Text data supplied by the consuming application. |
| `ApprovedStep` | `string` | `` | Text data supplied by the consuming application. |
| `DeclinedStep` | `string` | `` | Text data supplied by the consuming application. |
| `Confirmed` | `string` | `` | Text data supplied by the consuming application. |
| `Retry` | `string` | `` | Text data supplied by the consuming application. |
| `Settle` | `string` | `` | Text data supplied by the consuming application. |
| `Summary` | `string` | `` | Text data supplied by the consuming application. |

### `PaymentOutcome` (enum)

Outcome of a simulated transaction in PaymentFlow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Pending` | `` | `0` |  |
| `Approved` | `` | `1` | Whether the issuer approved the payment. |
| `Declined` | `` | `2` |  |

## Implementation notes

An animated card payment matching official `TKCode.Arc.PaymentFlow` 1:1: the customer pays at checkout, the gateway tokenizes the card, the authorization request travels through the card network to the issuing bank, the issuer approves or declines (every N-th payment), the response retraces on the return lane, and approved payments settle down the dashed payout path to grow the merchant balance.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Animated card tokenization, issuer authorization and merchant settlement flow.
- An animated card payment matching official `TKCode.Arc.PaymentFlow` 1:1: the customer pays at checkout, the gateway tokenizes the card, the authorization request travels through the card network to the issuing bank, the issuer approves or declines (every N-th payment), the response retraces on the return lane, and approved payments settle down the dashed payout path to grow the merchant balance.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Card tokenization, authorization & settlement

Watch card details flow across Customer → Checkout → Gateway (Tokenized) → Card network → Issuing bank (spinning risk check), retrace on the return lane, and settle down the dashed payout curve to grow the Merchant balance. Every 4th payment declines automatically.

````csharp
new PaymentFlow
{
    Amount = 42m,
    Currency = "USD",
    MerchantName = "Northwind",
    DeclineEvery = 4,
};
````

### EUR settlement (reduced motion poster)

Customize Currency, Amount, CardLast4, and MerchantName; reduced motion renders the settled approval snapshot.

````csharp
new PaymentFlow
{
    Amount = 128.50m,
    Currency = "EUR",
    MerchantName = "Nordic Craft",
    CardLast4 = "8819",
    MotionLevelOverride = ArcMotionLevel.Reduced,
};
````

## Related

- [Illustration](https://awaui.com/arc/components/illustration.md): Reusable framed PaintSurface canvas host for animated technical diagrams.
- [Data flow](https://awaui.com/arc/components/data-flow.md): Animated event ingestion pipeline from sources through stream and transform to warehouse.
- [Multi-region failover](https://awaui.com/arc/components/multi-region-failover.md): Interactive global load balancer with primary region failover and replica promotion.
- [Vector search](https://awaui.com/arc/components/vector-search.md): Interactive cosine-similarity embedding projection and Top-K nearest-neighbor search.

## Source and validation

- `src/AwA.Arc.Extras/Illustrations/PaymentFlow.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.1.9. Do not edit this file directly; update the generator or its curated metadata.
