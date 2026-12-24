---
title: "Invoice studio"
summary: "An invoice editor with a live printed preview: a client and payment terms, line items with quantity, price and tax, a discount as a percentage or an amount, totals that follow every edit, and a checked send."
---

<Demo name="Invoice studio" />

## When to use

`InvoiceStudio` — An invoice editor with a live printed preview: a client and payment terms, line items with quantity, price and tax, a discount as a percentage or an amount, totals that follow every edit, and a checked send.

- Use when you need an invoice editor with a live printed preview: a client and payment terms, line items with quantity, price and tax, a discount as a percentage or an amount, totals that follow every edit, and a checked send.
- **Complete workspace templates**: assemble full-page CRM, calendar, inbox, commerce, or project views wired to Arc tokens.
- **Interactive product prototypes**: demonstrate realistic multi-panel workflows with keyboard navigation and live state.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.Screens` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensCommerceControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`InvoiceStudio` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Full-page Invoice Studio screen (1:1 port of official `uiarc.dev/components/screens/invoice-studio`): Features a multi-invoice billing workspace for Northstar Studio with sidebar navigation (All invoices, Drafts, Open, Overdue, Paid), Receivables client ledger, Collected in November summary, a single retained 60fps DrawingSurface Receivables & Cashflow breakdown bar with spring-animated status segments and 3-month collection trend sparkline, grouped searchable invoice list, inline-editable invoice paper (add/edit/reorder/remove lines, notes, edit/preview mode toggle, live totals with tax & discount), docked right invoice details panel (client, payment terms, sales tax, discount, Stripe/Apple Pay/Google Pay/ACH payment method toggles, automatic reminders, activity timeline), validated Send Invoice modal, Record Payment / Send Reminder / Duplicate / Delete / CSV Export actions, and floating Undo toast with zero root Build rebuilds across all interactions.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `dialog`, `status`.
- **ARIA attributes**: `aria-atomic`, `aria-current`, `aria-describedby`, `aria-label`, `aria-labelledby`, `aria-live`, `aria-modal`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Performance**: Full-page Invoice Studio screen (1:1 port of official `uiarc.dev/components/screens/invoice-studio`): Features a multi-invoice billing workspace for Northstar Studio with sidebar navigation (All invoices, Drafts, Open, Overdue, Paid), Receivables client ledger, Collected in November summary, a single retained 60fps DrawingSurface Receivables & Cashflow breakdown bar with spring-animated status segments and 3-month collection trend sparkline, grouped searchable invoice list, inline-editable invoice paper (add/edit/reorder/remove lines, notes, edit/preview mode toggle, live totals with tax & discount), docked right invoice details panel (client, payment terms, sales tax, discount, Stripe/Apple Pay/Google Pay/ACH payment method toggles, automatic reminders, activity timeline), validated Send Invoice modal, Record Payment / Send Reminder / Duplicate / Delete / CSV Export actions, and floating Undo toast with zero root Build rebuilds across all interactions.

## API reference

Public properties and callbacks on `InvoiceStudio`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides or selects the Arc motion intensity used by this component. |
| `SenderAddress` | `string` | `"44 Hudson Street, New York, NY 10013"` | Text value controlling the component's sender address content. |
| `SenderBank` | `string` | `"Chase, routing 021000021, account ending 4821"` | Text value controlling the component's sender bank content. |
| `SenderEmail` | `string` | `"billing@northstar.studio"` | Text value controlling the component's sender email content. |
| `SenderName` | `string` | `"Northstar Studio"` | Text value controlling the component's sender name content. |
| `Title` | `string` | `"Invoice studio"` | Primary title displayed by the component. |
| `Today` | `DateOnly?` | `null` | Controls the today setting. |
| `OnReady` | `Action<InvoiceStudio>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveView` | `string` | `not extracted` | Read-only active view state exposed by the component. |
| `Clients` | `IReadOnlyList<InvoiceStudioClient>` | `not extracted` | Read-only clients state exposed by the component. |
| `CollectedNovemberCount` | `int` | `not extracted` | Read-only collected november count state exposed by the component. |
| `CollectedNovemberTotal` | `double` | `not extracted` | Read-only collected november total state exposed by the component. |
| `CurrentToday` | `DateOnly` | `not extracted` | Read-only current today state exposed by the component. |
| `DraftsTotal` | `double` | `not extracted` | Read-only drafts total state exposed by the component. |
| `HasUndoToast` | `bool` | `not extracted` | Read-only has undo toast state exposed by the component. |
| `Invoices` | `IReadOnlyList<InvoiceRecord>` | `not extracted` | Read-only invoices state exposed by the component. |
| `IsDetailsPanelOpen` | `bool` | `not extracted` | Read-only is details panel open state exposed by the component. |
| `IsPaymentLinkCopied` | `bool` | `not extracted` | Read-only is payment link copied state exposed by the component. |
| `IsPreviewMode` | `bool` | `not extracted` | Read-only is preview mode state exposed by the component. |
| `IsReminderSentForSelected` | `bool` | `not extracted` | Read-only is reminder sent for selected state exposed by the component. |
| `IsSendDialogOpen` | `bool` | `not extracted` | Read-only is send dialog open state exposed by the component. |
| `LastExportedCsv` | `string` | `not extracted` | Read-only last exported csv state exposed by the component. |
| `OpenTotal` | `double` | `not extracted` | Read-only open total state exposed by the component. |
| `OverdueTotal` | `double` | `not extracted` | Read-only overdue total state exposed by the component. |
| `SaveState` | `string` | `not extracted` | Read-only save state state exposed by the component. |
| `SearchQuery` | `string` | `not extracted` | Read-only search query state exposed by the component. |
| `SelectedInvoice` | `InvoiceRecord` | `not extracted` | Read-only selected invoice state exposed by the component. |
| `SelectedInvoiceId` | `string` | `not extracted` | Read-only selected invoice id state exposed by the component. |
| `ToastMessage` | `string?` | `not extracted` | Read-only toast message state exposed by the component. |
| `ToastTone` | `string?` | `not extracted` | Read-only toast tone state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `InvoiceActivityEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `When` | `string` | `—` | Text data supplied by the consuming application. |
| `AvatarInitials` | `string?` | `—` | Text data supplied by the consuming application. |
| `AvatarTone` | `string?` | `—` | Text data supplied by the consuming application. |

