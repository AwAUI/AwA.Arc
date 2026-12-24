---
title: "Contact section"
summary: "A validated contact form that morphs into a confirmation, support channels, and office cards with local times."
---

<Demo name="Contact section" />

## When to use

`ContactSection` pairs a client-validated inquiry form on the left with direct support channels and live-clock studio cards on the right. Visitors enter their name, work email, inquiry topic, and message (with character count); submitting valid inputs transitions the form column into a personalized confirmation state, while office cards compute local `HH:mm` times and `"Open"` / `"Offline"` badges from `UtcOffsetHours`.

- **Product Contact and Sales pages** combining a structured inquiry form with expected SLA badges and studio locations.
- **Enterprise support portals** giving visitors a choice between submitting a routed ticket, emailing support, or joining community Discord.
- **Global agency or company pages** displaying regional studio hours and live local times beside the contact form.

## When not to use

- **Capturing only an email address for product updates**: use [Newsletter signup](/arc/newsletter-signup).
- **Long multi-page onboarding or qualification questionnaires**: use [Multi-step form](/arc/multi-step-form).
- **Common questions visitors can self-serve before writing in**: place [FAQ section](/arc/faq-section) ahead of `ContactSection`.
- **Interactive global map visualization of studio pins**: use [Offices map](/arc/offices-map) when geography and daylight shading are the primary focus.

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and register Arc theme tokens and marketing block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<ContactSection Heading="Talk with the Arc team"
                Subheading="Average reply under two business hours for enterprise and support inquiries." />
```

### C#

```csharp
using AwA.Arc.Blocks;

var contact = new ContactSection
{
    Heading = "Get in touch",
    Subheading = "Our solutions engineering team replies within one business day.",
    Offices =
    [
        new("San Francisco", "548 Market St, Suite 41200", -7, "Mon–Fri · 9am–6pm PT"),
        new("London", "14 Finsbury Square, EC2A 1BR", 1, "Mon–Fri · 9am–6pm BST"),
        new("Tokyo", "Shibuya Scramble Square 24F", 9, "Mon–Fri · 10am–7pm JST"),
    ],
};
```

### Anatomy and validation

1. **Header bar**: Renders a mail glyph alongside `Heading` and `Subheading`.
2. **Left column — validated form**:
   - **Your name (`Input`)**: Requires at least 2 trimmed characters (`"Please enter your name."`).
   - **Work email (`Input`, `InputType = "email"`)**: Requires `@` with a `.` in the domain portion (`"Please enter a valid work email address."`).
   - **Topic (`Select`)**: Four preconfigured routing options (`Enterprise & licensing`, `Technical support`, `Partnerships & agencies`, `Security & compliance`).
   - **How can we help? (`Textarea`)**: 4 rows, `MaxLength = 600`, `ShowCount = true`, requiring at least 10 trimmed characters (`"Please include at least 10 characters so we can route your request."`).
   - **Confirmation state**: Replaces the form with a green check badge, `"Message received"` confirmation naming the sender and email, and a `"Send another message"` reset button.
3. **Right column — channels & global studios**:
   - Two support channel cards (`Email support` · `support@arc.dev` · `2h avg SLA`, and `Live Discord` · `discord.gg/arc-ui` · `14k builders`).
   - Office cards computed from `DateTime.UtcNow.AddHours(office.UtcOffsetHours)`, showing `HH:mm` (`tabular-nums`) and an `"Open"` (`9 <= Hour < 18`) or `"Offline"` status badge.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-danger-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-success-subtle`, `--arc-surface`, `--arc-surface-raised`

## Motion

- Form controls (`Input`, `Select`, `Textarea`, `Button`) and status badges inherit `ArcThemeManager.MotionLevel` (**Full**, **Reduced**, or **Off**) for focus rings, hover states, and press feedback.
- Transitioning from the form state to the `"Message received"` confirmation panel updates cleanly on reactive state change without layout thrashing.

## Accessibility and keyboard

- **Polite submission announcements**: Successful submission updates `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) with `"Contact form submitted for {name}"`.
- **Inline error banner**: Invalid submissions display a `danger` banner pairing `ArcIcons.CircleAlert` with explicit corrective guidance, clearing automatically as the user edits the fields.
- **Explicit open/closed text**: Office availability pairs dot color with explicit `"Open"` or `"Offline"` badge text and local hours copy.
- **Keyboard flow**: `Tab` / `Shift+Tab` moves through `Your name`, `Work email`, `Topic` (`Select`), `How can we help?` (`Textarea`), and `"Send message"` (or `"Send another message"` after submission).

## API reference

Public properties on `ContactSection` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Talk with the Arc team"` | Primary heading displayed in the block header bar. |
| `Subheading` | `string` | `"Average reply under two business hours for enterprise and support inquiries."` | Secondary description displayed beneath `Heading`. |
| `Offices` | `IReadOnlyList<ContactOffice>?` | `null` | Studio cards rendered on the right column; falls back to San Francisco, London, and Tokyo when `null` or empty. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ContactOffice` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `City` | `string` | `—` | City name displayed as the office card title. |
| `Address` | `string` | `—` | Street address rendered beneath the city name (truncated if narrow). |
| `UtcOffsetHours` | `int` | `—` | Integer UTC hour offset used to compute the studio's local `HH:mm` clock and `"Open"` status (`09:00–18:00`). |
| `Hours` | `string` | `—` | Human-readable working-hours caption (for example `"Mon–Fri · 9am–6pm PT"`). |

## Related

- [Offices map](/arc/offices-map): Dotted world map with daylight band and clickable office pins.
- [FAQ section](/arc/faq-section): Self-service Q&A showcase with Accordion, Topic Rail, and Searchable List modes.
- [Newsletter signup](/arc/newsletter-signup): Compact email subscription block when a full contact form is unnecessary.
- [Multi-step form](/arc/multi-step-form): Guided multi-step wizard for complex onboarding or intake flows.
- [Team showcase](/arc/team-showcase): Department-filtered team gallery with member bios.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Content/ContactSection.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
