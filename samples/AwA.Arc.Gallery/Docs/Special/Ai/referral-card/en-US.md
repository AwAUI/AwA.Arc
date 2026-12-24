---
title: "Referral card"
summary: "A give-and-get referral program card where users copy or share an invite link, batch-invite friends via email chips, and watch referrals progress from Invited to Signed up to Earned as credits roll up and a milestone unlocks."
---

<Demo name="Interactive Playground" />

## When to use

`ReferralCard` packages an entire give-and-get referral loop into one self-contained card. A reward ask sits at the top (`"Give $20, get $20"`), the shareable `InviteLink` displays a muted domain and highlighted code with Copy → Check and three share channels, and a fixed-height email chip composer validates addresses as you type or paste. Below, tabular rolling counters summarize `Invited`, `Signed up`, and `Earned`, a segmented milestone bar tracks progress toward a bonus reward, and the referral list updates rows in place as friends convert.

- **Account settings, billing, or onboarding checklists**: give every workspace member an immediate link and email invite box.
- **Reward and milestone tracking**: show earned credits alongside progress toward an upcoming tier unlock.

## When not to use

- **Workspace member invitations with roles and permissions**: use [Team members](/arc/team-members).
- **Multi-column affiliate ledgers or payout tables**: use [Table](/arc/table).
- **A single share URL with no funnel tracking**: pair an [Input](/arc/input) with a [Copy button](/arc/copy-button).

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and growth controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Pass backend referrals in `Referrals` (newest first) and wire `InviteHandler` to send batched email addresses; returning completes the send while throwing surfaces the error message inline with staged chips intact. Leave both `Referrals` and `Simulation` `null` to render an empty program state (`0` counts, `"No invites yet"`, and `"Invite friends"` when `Reward` is `0`).

```xml
@using AwA.Arc.Special.Ai

<ReferralCard InviteLink="@($"https://arc.app/r/{_referralCode}")"
              Reward="20"
              Currency="USD"
              Referrals="@_referrals"
              Milestone="@(new ReferralMilestone(5, "3 months free Pro", "Applied automatically to your next invoice"))"
              InviteHandler="@SendInvitesAsync"
              OnShareRequested="@HandleShareRequested"
              OnMilestoneReached="@(m => TrackMilestone(m.Reward))" />
```

```csharp
var card = new ReferralCard
{
    Link = $"https://app.example.com/r/{me.Code}",
    Reward = 20,
    Currency = "USD",
    Referrals = referrals, // newest first
    Milestone = new ReferralMilestone(5, "3 months free", "Applied to your next invoice"),
    ShareMessage = "Join me and we both get $20 in credit.",
    PostShareUrlFormat = "https://social.example/share?url={url}&text={text}",
    InviteHandler = async (emails, ct) =>
    {
        using var resp = await http.PostAsJsonAsync("/api/referrals/invite", emails, ct);
        if (!resp.IsSuccessStatusCode)
        {
            throw new InvalidOperationException("Could not send the invites. Nothing was sent.");
        }
    },
    OnShareRequested = e =>
    {
        OpenExternalUrl(e.Url);
        e.Handled = true;
    },
    OnMilestoneReached = m => analytics.Track("referral_milestone_unlocked", m.Goal),
};
```

### Anatomy

1. **Header ask**: 40 × 40 Accent-subtle gift badge, heading generated from `Reward` and `Currency` (`"Give $20, get $20"`), and subtitle.
2. **Invite link & share row**: muted domain + foreground code, Copy → Check morph button, and `Post`, `Network`, and `Email` share buttons (built via `ReferralCard.BuildShareUrl`).
3. **Email chip composer**: fixed-height horizontally scrolling chip input (Enter, comma, space, Tab, or paste turns addresses into chips; invalid addresses mark with an alert icon and block Send until fixed or removed), `Send` button, and inline hint/error line.
4. **Funnel metrics**: `Invited`, `Signed up`, and `Earned` counters rolling smoothly in tabular numerals.
5. **Milestone bar**: up to 12 segmented progress pills filling from the left and turning Success color when unlocked.
6. **Referral list**: fixed-height list showing avatar/initials, address, date, and stage icon + word (`Invited`, `Signed up`, `Earned`).