### `InvoicePaymentMethods` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Card` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ApplePay` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `GooglePay` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Bank` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `InvoiceRecord` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Number` | `string` | `—` | Text data supplied by the consuming application. |
| `ClientId` | `string` | `—` | Text data supplied by the consuming application. |
| `Status` | `InvoiceStatus` | `—` | Structured data supplied by the consuming application. |
| `Issued` | `DateOnly` | `—` | Structured data supplied by the consuming application. |
| `TermsDays` | `int` | `—` | Numeric value supplied by the consuming application. |
| `TaxRatePercent` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Items` | `IReadOnlyList<InvoiceStudioLine>` | `—` | Collection data supplied by the consuming application. |
| `Notes` | `string` | `—` | Text data supplied by the consuming application. |
| `Methods` | `InvoicePaymentMethods` | `—` | Structured data supplied by the consuming application. |
| `Reminders` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Activity` | `IReadOnlyList<InvoiceActivityEvent>` | `—` | Collection data supplied by the consuming application. |
| `PaidOn` | `DateOnly?` | `—` | Structured data supplied by the consuming application. |
| `PaidWith` | `string?` | `—` | Text data supplied by the consuming application. |
| `DiscountPercent` | `double` | `—` | Numeric value supplied by the consuming application. |

### `InvoiceStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Draft` | `0` |  |
| `Sent` | `1` |  |
| `Paid` | `2` |  |

### `InvoiceStudioClient` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Email` | `string` | `—` | Text data supplied by the consuming application. |
| `Address` | `string` | `—` | Text data supplied by the consuming application. |
| `Contact` | `string` | `—` | Text data supplied by the consuming application. |
| `Tone` | `string` | `—` | Text data supplied by the consuming application. |
| `Mark` | `string` | `—` | Text data supplied by the consuming application. |
| `AddressLine2` | `string?` | `—` | Text data supplied by the consuming application. |

### `InvoiceStudioLine` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Description` | `string` | `—` | Human-readable descriptive text. |
| `Quantity` | `int` | `—` | Numeric value supplied by the consuming application. |
| `UnitPrice` | `double` | `—` | Numeric value supplied by the consuming application. |
| `TaxRatePercent` | `double` | `—` | Numeric value supplied by the consuming application. |

## Related

- [Product listing](/arc/product-listing): A product listing page: category chips, a price range, an in-stock switch and a sort over a responsive grid of product cards with ratings, reduced prices, colors and quick add to cart.
- [Product detail](/arc/product-detail): A product page: pictures per color with thumbnails, the price, color swatches, sizes with their stock, a quantity, add to cart and save, and the details and reviews behind a switch.

## Source

- `src/AwA.Arc.Blocks.Screens.Commerce/Screens/Commerce/InvoiceStudio.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
