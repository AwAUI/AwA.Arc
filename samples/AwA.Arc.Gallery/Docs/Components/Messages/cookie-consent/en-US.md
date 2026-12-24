---
title: "Cookie consent"
summary: "Privacy consent banner with Accept all, Reject optional and granular category toggles."
---

<Demo name="Interactive privacy consent & category preferences" />

## When to use

`CookieConsent` presents a clear, non-blocking privacy consent card with equal-weight **Accept all** and **Reject optional** actions alongside an expandable **Customize** panel for per-category switches. Once the visitor saves, accepts, or rejects optional categories, `OnConsentSaved` receives the resolved `IReadOnlyDictionary<string, bool>` map and the banner closes cleanly.

- **Web and desktop telemetry consent**: gate analytics, crash diagnostics, or personalization features until the user explicitly confirms their preference.
- **Equal-weight compliance layouts**: display Accept all and Reject optional side by side so declining optional tracking is as straightforward as accepting it.
- **Granular category preferences**: let users expand Customize to toggle individual `CookieConsentCategory` switches while locking `Required = true` categories always on.
- **Controlled preferences drawer or re-opening flow**: bind `Open` and `OpenChanged` so a footer link or settings button can reopen the consent card at any time.

## When not to use

- **Site-wide announcements that require no choice** (such as release notes or maintenance windows): use [Announcement bar](/arc/announcement-bar).
- **Brief action confirmations that close automatically**: use [Toast & stack](/arc/toast) or [Toast](/arc/toast-card).
- **Blocking confirmations that must interrupt the workflow** (such as an age gate or destructive confirmation): use [Dialog](/arc/dialog).
- **Static inline notices inside a page section**: use [Alert](/arc/alert).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<CookieConsent Title="We value your privacy"
               Description="We use essential cookies to keep this app running smoothly and optional cookies to measure reliability."
               Categories="@privacyCategories"
               Open="@_consentOpen"
               OpenChanged="open => _consentOpen = open"
               OnConsentSaved="SaveConsent" />