### Live Simulation Beats

Pass `ReferralCardSimulation.CreateDefault(includeBeats: true)` (while `Referrals` is `null`) to watch invited friends convert to `SignedUp` and `Earned` in place while funnel numbers roll up and the segmented milestone bar fills smoothly.

<Demo name="Live Simulation Beats" />

### Async InviteHandler with Failure Recovery

When `InviteHandler` is wired, `Send` renders a rotating spinner while awaiting; if the request throws, staged email chips remain intact alongside an inline danger alert so the user can edit or retry without re-typing addresses.

<Demo name="Async InviteHandler with Failure Recovery" />

### Sharing, localization, and design tokens

Each share button raises `OnShareRequested` with a ready `Url` (constructed with `PostShareUrlFormat`, `NetworkShareUrlFormat`, or a `mailto:` URI using `EmailSubject` and `ShareMessage`). Set `e.Handled = true` after launching; otherwise the card announces a simulated share. Replace `Labels` with a `ReferralCardLabels` instance to localize every heading, button, hint, and stage formatter.

`ReferralCard` honors `Class` and `Rest`, drawing its retained layers against `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, and `--arc-surface`.

## Motion

`ReferralCard` renders its counters, chip strip, milestone segments, and referral rows on retained `DrawingSurface` layers driven by a single `UIClock` loop with zero per-frame DOM rebuilds:

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Funnel numbers (`Invited`, `Signed up`, `Earned`) | 600 ms roll in tabular digits | Instant snap | Instant snap |
| Stage labels, milestone caption, share icons, and hint | Crossfade (100 ms out / 160 ms in + 2 px rise) | Short crossfade, no rise | Instant snap |
| Milestone segments | 240 ms left-to-right fill; shifts to Success when unlocked | Same fill | Instant snap |
| New referral row entrance | 0.24 s bounce-free height spring + 160 ms fade inside fixed-height list | Instant snap | Instant snap |
| Simulation beats | Plays once on mount | Plays at 2× speed | Plays at 2× speed |

## Accessibility and keyboard

- **Polite live announcements**: status updates announce link copies, share actions (adding `"Simulated, nothing was posted"` when unhandled), validation hints, sends, and unlocked milestones.
- **Validation & focus preservation**: invalid email chips include the error in their accessible name and turn the field ring Danger alongside an alert icon; during `Send`, the email input becomes read-only rather than disabled so focus stays put.
- **Non-color cues**: every referral stage pairs an icon with text, and the milestone bar exposes progress semantics (`"4 of 5 paid referrals"`).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Moves through Copy, the three share buttons, the email chip input, `Send`, and per-chip remove buttons. |
| `Enter` / `,` / `Space` / `Tab` | Converts a typed email address inside the input into a chip; `Enter` in an empty field submits staged chips. |
| `Backspace` | Inside an empty email input, removes the last staged chip. |
| `Cmd/Ctrl + V` | Pastes comma-, space-, or newline-separated addresses into multiple chips at once. |

## API reference

Public properties and callbacks on `ReferralCard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Currency` | `string` | `"USD"` | ISO 4217 currency code used to format `Reward` and earned totals. |
| `Description` | `string?` | `null` | Subtitle under the heading; `null` computes copy from `Reward` and `Labels`. |
| `EmailSubject` | `string?` | `null` | Optional email subject line when sharing via `ReferralShareChannel.Email`. |
| `InviteLink` | `string` | `"https://arc.app/r/maya-84k2"` | Shareable invite URL (domain renders muted; code renders in full foreground). |
| `Labels` | `ReferralCardLabels` | `Default` | Complete localization table for visible copy, hints, errors, and polite announcements. |
| `Link` | `string` | `"https://arc.app/r/maya-84k2"` | Alias for `InviteLink`. |
| `MaxInvites` | `int` | `10` | Maximum email chips allowed in a single invite batch. |
| `Milestone` | `ReferralMilestone?` | `null` | Bonus milestone unlocked after reaching a target count of earned referrals. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance `Full` / `Reduced` / `Off` motion compliance override. |
| `NetworkShareUrlFormat` | `string?` | `null` | URL template for `Network` supporting `{url}` and `{text}`. |
| `PostShareUrlFormat` | `string?` | `null` | URL template for `Post` supporting `{url}` and `{text}`. |
| `Reward` | `int` | `20` | Credit each side earns in whole currency units (`20` → `"$20"`); `0` omits reward amounts. |
| `ShareMessage` | `string?` | `null` | Optional message accompanying `InviteLink` across share channels. |
| `ShowMilestone` | `bool` | `true` | Shows or hides the segmented milestone bar section. |
| `Simulate` | `bool?` | `null` | Plays simulation beats and advances simulated sends through stages (`null` defaults to `true` when using `Simulation`). |
| `Simulation` | `ReferralCardSimulation?` | `CreateDefault()` | Simulation program shown while `Referrals` is `null`; set explicitly to `null` for an empty card. |
| `Title` | `string?` | `null` | Heading text; `null` computes copy from `Reward` and `Labels` (`"Give $20, get $20"`). |
| `Referrals` | `IReadOnlyList<ReferralEntry>?` | `null` | Explicit list of referrals (newest first) driving funnel counts, milestone, and list. |
| `InviteHandler` | `Func<IReadOnlyList<string>, CancellationToken, Task>?` | `null` | Async send callback with spinner state, unmount cancellation, and inline error recovery. |
| `OnCopyLink` | `Action<string>?` | `null` | Invoked with `InviteLink` when the user copies the invite link. |
| `OnInvite` | `Action<string>?` | `null` | Invoked for each email address sent via the invite composer. |
| `OnInvitesSent` | `Action<ReferralInvitesEventArgs>?` | `null` | Raised after an invite batch is sent or simulated. |
| `OnMilestoneReached` | `Action<ReferralMilestone>?` | `null` | Invoked once when earned referrals reach the milestone goal. |
| `OnReady` | `Action<ReferralCard>?` | `null` | Invoked once mounted with this component instance. |
| `OnShare` | `Action<ReferralShareChannel, string>?` | `null` | Invoked with channel and link when a share button is clicked. |
| `OnShareRequested` | `Action<ReferralShareEventArgs>?` | `null` | Raised when a share button is clicked with a ready URL; set `Handled = true` after opening. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full rolling counters, milestone segment fills, height springs, and crossfades. |
| `Reduced` | `1` | Reduced motion: short crossfades without rolling counters or vertical row springs. |
| `Off` | `2` | Motion disabled: counters, segments, and new rows snap immediately. |

### `ReferralCardLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `Func<string, string>` | `—` | Formatter for the card heading from formatted `Reward` (`"Give $20, get $20"`). |
| `Description` | `Func<string, string>` | `—` | Formatter for the header subtitle from formatted `Reward`. |
| `TitleWithoutReward` | `string` | `—` | Fallback heading when `Reward` is `0` (`"Invite friends"`). |
| `DescriptionWithoutReward` | `string` | `—` | Fallback subtitle when `Reward` is `0`. |
| `LinkLabel` | `string` | `—` | Accessible label for the invite link field. |
| `Copy` | `string` | `—` | Label of the invite link Copy button. |
| `Copied` | `string` | `—` | Label shown during the Copy → Check confirmation morph. |
| `CopyLink` | `string` | `—` | Tooltip and accessible name for copying the invite link. |
| `LinkCopied` | `string` | `—` | Polite live announcement after copying the invite link. |
| `SharePost` | `string` | `—` | Accessible name for the Post share button. |
| `ShareNetwork` | `string` | `—` | Accessible name for the Network share button. |
| `ShareEmail` | `string` | `—` | Accessible name for the Email share button. |
| `Shared` | `Func<string, string>` | `—` | Live announcement after triggering a share channel. |
| `ShareSimulated` | `string` | `—` | Notice appended when a share was simulated (`OnShareRequested` left unhandled). |
| `EmailLabel` | `string` | `—` | Accessible label for the email chip composer. |
| `EmailPlaceholder` | `string` | `—` | Placeholder text inside the empty email composer. |
| `Send` | `string` | `—` | Send invites button label. |
| `RemoveChip` | `Func<string, string>` | `—` | Accessible name formatter for a chip's remove button. |
| `NotValid` | `string` | `—` | Validation badge/announcement for a malformed email chip. |
| `HintIdle` | `string` | `—` | Default helper hint under the email composer. |

