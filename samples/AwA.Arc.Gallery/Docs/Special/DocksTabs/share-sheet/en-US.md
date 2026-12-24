---
title: "Share sheet"
summary: "In-place sharing surface: the Share pill stretches into a 384 px panel to copy a link, choose access levels, post to channels, or pick people with flying avatars, then folds into a 304 px confirmation with Undo and Done—or rises as a draggable bottom sheet on narrow phones."
---

<Demo name="ShareSheet" />

## When to use

`ShareSheet` is a compact Share trigger for a page header or toolbar that stretches into a complete sharing panel inside the same morphing surface. Rather than opening an unrelated modal window, the pill expands into a `384 px` card showing `Title`, a scheme-stripped copyable `Link` row with `Copied` / `Retry` feedback, an inline `AccessLevels` accordion, async `Channels` pills, deterministic OKLCH-seeded `People` avatars that fly into recipient chips when picked, and a rolling-count Send button that shrinks into a `304 px` confirmation card with `Undo` and `Done`. On viewports `<= 520 px` (`SheetOnPhones`), the panel transforms into a draggable bottom sheet over a dimmed scrim.

- **Collaborative documents, boards, and designs**: place the Share pill directly in the item's header bar.
- **Combined link + people sharing**: copy the URL, adjust link access permissions, and notify colleagues from one card.
- **Multi-channel posting**: email, team chat, or feed buttons that each report async spinning progress and completion state.

## When not to use

- **Link copying alone**: place a [Copy button](/arc/copy-button) beside the URL instead of a full sharing sheet.
- **Granular per-user permission matrices or directory search**: use [Share access](/arc/share-access) inside a [Dialog](/arc/dialog).
- **Simple list of destinations without recipient picking**: a [Dropdown menu](/arc/dropdown-menu) or [Popover](/arc/popover) is lighter.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Surfaces controls once at startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<ShareSheet Title="Quarterly review"
            Link="https://example.com/doc/quarterly-review"
            Access="team"
            Align="ShareSheetAlign.End"
            AccessLevels="@(new ShareSheetAccess[]
            {
                new() { Value = "private", Label = "Private", Description = "Only the people you add", Glyph = ArcIcons.Lock },
                new() { Value = "team", Label = "Your team", Description = "Everyone on the team can comment", Glyph = ArcIcons.Users }
            })"
            Channels="@(new ShareSheetChannel[]
            {
                new() { Id = "email", Label = "Email", DoneLabel = "Sent", Glyph = ArcIcons.Mail },
                new() { Id = "chat", Label = "Chat", DoneLabel = "Posted", Glyph = ArcIcons.MessageCircle }
            })"
            People="@(new ShareSheetPerson[]
            {
                new() { Id = "ada", Name = "Ada Moreno", Role = "Design" },
                new() { Id = "ravi", Name = "Ravi Kapoor", Role = "Product" }
            })" />
```

### C#

```csharp
using AwA.Arc.Special;