@code {
    bool _consentOpen = true;

    IReadOnlyList<CookieConsentCategory> privacyCategories =>
    [
        new("necessary", "Strictly necessary", "Required for core session security and page navigation.", Required: true, DefaultEnabled: true),
        new("analytics", "Analytics", "Helps us understand usage patterns and improve performance.", Required: false, DefaultEnabled: false),
        new("marketing", "Personalization", "Remembers preferences and tailors product announcements.", Required: false, DefaultEnabled: false),
    ];

    void SaveConsent(IReadOnlyDictionary<string, bool> choices)
    {
        // Persist choices and enable optional telemetry only for entries marked true.
    }
}
```

### C# composition

```csharp
new CookieConsent
{
    Categories = CookieConsent.DefaultCategories,
    DefaultOpen = true,
    OnConsentSaved = prefs =>
    {
        bool analyticsAllowed = prefs.TryGetValue("analytics", out bool enabled) && enabled;
        ApplyTelemetryPreference(analyticsAllowed);
    },
};
```

## Examples

### Compact compliance banner

Customize `Title`, `Description`, `AcceptAllLabel`, `RejectOptionalLabel`, and `Categories` for minimal two-category deployments such as desktop crash diagnostics.

<Demo name="Compact compliance banner" />

```csharp
new CookieConsent
{
    Title = "Telemetry preferences",
    Description = "Essential storage is always on. Optional crash diagnostics help improve reliability.",
    AcceptAllLabel = "Allow diagnostics",
    RejectOptionalLabel = "Essential only",
    Categories =
    [
        new("essential", "Essential", "Session security and theme preferences.", Required: true, DefaultEnabled: true),
        new("diagnostics", "Crash diagnostics", "Anonymized stack traces and frame timings.", Required: false, DefaultEnabled: true),
    ],
    OnConsentSaved = prefs => SaveConsent(prefs),
};
```

## Anatomy and states

1. **Header block**: displays a `36px` (`size-9`) tinted `ArcIcons.Cookie` badge next to `Title` (`text-sm font-semibold`) and `Description` (`text-xs leading-relaxed text-secondary`).
2. **Expandable category panel** (`data-slot="arc-cookie-preferences"`): revealed when `Customize` is clicked (`data-customizing="true"`). Each `CookieConsentCategory` row shows `Title`, an optional `"Required"` pill, `Description`, and a `Role.Switch` toggle (`data-slot="arc-cookie-category-toggle"`).
3. **Action footer**: places `Customize` / `"Hide options"` (`data-slot="arc-cookie-customize"`) opposite `Reject optional` (`data-slot="arc-cookie-reject"`) and the primary action button (`Accept all` or `Save preferences`, `data-slot="arc-cookie-accept"` / `"arc-cookie-save"`).
4. **Card surface**: `max-w-[520px]` `rounded-surface` container (`bg-surface-raised`, `border-border`, `shadow-floating`).

### Interaction states and controlled mode

- **Default categories**: omitting `Categories` uses `CookieConsent.DefaultCategories` (`necessary` required + on, `analytics` optional, `marketing` optional).
- **Required lock**: categories with `Required: true` always evaluate to `true` in `OnConsentSaved`, render a `"Required"` pill, and disable their switch (`opacity-60 cursor-default`).
- **Controlled / Uncontrolled visibility**: omit `Open` to use internal state starting at `DefaultOpen` (`true`), or bind `Open` + `OpenChanged` to persist consent across sessions and reopen on demand.

### Content guidelines and best practices

- Give `AcceptAllLabel` and `RejectOptionalLabel` clear, balanced copy so refusing optional tracking never feels hidden.
- Keep `Category` descriptions to one plain sentence explaining what data is collected and why.
- Gate optional analytics or marketing code strictly on `OnConsentSaved` (or persisted user preferences) rather than enabling them before consent is granted.

### Composition and design tokens

`Class` merges Tailwind/Arc utility classes onto the consent card, and `Rest` forwards unmatched attributes.

Tokens referenced by this component: `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-border`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-thumb`, `--arc-control-track`, `--arc-focus-ring`, `--arc-foreground`, `--arc-muted`, `--arc-secondary`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`.

## Motion

- Honors `ArcThemeManager.MotionLevel`: category switches smoothly translate the thumb (`transition-transform`) and color-transition track fills (`transition-colors`), while action buttons apply subtle `arc-press-97` press feedback.

## Accessibility and keyboard

- **ARIA attributes**: the card renders with `Role.Dialog` (`aria-label` set to `Title`) and `data-customizing="true"|"false"`. Each category switch uses `Role.Switch`, `aria-checked="true"|"false"`, `aria-label` set to the category `Title`, and `Disabled = true` when `Required` is `true`.
- **Keyboard**: `Tab` / `Shift+Tab` moves sequentially through the category switches (when expanded) and the `Customize`, `Reject optional`, and `Accept all` / `Save preferences` buttons; `Space` or `Enter` toggles switches and activates buttons.

## API reference

Public properties and callbacks on `CookieConsent`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"We value your privacy"` | Banner heading and accessible dialog label. |
| `Description` | `string` | `"We use essential cookies to keep this app running smoothly and optional cookies to measure reliability."` | Supporting explanation copy beneath `Title`. |
| `Categories` | `IReadOnlyList<CookieConsentCategory>` | `DefaultCategories` | Privacy categories shown in Customize mode; required categories remain locked on. |
| `Open` | `bool?` | `null` | Controlled visibility override; combine with `OpenChanged` to manage visibility externally. |
| `DefaultOpen` | `bool` | `true` | Initial uncontrolled visibility when `Open` is `null`. |
| `OpenChanged` | `Action<bool>?` | `null` | Callback invoked when visibility changes (for example, closing after consent is saved). |
| `AcceptAllLabel` | `string` | `"Accept all"` | Label for the primary accept-all button. |
| `RejectOptionalLabel` | `string` | `"Reject optional"` | Label for the reject-optional button. |
| `CustomizeLabel` | `string` | `"Customize"` | Label for the button that toggles the category preferences panel. |
| `SaveLabel` | `string` | `"Save preferences"` | Label for the primary save button shown while customizing categories. |
| `OnConsentSaved` | `Action<IReadOnlyDictionary<string, bool>>?` | `null` | Raised with the final category-to-boolean map when accepting all, rejecting optional, or saving custom preferences. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the consent card. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the root card element. |

## Supporting types

### `CookieConsentCategory` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Required unique key reported in the `OnConsentSaved` dictionary. |
| `Title` | `string` | `—` | Category display heading and `aria-label` for its switch. |
| `Description` | `string` | `—` | Concise explanation of what the category covers. |
| `Required` | `bool` | `false` | Locks the category on, renders a `"Required"` badge, and disables its toggle. |
| `DefaultEnabled` | `bool` | `false` | Initial switch state in Customize mode before the user toggles it. |

## Related

- [Alert](/arc/alert): Semantic inline status banner for page-level warnings and notices.
- [Announcement bar](/arc/announcement-bar): Top-level release banner with badge, CTA link, and dismiss control.
- [Toast & stack](/arc/toast): FIFO reactive notification queue with auto-dismiss clock and inline actions.
- [Dialog](/arc/dialog): Modal confirmation dialog for blocking decisions.

## Source

- `src/AwA.Arc.Primitives/Messages/CookieConsent.cs`
- NuGet package: `AwAUI.Arc`
