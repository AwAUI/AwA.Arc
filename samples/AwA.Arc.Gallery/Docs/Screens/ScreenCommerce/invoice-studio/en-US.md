---
title: "Invoice studio"
summary: "An invoice editor with a live printed preview: a client and payment terms, line items with quantity, price and tax, a discount as a percentage or an amount, totals that follow every edit, and a checked send."
---

<Demo name="Invoice studio" />

## When to use

`InvoiceStudio` is a full-page Northstar Studio billing and receivables workspace featuring a multi-invoice sidebar (`All invoices`, `Drafts`, `Open`, `Overdue`, `Paid`, plus a client receivables ledger and `Collected in November` summary), a single retained 60fps `DrawingSurface` displaying spring-animated status breakdown bars and a 3-month collection sparkline, a grouped invoice list, an inline-editable invoice paper with Edit/Preview toggle, a docked right details panel, and a validated Send Invoice dialog.

- **Freelance, agency, and B2B billing workspaces**: author invoices directly on a live paper layout—adding, editing, reordering, or removing line items—while subtotal, percentage discount, sales tax, and grand total recalculate on every edit.
- **Receivables tracking and cashflow follow-up**: filter open vs. overdue invoices, send payment reminders, record payments with an Undo toast, duplicate or delete invoices, and export ledgers to CSV (`LastExportedCsv`).
- **Configured payment methods and automated reminders**: toggle `Card` (Stripe), `ApplePay`, `GooglePay`, and `Bank` (ACH) acceptance per invoice alongside automatic reminder schedules and an activity timeline.

## When not to use

- **Customer-facing recurring subscription settings and plan upgrades**: use [Billing overview](/arc/billing-overview) for SaaS plan management and payment method storage.
- **Storefront shopping cart and payment confirmation**: use [Checkout summary](/arc/checkout-summary) or [Checkout live](/arc/checkout-live) for e-commerce checkout flows.
- **Simple standalone invoice line-item form**: compose [Input](/arc/input), [Number field](/arc/number-field), [Select](/arc/select), and [Textarea](/arc/textarea) when you only need a lightweight embedded form.

## Usage

Install `AwAUI.Arc.Blocks.Screens` and register Arc theme tokens and commerce screen styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensCommerceControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<InvoiceStudio Title="Invoice studio"
               SenderName="Northstar Studio"
               SenderAddress="44 Hudson Street, New York, NY 10013"
               SenderEmail="billing@northstar.studio"
               SenderBank="Chase, routing 021000021, account ending 4821"
               Today="@(new DateOnly(2026, 11, 12))" />
```

### C#

```csharp
using System;
using AwA.Arc.Blocks;