### `ReferralCardSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Referrals` | `IReadOnlyList<ReferralEntry>` | `—` | Starting referral list (newest first) displayed before beats play. |
| `Beats` | `IReadOnlyList<ReferralCardSimulationBeat>` | `—` | Ordered timed beats advancing referrals through stages. |

### `ReferralCardSimulationBeat` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Delay` | `TimeSpan` | `—` | Delay before this beat executes at `Full` motion (halved under `Reduced`). |
| `Id` | `string` | `—` | Target `ReferralEntry.Id` to advance. |
| `Stage` | `ReferralStage` | `—` | New stage applied by this beat. |
| `Name` | `string?` | `—` | Optional display name assigned if the target referral lacked one. |

### `ReferralEntry` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable key preserving row identity across `Referrals` updates. |
| `Email` | `string` | `—` | Invited friend's email address. |
| `Stage` | `ReferralStage` | `—` | Current funnel stage (`Invited`, `SignedUp`, `Earned`). |
| `Name` | `string?` | `—` | Optional friend display name shown beside or above the email. |
| `InvitedLabel` | `string?` | `—` | Preformatted invite date text overriding `InvitedAt`. |
| `InvitedAt` | `DateTimeOffset?` | `—` | Timestamp formatted via `Labels.Date` when `InvitedLabel` is `null`. |