var sheet = new ShareSheet
{
    Title = "Q4 Design System",
    Link = "https://arc.design/s/q4-system",
    Align = ShareSheetAlign.Start,
    SendHandler = async (submission, ct) =>
    {
        await ShareWithRecipientsAsync(submission.People, submission.Access?.Value, ct);
    },
    ChannelHandler = async (channel, ct) =>
    {
        await PostToChannelAsync(channel.Id, ct);
    },
    OnSent = submission => Console.WriteLine($"Shared with {submission.People.Count} people"),
    OnSendUndone = _ => Console.WriteLine("Share undone"),
};
```

### Async handlers, alignment, and optional sections

- **Async send & channel posting**: `SendHandler` receives `ShareSheetSubmission` (`People`, `Access`) and a `CancellationToken`. While running, the Send button spins; if it throws, an error message displays and the panel stays open with picked recipients intact; on completion, `OnSent` fires and the panel folds into the confirmation card (`Sent`) with `Undo` (`OnSendUndone`) and `Done`. `ChannelHandler` similarly spins each channel pill and swaps `Label` for `DoneLabel` for two seconds on success.
- **Clipboard & optional rows**: omitting `Link`, or passing an empty list (`[]`) for `AccessLevels`, `Channels`, or `People`, omits the corresponding row (`null` uses built-in sample defaults). `ClipboardCopyHandler` overrides clipboard writes and can return `false` to show `CopyRetry` (`"Retry"`).
- **Anchor alignment & imperative control**: `Align` anchors the floating panel to the button's `Start`, `End`, or `Center` (clamped inside the viewport). Use `IsOpen` + `OnOpenChanged` for controlled state, or `Open()`, `Close()`, `Pick(person)`, `Unpick(person)`, `TogglePerson(person)`, `ChooseAccess(access)`, and `SetAccessListOpen(bool)` imperatively.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Button (`Button`), sharing panel (`Panel`), and confirmation card (`Sent`) share one persistent surface on `DrawingSurface` with zero per-frame DOM rebuilds: width, height, corner radius, and fill spring between faces while content crossfades with brief blur (`Scale` between Button and Panel, sideways `32 px` slide between Panel and Sent).
- Picking a person launches an avatar clone flying above the stage into the newly formed recipient chip, while removing a chip slides trailing chips smoothly into place.
- The Send button rolls digit counts as people are added or removed, and clicking Send with zero recipients triggers a stiff horizontal shake on the recipients row.
- Honors `ArcThemeManager.MotionLevel` (or per-instance `MotionLevel`): **Full** enables surface springs, avatar flights, rolling digits, empty shakes, and draggable bottom-sheet physics; **Reduced** crossfades faces and chips without flights or shakes; **Off** snaps immediately.

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Open, confirm, fold | Size spring, blur & scale crossfade | Size jumps, faces fade | Instant |
| Panel ↔ Confirmation | Sideways `32 px` blur slide | Opacity crossfade | Instant |
| Pick a person | Avatar flies to recipient chip | Chip fades in | Chip appears |
| Send count | Rolling digits | Swaps | Swaps |
| Empty Send | Stiff horizontal shake | Nothing moves | Nothing moves |
| Phone bottom sheet | Slides up & tracks drag velocity | Fades in | Appears immediately |

## Accessibility and keyboard

- The Share trigger exposes `aria-expanded` and `aria-label`; focus moves to Copy (or the first control) on open, to Done after sending, and back to the trigger on close.
- The access-level accordion exposes `role="listbox"` / `role="option"` with `aria-selected` and roving focus; person buttons expose full names (`DisplayName`) and `aria-pressed`; recipient remove buttons announce who is removed.
- Every action (link copied, copy failed, person added/removed, channel result, send failed, undo) announces politely via `aria-live="polite"`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` / `Space` | Opens the panel from the Share button, or activates the focused control inside the sheet. |
| `Tab` / `Shift+Tab` | Moves through Close, Copy, the access accordion, channels, people, recipient chips, and Send (or Undo / Done). |
| `ArrowUp` / `ArrowDown` / `ArrowLeft` / `ArrowRight` | Steps through options when the access-level list is open (wrapping at ends). |
| `Home` / `End` | Jumps to the first or last option in the open access list. |
| `Escape` | Closes the open access list first, or collapses the panel/sheet back to the Share button. |

## Responsive behavior

- Floating widths cap at `384 px` for the panel and `304 px` for confirmation (clamped to `viewportWidth - 32 px`).
- On viewports `<= 520 px` when `SheetOnPhones="true"` (default), the surface becomes a fixed bottom sheet (`8 px` margins) over a dimmed scrim; dragging the grabber down past `120 px` or flicking downward dismisses it, while shorter drags spring back.

## API reference

