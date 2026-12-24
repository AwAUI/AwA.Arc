---
title: "Hero signup"
summary: "A landing hero with a large headline and an email field that validates, joins, and confirms in place, over a quiet dot-grid field with an avatar proof row."
---

<Demo name="Hero signup" />

## When to use

`HeroSignup` opens a landing page whose primary conversion is collecting an email address—such as a waitlist, private beta, or early-access launch. An accent eyebrow badge introduces the release, a centered headline and subheadline frame the promise, and an email input paired with `"Join waitlist"` validates the address, confirms in place, increments the live waitlist counter, and displays a row of avatars underneath—all over a subtle procedural dot-grid `DrawingSurface`.

- **A waitlist or early-access landing page** where signing up with an email address is the main action above the fold.
- **A pre-launch product teaser** pairing a clear value proposition with social proof (`AvatarGroup` + live waiting count).
- **A lightweight top section** that creates atmospheric depth via a static procedural dot grid without loading heavy hero artwork.

## When not to use

- **Account login or password-based registration**: Use [Sign in](/arc/sign-in) or [Signup form](/arc/signup-form) for authentication flows.
- **A newsletter section showing past issues**: Use [Newsletter signup](/arc/newsletter-signup), which pairs an email capsule with a stacked `"Margins"` issue preview and async submission hook.
- **A hero showcasing a live product dashboard or triage inbox**: Use [Hero section](/arc/hero-section) or [Aurora hero](/arc/hero-aurora).

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and register Arc theme tokens and marketing block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<HeroSignup Eyebrow="EARLY ACCESS · FALL 2026"
            Headline="Build native-speed apps with web-grade velocity"
            Subheadline="Join engineering leaders getting first access to the AwA.Arc desktop & web component suite." />
```

### Imperative C# usage

```csharp
var hero = new HeroSignup
{
    Eyebrow = "PRIVATE BETA · AUTUMN 2026",
    Headline = "Release notes your whole team reads",
    Subheadline = "Get early access to AwA.Arc blocks, charts, and theme tokens.",
    Class = "rounded-surface overflow-hidden",
};
```

## Anatomy and states

### Anatomy

1. **Procedural dot-grid backdrop (`DrawingSurface`)**: Draws `1.3 px` circles spaced `22 px` apart using `BorderStrong` at `45%` opacity (`pointer-events-none`, `opacity-60`) behind the centered hero stack.
2. **Eyebrow & headline stack**: Displays `Eyebrow` inside an accent `Badge` with a status dot, followed by `Headline` and `Subheadline`.
3. **Waitlist form & in-place confirmation**:
   - **Default state**: Email `Input` (`Placeholder = "you@company.com"`, `InputType = "email"`) beside a primary `"Join waitlist"` button. Typing clears any visible validation error.
   - **Validation error**: Checks that the trimmed input contains `'@'` with a valid domain containing `'.'`; otherwise renders `"Please enter a valid work or personal email address."` with an alert icon in `--arc-danger`.
   - **Confirmed state**: Replaces the input row with a success-tinted confirmation banner (`"You're on the list! Confirmation sent to {email}"`) and an `"Add another"` ghost button that resets the form.
4. **Social proof row**: Renders an `AvatarGroup` (`Max = 4`, `ControlSize.Small`) beside the formatted waitlist counter (`"4,280 engineers & designers waiting"`, incrementing by `1` on each submission).
5. **Live region (`BlockAnnouncer`)**: Announces `"Waitlist spot reserved for {email}"` when a submission succeeds.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the `BlockParts.Shell` container (`arc-block-hero-signup`), and `Rest` forwards unmatched attributes to the rendered root element.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Static dot-grid field**: The `DrawingSurface` dot grid is drawn without idle animation timers, keeping CPU and GPU usage at zero while idle.
- **Instant in-place confirmation**: Submitting a valid email swaps the form directly to the success banner and increments the waitlist counter cleanly.

## Accessibility and keyboard

- **Live announcement**: `BlockAnnouncer` notifies assistive technology with `"Waitlist spot reserved for {email}"` when the user joins.
- **Input semantics**: Uses Arc's `Input` with `InputType = "email"` and explicit inline error text accompanied by an alert icon (`ArcIcons.CircleAlert`).
- **Decorative dot grid**: Marked `pointer-events-none` so pointer and touch hits pass cleanly to the form and buttons.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the email `Input` and `"Join waitlist"` (or `"Add another"` once confirmed). |
| `Enter` / `Space` | Activates the focused `"Join waitlist"` or `"Add another"` button. |

## API reference

Public properties on `HeroSignup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Eyebrow` | `string` | `"EARLY ACCESS · FALL 2026"` | Small uppercase text displayed inside the top accent `Badge`. |
| `Headline` | `string` | `"Build native-speed apps with web-grade velocity"` | Primary display headline centered above the signup form. |
| `Subheadline` | `string` | `"Join engineering leaders getting first access to the AwA.Arc desktop & web component suite."` | Secondary descriptive copy displayed beneath `Headline`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Hero section](/arc/hero-section): SaaS hero with switchable Live Dashboard, Workflow Router, and Editorial Mesh stages.
- [Aurora hero](/arc/hero-aurora): Full-screen aurora mesh hero with an interactive glass triage inbox.
- [Newsletter signup](/arc/newsletter-signup): Editorial email signup framed by a 3-card stack of past issues.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Heroes/HeroSignup.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