### `ReferralInvitesEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Emails` | `IReadOnlyList<string>` | `—` | Ordered list of email addresses sent in the batch. |
| `IsSimulated` | `bool` | `—` | True when no `InviteHandler` was supplied and the send was simulated. |

### `ReferralMilestone` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Goal` | `int` | `—` | Number of `Earned` referrals required to unlock the bonus. |
| `Reward` | `string` | `—` | Headline reward label (such as `"3 months free Pro"`). |
| `Detail` | `string?` | `—` | Fine-print detail line beneath the milestone bar. |

### `ReferralShareChannel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Post` | `0` | Public social post channel (uses `PostShareUrlFormat`). |
| `Network` | `1` | Professional network or group share (uses `NetworkShareUrlFormat`). |
| `Email` | `2` | Native mail client share (`mailto:` URI with `EmailSubject` and `ShareMessage`). |

### `ReferralShareEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Channel` | `ReferralShareChannel` | `—` | Share channel button activated by the user. |
| `Url` | `string` | `—` | Formatted share URL built by `ReferralCard.BuildShareUrl`. |
| `Link` | `string` | `—` | Full `InviteLink` value. |
| `Message` | `string?` | `—` | Optional `ShareMessage` accompanying the link. |
| `Handled` | `bool` | `—` | Set `true` in `OnShareRequested` once your app opens `Url` to suppress the simulated announcement. |

### `ReferralStage` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Invited` | `0` | Invite sent; friend has not yet created an account. |
| `SignedUp` | `1` | Friend signed up but has not completed a paid conversion. |
| `Earned` | `2` | Friend subscribed and both sides earned the referral reward. |

## Related

- [Team members](/arc/team-members): Role-based workspace member management and seat invitations.
- [Copy button](/arc/copy-button): Standalone clipboard button with confirmation state.
- [Tag input](/arc/tag-input): Free-form chip input for tags outside email invites.
- [Avatar](/arc/avatar): Circular user portrait or initials badge.
- [Social proof toast](/arc/social-proof-toast): Live conversion notification deck for landing and pricing pages.

## Source

- `src/AwA.Arc.Special.Growth/Ai/ReferralCard.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