var studio = new InvoiceStudio
{
    SenderName = "Northstar Studio",
    SenderEmail = "billing@northstar.studio",
    Today = new DateOnly(2026, 11, 12),
    OnReady = s =>
    {
        s.SetView("open");
        s.SelectInvoice("ns-1049");
    },
};
```

### Anatomy and states

1. **Workspace sidebar**: Switches between `All invoices`, `Drafts`, `Open`, `Overdue`, and `Paid`, lists client receivables (`client:<id>`), and summarizes November collections (`CollectedNovemberTotal`).
2. **Receivables & cashflow `DrawingSurface`**: Paints spring-animated status proportion segments (`Overdue`, `Open`, `Drafts`, `Paid`) alongside a 3-month collection trend sparkline (`Sep`–`Nov`) with hover inspection.
3. **Grouped invoice list & search**: Groups invoices by computed `InvoiceDisplayState` (`Overdue`, `Open`, `Draft`, `Paid`) with live search, CSV export, and `+ New invoice` creation.
4. **Editable invoice paper**: Lets users switch between inline editing (add/edit/reorder/remove `InvoiceStudioLine` rows and edit `Notes`) and clean printed preview (`IsPreviewMode`), validating incomplete lines (`SaveState`).
5. **Docked right details panel & Send modal**: Configures `ClientId`, `TermsDays` (`On receipt`, `Net 15`, `Net 30`, `Net 45`), `TaxRatePercent`, `DiscountPercent`, accepted `InvoicePaymentMethods`, automatic reminders, payment link copy, and the validated Send Invoice modal (`IsSendDialogOpen`).

### Design tokens

Tokens referenced by this screen and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- The Receivables & Cashflow `DrawingSurface` animates status breakdown segments (`_animFractions`) on 60fps springs whenever invoice totals or statuses change, stopping the frame loop cleanly once settled.
- Honors `ArcThemeManager.MotionLevel` (or the local `MotionLevel` override): **Full** runs segment springs, Send dialog scale/fade, and Undo toast entrance, **Reduced** replaces spatial motion with quick fades, and **Off** snaps immediately.

## Accessibility and keyboard

- **Roles and live announcements**: The Send Invoice modal exposes `dialog` semantics (`aria-modal`, `aria-labelledby`, `aria-describedby`), active navigation/tabs expose `aria-current` and `aria-selected`, and invoice creation, payment recording, reminders, and validation errors announce updates via a polite `status` live region (`aria-live="polite"`, `aria-atomic="true"`).
- **Non-color cues**: Invoice states (`Draft`, `Open`, `Overdue`, `Paid`) and due-date countdowns pair tinted badges with explicit text labels (for example `"3 days overdue"` or `"Due tomorrow"`).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `/` | Focuses the invoice search field when focus is outside text inputs. |
| `N` | Creates a new draft invoice and selects it for editing. |
| `Escape` | Closes the Send Invoice dialog, dismisses narrow details/list/sidebar drawers, or clears the active toast. |

## API reference

Public properties and callbacks on `InvoiceStudio`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Invoice studio"` | Primary screen title and workspace label. |
| `SenderName` | `string` | `"Northstar Studio"` | Issuing business name printed on the invoice paper. |
| `SenderAddress` | `string` | `"44 Hudson Street, New York, NY 10013"` | Issuing street address printed on the invoice paper. |
| `SenderEmail` | `string` | `"billing@northstar.studio"` | Issuing billing email address. |
| `SenderBank` | `string` | `"Chase, routing 021000021, account ending 4821"` | Bank remittance details printed on the invoice paper. |
| `Today` | `DateOnly?` | `null` | Optional reference date used to compute overdue status (defaults to `2026-11-12`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing or local control. |
| `OnReady` | `Action<InvoiceStudio>?` | `null` | Invoked once when mounted for programmatic control or test inspection. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveView` | `string` | `not extracted` | Read-only active sidebar filter (`"all"`, `"drafts"`, `"open"`, `"overdue"`, `"paid"`, or `"client:<id>"`). |
| `Clients` | `IReadOnlyList<InvoiceStudioClient>` | `not extracted` | Read-only list of client accounts available in the workspace. |
| `CollectedNovemberCount` | `int` | `not extracted` | Read-only count of invoices paid in November. |
| `CollectedNovemberTotal` | `double` | `not extracted` | Read-only dollar total collected in November. |
| `CurrentToday` | `DateOnly` | `not extracted` | Read-only resolved reference date used for due/overdue calculations. |
| `DraftsTotal` | `double` | `not extracted` | Read-only total dollar amount across draft invoices. |
| `HasUndoToast` | `bool` | `not extracted` | Read-only flag indicating whether the active toast offers an Undo action. |
| `Invoices` | `IReadOnlyList<InvoiceRecord>` | `not extracted` | Read-only current list of invoices in the workspace. |
| `IsDetailsPanelOpen` | `bool` | `not extracted` | Read-only flag indicating whether the right Invoice Details panel is open. |
| `IsPaymentLinkCopied` | `bool` | `not extracted` | Read-only flag indicating whether the shareable payment link was recently copied. |
| `IsPreviewMode` | `bool` | `not extracted` | Read-only flag indicating whether the invoice paper is in clean print preview mode. |
| `IsReminderSentForSelected` | `bool` | `not extracted` | Read-only flag indicating whether a reminder was sent for `SelectedInvoiceId`. |
| `IsSendDialogOpen` | `bool` | `not extracted` | Read-only flag indicating whether the Send Invoice modal is open. |
| `LastExportedCsv` | `string` | `not extracted` | Read-only CSV payload generated by the most recent export action. |
| `OpenTotal` | `double` | `not extracted` | Read-only total dollar amount across open (not yet overdue) invoices. |
| `OverdueTotal` | `double` | `not extracted` | Read-only total dollar amount across overdue invoices. |
| `SaveState` | `string` | `not extracted` | Read-only validation state of the active invoice (`"saved"` or `"invalid"`). |
| `SearchQuery` | `string` | `not extracted` | Read-only live search query filtering the invoice list. |
| `SelectedInvoice` | `InvoiceRecord` | `not extracted` | Read-only currently selected `InvoiceRecord`. |
| `SelectedInvoiceId` | `string` | `not extracted` | Read-only ID of the currently selected invoice. |
| `ToastMessage` | `string?` | `not extracted` | Read-only active toast message, or `null`. |
| `ToastTone` | `string?` | `not extracted` | Read-only semantic tone of the active toast, or `null`. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` | Disables motion and applies all visual updates immediately. |

### `InvoiceActivityEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the invoice timeline event. |
| `Text` | `string` | `—` | Event description shown in the details panel timeline. |
| `When` | `string` | `—` | Formatted relative or timestamp label. |
| `AvatarInitials` | `string?` | `null` | Optional two-letter actor initials for team actions. |
| `AvatarTone` | `string?` | `null` | Optional semantic color tone for the actor badge. |

### `InvoicePaymentMethods` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Card` | `bool` | `—` | Enables credit/debit card payments via Stripe. |
| `ApplePay` | `bool` | `—` | Enables Apple Pay express settlement. |
| `GooglePay` | `bool` | `—` | Enables Google Pay express settlement. |
| `Bank` | `bool` | `—` | Enables ACH bank transfer settlement. |

### `InvoiceRecord` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique invoice identifier. |
| `Number` | `string` | `—` | Formatted invoice number (for example `"NS-1049"`). |
| `ClientId` | `string` | `—` | Identifier referencing an `InvoiceStudioClient`. |
| `Status` | `InvoiceStatus` | `—` | Persisted invoice lifecycle status (`Draft`, `Sent`, or `Paid`). |
| `Issued` | `DateOnly` | `—` | Issue date used with `TermsDays` to compute the due date. |
| `TermsDays` | `int` | `—` | Payment terms in days (`0` for Due on receipt, `15`, `30`, or `45`). |
| `TaxRatePercent` | `double` | `—` | Sales tax percentage applied after discount. |
| `Items` | `IReadOnlyList<InvoiceStudioLine>` | `—` | Line items billed on this invoice. |
| `Notes` | `string` | `—` | Footer payment or thank-you notes rendered on the invoice sheet. |
| `Methods` | `InvoicePaymentMethods` | `—` | Enabled online and bank payment methods. |
| `Reminders` | `bool` | `—` | Whether automatic due-date reminders are enabled. |
| `Activity` | `IReadOnlyList<InvoiceActivityEvent>` | `—` | Audit trail events displayed in the right details panel. |
| `PaidOn` | `DateOnly?` | `null` | Optional settlement date when `Status` is `Paid`. |
| `PaidWith` | `string?` | `null` | Optional settlement method label when `Status` is `Paid`. |
| `DiscountPercent` | `double` | `0` | Optional percentage discount (`0`–`100`) subtracted before tax. |

### `InvoiceStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Draft` | `0` | Unpublished invoice draft still being edited. |
| `Sent` | `1` | Issued to the client; displays as `Open` or `Overdue` depending on due date. |
| `Paid` | `2` | Settled in full with `PaidOn` and `PaidWith` recorded. |

### `InvoiceStudioClient` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique client identifier. |
| `Name` | `string` | `—` | Client company name. |
| `Email` | `string` | `—` | Client billing email address. |
| `Address` | `string` | `—` | Primary client street address line. |
| `Contact` | `string` | `""` | Primary billing contact person name. |
| `Tone` | `string` | `"sky"` | Semantic color tone for the client badge. |
| `Mark` | `string` | `"lens"` | Vector mark key rendered for the client in the sidebar ledger. |
| `AddressLine2` | `string?` | `null` | Optional city, state, and postal code second address line. |

### `InvoiceStudioLine` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique line-item identifier. |
| `Description` | `string` | `—` | Service or deliverable description text. |
| `Quantity` | `int` | `—` | Billable quantity. |
| `UnitPrice` | `double` | `—` | Unit price in USD before discount and tax. |
| `TaxRatePercent` | `double` | `0` | Optional per-line tax rate percentage. |

## Related

- [Billing overview](/arc/billing-overview): SaaS subscription plan and saved payment method management.
- [Checkout summary](/arc/checkout-summary): Storefront order summary and payment confirmation block.
- [Product listing](/arc/product-listing): Merchant catalog management screen.
- [Product detail](/arc/product-detail): Merchant SKU editor and live storefront product page.

## Source

- `src/AwA.Arc.Blocks.Screens.Commerce/Screens/Commerce/InvoiceStudio.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