Public properties, callbacks, and methods on `ShareSheet`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Q4 Design System"` | Item name displayed in the panel heading via `Labels.Title`. |
| `Link` | `string?` | `"https://arc.design/s/q4-system"` | URL shown in the copyable link row; null or empty hides the row. |
| `Label` | `string` | `"Share"` | Text label on the trigger pill button. |
| `Glyph` | `SvgDocument?` | `ArcIcons.Share` | Optional 24 × 24 stroked glyph before `Label`; null shows text only. |
| `Access` | `string?` | `null` | Selected `ShareSheetAccess.Value`; null or unknown falls back to the first access level. |
| `Align` | `ShareSheetAlign` | `ShareSheetAlign.Start` | Anchor corner for the floating panel relative to the trigger button. |
| `SheetOnPhones` | `bool` | `true` | Renders as a draggable bottom sheet with dimmed scrim on viewports `<= 520 px`. |
| `IsOpen` | `bool?` | `null` | Optional controlled open state. |
| `CloseOnOutsideClick` | `bool` | `true` | Whether clicking outside the floating panel collapses it back to the button. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `People` | `IReadOnlyList<ShareSheetPerson>?` | `null` | Suggested recipients; `null` uses 5 sample people, `[]` hides the section. |
| `AccessLevels` | `IReadOnlyList<ShareSheetAccess>?` | `null` | Link permission options; `null` uses 3 defaults, `[]` hides the access row. |
| `Channels` | `IReadOnlyList<ShareSheetChannel>?` | `null` | Channel pill buttons; `null` uses 3 defaults, `[]` hides the channels row. |
| `Labels` | `ShareSheetLabels` | `ArcLocalization` | Customizable UI strings and screen-reader announcement templates. |
| `SendHandler` | `Func<ShareSheetSubmission, CancellationToken, Task>?` | `null` | Optional async handler awaited on Send; throwing displays `Labels.SendFailed`. |
| `ChannelHandler` | `Func<ShareSheetChannel, CancellationToken, Task>?` | `null` | Optional async handler awaited on channel click; throwing displays `Labels.ChannelFailed`. |
| `ClipboardCopyHandler` | `Func<string, Task<bool>>?` | `null` | Optional clipboard handler override (returning `false` shows `Labels.CopyRetry`). |
| `OnAccessChanged` | `Action<string?>?` | `null` | Raised when the user chooses a different access level. |
| `OnOpenChanged` | `Action<bool>?` | `null` | Raised when the panel opens or closes. |
| `OnLinkCopied` | `Action<string, ShareSheetAccess?>?` | `null` | Raised after Copy places the link on the clipboard. |
| `OnChannelShared` | `Action<ShareSheetChannel>?` | `null` | Raised after a channel finishes posting successfully. |
| `OnSent` | `Action<ShareSheetSubmission>?` | `null` | Raised after Send succeeds. |
| `OnSendUndone` | `Action<ShareSheetSubmission>?` | `null` | Raised when Undo on the confirmation card reverts the last send. |
| `OnReady` | `Action<ShareSheet>?` | `null` | Optional callback delivering the component instance on mount. |
| `IsCurrentlyOpen` | `bool` | `—` | Read-only flag indicating whether the panel or confirmation face is open. |
| `CurrentFace` | `ShareSheetFaceKind` | `—` | Read-only active face (`Button`, `Panel`, or `Sent`). |
| `IsSending` | `bool` | `—` | Read-only flag indicating whether `SendHandler` is running. |
| `IsBottomSheetMode` | `bool` | `—` | Read-only flag indicating whether bottom-sheet presentation is active. |
| `SelectedPeople` | `IReadOnlyList<ShareSheetPerson>` | `—` | Read-only list of picked recipients in selection order. |
| `ChosenAccess` | `ShareSheetAccess?` | `—` | Read-only currently effective access level. |
| `LastAnnouncement` | `string` | `—` | Read-only latest polite live-region announcement. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ShareSheetPerson` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | Stable person identifier (also seeds deterministic OKLCH avatar gradients). |
| `Name` | `string` | `""` | Full display name shown in tooltips and `aria-label`. |
| `Role` | `string?` | `null` | Optional role subtitle shown beneath the person's name. |
| `AccentColor` | `Color?` | `null` | Optional override tint for the generated avatar gradient. |
| `Avatar` | `Bitmap?` | `null` | Optional avatar bitmap; draws a seeded 3-color OKLCH gradient when null. |
| `Tag` | `object?` | `null` | Arbitrary application payload attached to the person. |
| `ShortName` | `string` | `—` | First word of `Name`, displayed under avatars and inside recipient chips. |
| `DisplayName` | `string` | `—` | Full `Name`, falling back to `Id` when blank. |
| `Initials` | `string` | `—` | One- or two-letter initials derived from `Name`. |

### `ShareSheetAccess` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `""` | Option value matched against `ShareSheet.Access`. |
| `Label` | `string` | `""` | Option display title in the accordion and row summary. |
| `Description` | `string?` | `null` | Explanatory permission summary shown beneath `Label`. |
| `Glyph` | `SvgDocument?` | `null` | Optional 24 × 24 icon representing the access tier. |

### `ShareSheetChannel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | Channel identifier passed to `ChannelHandler` and `OnChannelShared`. |
| `Label` | `string` | `""` | Resting button label on the channel pill. |
| `DoneLabel` | `string` | `"Done"` | Temporary label shown for two seconds after posting succeeds. |
| `Glyph` | `SvgDocument?` | `null` | Optional 24 × 24 vector icon on the channel pill. |

### `ShareSheetSubmission` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `People` | `IReadOnlyList<ShareSheetPerson>` | `—` | Recipients selected when Send was triggered. |
| `Access` | `ShareSheetAccess?` | `—` | Effective access level at the time of submission. |

### `ShareSheetLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `Func<string, string>` | `"Share “{0}”"` | Formatter for the sheet heading from `ShareSheet.Title`. |
| `Close` | `string` | `"Close"` | Accessible label for the close button. |
| `Copy` | `string` | `"Copy"` | Idle label on the link copy pill button. |
| `Copied` | `string` | `"Copied"` | Confirmation label shown after copying succeeds. |
| `CopyRetry` | `string` | `"Retry"` | Label shown when clipboard write fails or returns `false`. |
| `CopyLink` | `string` | `"Copy link"` | Accessible description for the link copy button. |
| `AccessList` | `string` | `"Link access"` | Accessible name of the access-level listbox. |
| `Channels` | `string` | `"Post to"` | Section label above the channel pill buttons. |
| `ChannelFailed` | `string` | `"Failed"` | Temporary label shown when `ChannelHandler` throws. |
| `Recipients` | `string` | `"Recipients"` | Accessible name of the picked recipients chip row. |
| `RecipientsHint` | `string` | `"Tap a person to add them"` | Placeholder hint shown before any person is picked. |
| `People` | `string` | `"Suggested people"` | Section heading above the quick-pick avatars. |
| `Remove` | `Func<string, string>` | `"Remove {0}"` | Accessible label template for recipient chip remove buttons. |
| `Send` | `string` | `"Send"` | Send button label when zero recipients are selected. |
| `SendTo` | `Func<int, string>` | `"Send to {0} people"` | Send button template when one or more recipients are selected. |
| `Sending` | `string` | `"Sending"` | Label shown beside the spinner while `SendHandler` runs. |
| `SendFailed` | `string` | `"Not sent. Check the connection and try again."` | Error text shown when `SendHandler` throws. |
| `SentTitle` | `Func<IReadOnlyList<ShareSheetPerson>, string>` | `"Shared with ..."` | Confirmation heading formatter from picked recipients. |
| `SentDetail` | `Func<ShareSheetAccess?, string>` | `"{Label} · {Description}"` | Confirmation subtitle formatter from chosen access level. |
| `Undo` | `string` | `"Undo"` | Label on the confirmation card's undo button. |
| `Done` | `string` | `"Done"` | Label on the confirmation card's done button. |
| `LinkCopiedAnnouncement` | `string` | `"Link copied to the clipboard"` | Live-region announcement after link copy succeeds. |
| `CopyFailedAnnouncement` | `string` | `"The link could not be copied"` | Live-region announcement when link copy fails. |
| `AddedAnnouncement` | `Func<string, string>` | `"Added {0}"` | Live-region announcement when a person is picked. |
| `RemovedAnnouncement` | `Func<string, string>` | `"Removed {0}"` | Live-region announcement when a person is removed. |
| `NobodyAnnouncement` | `string` | `"Add at least one person first"` | Live-region announcement when Send is pressed with no recipients. |
| `ChannelAnnouncement` | `Func<string, string, string>` | `"{0}: {1}"` | Live-region announcement for channel post outcomes. |
| `UndoneAnnouncement` | `string` | `"Share taken back; nothing went out"` | Live-region announcement after pressing Undo. |

### `ShareSheetAlign` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `End` | `0` | Anchored to the button's top-end corner; grows toward start and downward. |
| `Start` | `1` | Anchored to the button's top-start corner; grows toward end and downward. |
| `Center` | `2` | Centered on the trigger button; expands and folds symmetrically. |

### `ShareSheetFaceKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Button` | `0` | Compact Share trigger pill button. |
| `Panel` | `1` | Expanded sharing panel with link, access, channels, recipients, and send. |
| `Sent` | `2` | Post-send confirmation card with overlapping avatars, Undo, and Done. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full morph springs, flying avatars, rolling counts, shakes, and sheet physics. |
| `Reduced` | `1` | Reduced motion: quick opacity fades without flights, shakes, or spring travel. |
| `Off` | `2` | Snaps immediately between faces and states without animation. |

## Related

- [Share access](/arc/share-access): Full member-and-role management block for granular access control.
- [Copy button](/arc/copy-button): Lightweight inline button when copying a URL is the only task.
- [Action morph](/arc/action-morph): Corner trigger morphing into a menu and inline composer.
- [Bottom sheet](/arc/bottom-sheet): Dedicated mobile bottom-sheet container.

## Source

- `src/AwA.Arc.Special.Surfaces/DocksTabs/ShareSheet.cs`
- NuGet package: `AwAUI.Arc.Special`
