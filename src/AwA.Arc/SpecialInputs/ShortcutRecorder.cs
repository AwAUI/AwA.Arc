using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Arc styled keycap badge (&lt;kbd&gt;) for displaying keyboard shortcuts.</summary>
public sealed partial class Kbd : Component
{
    private const string BaseClass =
        "pointer-events-none inline-flex h-5 min-w-5 items-center justify-center rounded-[6px] " +
        "border border-border bg-surface-muted px-1.5 font-mono text-[11px] font-medium text-secondary shadow-resting select-none";

    public string? Text { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var node = new KbdElement();
        if (!string.IsNullOrEmpty(Text))
        {
            node.Children.Add(Text);
        }
        if (Children is not null)
        {
            node.Children.AddRange(Children);
        }
        return ArcParts.Style(node, "arc-kbd", BaseClass, Class, Rest);
    }

    private sealed class KbdElement : ElementNode
    {
        protected override Element CreateElement() => new Element("kbd");
    }
}

/// <summary>
/// Arc shortcut recorder (1:1 port of official <c>TKCode.Arc/SpecialInputs/ShortcutRecorder</c>):
/// interactive click-to-record pill with platform-aware keycaps (macOS <c>⌃ ⌥ ⇧ ⌘</c> vs Windows/Linux
/// <c>Ctrl+Alt+Shift+Win</c>), live held-modifier preview keycaps lighting up while building a chord,
/// pulsing recording indicator dot, <c>Escape</c> cancel, <c>Backspace</c>/<c>Delete</c> clear,
/// <c>Tab</c> exit, reserved/binding conflict validation with refusal shake &amp; inline "Use anyway" / "Cancel"
/// actions, Reset-to-default action, Light/Dark OKLCH palette, and <c>Full</c>/<c>Reduced</c>/<c>Off</c> motion compliance.
/// <para>
/// All animations (recording dot pulse, refusal shake spring, staggered 35ms keycap pop-in) run imperatively via
/// <see cref="Element.SetStyleOverride"/> with <b>zero per-frame DOM rebuilds</b> and zero idle timers when not recording,
/// settled, or unmounted.
/// </para>
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Animation timers and controllers are disposed in Component.OnUnmount.")]
public sealed partial class ShortcutRecorder : Component
{
    private sealed record PendingConflict(KeyGesture Gesture, ShortcutBinding Binding, bool Reserved);

    private const string RecordingAnnouncement = "Recording. Press the new shortcut, or Escape to cancel.";
    private const string CanceledAnnouncement = "Recording canceled";
    private const string ClearedAnnouncement = "Shortcut cleared";
    private const string KeptAnnouncement = "Kept the previous shortcut";

    private readonly State<KeyGesture?> _uncontrolled = new((KeyGesture?)null);
    private readonly State<bool> _recording = new(false);
    private readonly State<KeyModifiers> _liveModifiers = new(KeyModifiers.None);
    private readonly State<PendingConflict?> _pending = new((PendingConflict?)null);
    private readonly State<string?> _nudge = new((string?)null);
    private readonly State<bool> _settled = new(false);
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _frameRef = new();
    private readonly Ref<Element> _recorderRef = new();
    private readonly Ref<Element> _dotRef = new();
    private readonly ShortcutRecorderAnimator _animator;

    private IDisposable? _settleTimer;
    private bool _uncontrolledInitialized;
    private bool _wasValueControlled;
    private bool _readyNotified;
    private int _domBuilds;
    private int _popTriggerCaps;
    private bool _popTriggerStagger;

    // Plain snapshot fields updated in Build (read by event handlers & inspection APIs without State writes)
    private KeyGesture? _lastGesture;
    private ShortcutPlatform _lastPlatform = ShortcutFormatter.CurrentPlatform;
    private ShortcutRecorderPalette _lastPalette = ShortcutRecorderTokens.ResolvePalette(ArcDesignTokens.Compute(ArcThemeState.Default));
    private ArcMotionLevel _lastMotion = ArcMotionLevel.Full;
    private IReadOnlyList<ShortcutKeyCap> _lastCaps = Array.Empty<ShortcutKeyCap>();
    private string? _lastMessageText;
    private string _lastAnnouncement = string.Empty;

    public ShortcutRecorder()
    {
        _animator = new ShortcutRecorderAnimator(_frameRef, _dotRef);
    }

    // ---- Backward-compatible string API --------------------------------------------------------

    /// <summary>Controlled shortcut string (e.g. <c>"Cmd+K"</c>, <c>"Ctrl+Shift+F"</c>).</summary>
    public string? Shortcut { get; set; }

    /// <summary>Initial shortcut string when uncontrolled.</summary>
    public string DefaultShortcut { get; set; } = "";

    /// <summary>Callback invoked with canonical shortcut string (empty when cleared).</summary>
    public Action<string>? ShortcutChanged { get; set; }

    /// <summary>Shown while there is no shortcut (default <c>"Record shortcut"</c>).</summary>
    public string? Placeholder { get; set; } = "Record shortcut";

    /// <summary>Disables interaction and recording.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    // ---- 1:1 TKCode.Arc typed API --------------------------------------------------------------

    /// <summary>Controlled typed shortcut gesture; null means none.</summary>
    public KeyGesture? Value { get; set; }

    /// <summary>Initial typed shortcut gesture when uncontrolled.</summary>
    public KeyGesture? DefaultValue { get; set; }

    /// <summary>Callback invoked when the recorded <see cref="KeyGesture"/> changes.</summary>
    public Action<KeyGesture?>? ValueChanged { get; set; }

    /// <summary>Rich change callback including old/new gesture, canonical string, and any <see cref="ShortcutBinding"/> replaced via "Use anyway".</summary>
    public Action<ShortcutRecorderValueChange>? OnValueChanged { get; set; }

    /// <summary>Default gesture restored by the Reset button.</summary>
    public KeyGesture? ResetValue { get; set; }

    /// <summary>Convenience string counterpart to <see cref="ResetValue"/> (e.g. <c>"mod+k"</c>).</summary>
    public string? ResetShortcut { get; set; }

    /// <summary>Shortcuts already in use (checked before the reserved list). Recording one asks before taking it.</summary>
    public IReadOnlyList<ShortcutBinding>? Bindings { get; set; }

    /// <summary>Warn about browser/system reserved combinations such as ⌘W / Ctrl+W, ⌘C, ⌘V (default true).</summary>
    public bool IsReservedWarningEnabled { get; set; } = true;

    /// <summary>Require ⌘, Ctrl, or ⌥ / Alt; function keys F1–F24 are always allowed (default true).</summary>
    public bool IsModifierRequired { get; set; } = true;

    /// <summary>Key cap conventions; null detects the host platform (<see cref="ShortcutFormatter.CurrentPlatform"/>).</summary>
    public ShortcutPlatform? Platform { get; set; }

    /// <summary>Shown while recording before a modifier key is held (default <c>"Press keys"</c>).</summary>
    public string RecordingPlaceholder { get; set; } = "Press keys";

    /// <summary>Helper message under the field while recording (default <c>"Esc to cancel, Backspace to clear"</c>).</summary>
    public string RecordingHint { get; set; } = "Esc to cancel, Backspace to clear";

    /// <summary>Conflict action text that takes the shortcut (default <c>"Use anyway"</c>).</summary>
    public string UseAnywayText { get; set; } = "Use anyway";

    /// <summary>Conflict action text that keeps the previous shortcut (default <c>"Cancel"</c>).</summary>
    public string CancelText { get; set; } = "Cancel";

    /// <summary>Accessible name of the clear button (default <c>"Clear shortcut"</c>).</summary>
    public string ClearText { get; set; } = "Clear shortcut";

    /// <summary>Optional field label (also prefixes the recorder's accessible name).</summary>
    public string? Label { get; set; }

    /// <summary>When false the label is only read by assistive technology (default true).</summary>
    public bool IsLabelVisible { get; set; } = true;

    /// <summary>Helper copy under the field, shown while no recording hint, nudge, or conflict is active.</summary>
    public string? Description { get; set; }

    /// <summary>Optional motion level override (defaults to <see cref="ArcThemeManager.Current"/> motion level).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Optional callback invoked once the component instance is mounted and ready.</summary>
    public Action<ShortcutRecorder>? OnReady { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Inspection & Imperative API -----------------------------------------------------------

    /// <summary>True while the recorder is listening for a key combination.</summary>
    public bool IsRecording => _recording.Peek() && !Disabled;

    /// <summary>The platform in effect (<see cref="Platform"/> or detected).</summary>
    public ShortcutPlatform EffectivePlatform => Platform ?? ShortcutFormatter.CurrentPlatform;

    /// <summary>Currently recorded gesture (null when cleared).</summary>
    public KeyGesture? CurrentGesture => _lastGesture;

    /// <summary>Currently recorded canonical shortcut string (empty when cleared).</summary>
    public string CurrentShortcut => ShortcutFormatter.FormatCanonical(_lastGesture, _lastPlatform);

    /// <summary>Platform-formatted display string (e.g. <c>"⌘⇧K"</c> or <c>"Ctrl+Shift+K"</c>).</summary>
    public string FormattedShortcut => _lastGesture is { } g ? ShortcutFormatter.Format(g, _lastPlatform).Text : string.Empty;

    /// <summary>Spoken accessibility string (e.g. <c>"Command Shift K"</c>).</summary>
    public string SpokenShortcut => _lastGesture is { } g ? ShortcutFormatter.Format(g, _lastPlatform).Spoken : string.Empty;

    /// <summary>Keycaps currently displayed (live held modifiers while recording, pending conflict gesture, or current value).</summary>
    public IReadOnlyList<ShortcutKeyCap> ActiveCaps => _lastCaps;

    /// <summary>Last live-region announcement text.</summary>
    public string LastAnnouncement => _lastAnnouncement;

    /// <summary>Current message text shown under the field (null when none).</summary>
    public string? MessageText => _lastMessageText;

    /// <summary>True while a conflict awaits "Use anyway" or "Cancel".</summary>
    public bool HasPendingConflict => _pending.Peek() is not null;

    /// <summary>True during the 700ms post-commit pressed hold.</summary>
    public bool IsSettled => _settled.Peek();

    /// <summary>True while the recording indicator dot is actively breathing.</summary>
    public bool IsBreathing => _animator.IsBreathing;

    /// <summary>True while a refusal shake spring is running.</summary>
    public bool IsShaking => _animator.IsShaking;

    /// <summary>Current resolved Light/Dark OKLCH palette.</summary>
    public ShortcutRecorderPalette Palette => _lastPalette;

    /// <summary>Performance and subtree telemetry snapshot.</summary>
    public ShortcutRecorderSubtreeStats SubtreeStats => new(
        ActiveKeyCaps: _lastCaps.Count,
        IsRecording: IsRecording,
        HasPendingConflict: HasPendingConflict,
        ActiveAnimationTimers: _animator.ActiveTimers + (_settleTimer is not null ? 1 : 0),
        ImperativeFrames: _animator.ImperativeFrames,
        DomBuilds: _domBuilds);

    /// <summary>Starts recording and focuses the recorder pill.</summary>
    public void StartRecording()
    {
        if (Disabled) return;
        _recorderRef.Current?.Focus();
        BeginRecording();
    }

    /// <summary>Stops recording without committing or announcing.</summary>
    public void StopRecording()
    {
        if (!_recording.Peek()) return;
        EndRecording();
    }

    /// <summary>Clears the recorded shortcut.</summary>
    public void Clear()
    {
        if (Disabled) return;
        EndRecording();
        Commit(null, null);
    }

    /// <summary>Restores <see cref="ResetValue"/> / <see cref="ResetShortcut"/>.</summary>
    public void Reset()
    {
        if (Disabled) return;
        EndRecording();
        Commit(ResolveResetGesture(_lastPlatform), null);
    }

    /// <summary>Accepts the pending conflicting or reserved shortcut ("Use anyway").</summary>
    public void ConfirmConflict()
    {
        if (Disabled || _pending.Peek() is not { } taken) return;
        Commit(taken.Gesture, taken.Reserved ? null : taken.Binding);
        _recorderRef.Current?.Focus();
    }

    /// <summary>Dismisses the pending conflict and keeps the previous shortcut ("Cancel").</summary>
    public void CancelConflict()
    {
        if (_pending.Peek() is null) return;
        _pending.Value = null;
        Announce(KeptAnnouncement);
        _recorderRef.Current?.Focus();
    }

    // ---- Lifecycle -----------------------------------------------------------------------------

    protected override void OnUnmount()
    {
        StopSettleTimer();
        _animator.Dispose();
        _readyNotified = false;
    }

    // ---- Render --------------------------------------------------------------------------------

    protected override Node Build()
    {
        _domBuilds++;

        var themeState = ArcThemeManager.Current;
        var tokens = ArcDesignTokens.Compute(themeState);
        var palette = ShortcutRecorderTokens.ResolvePalette(tokens);
        var motion = MotionLevel ?? themeState.MotionLevel;
        var platform = EffectivePlatform;

        var current = ResolveCurrentGesture(platform);
        var resetTarget = ResolveResetGesture(platform);
        bool hasResetTarget = ResetValue.HasValue || !string.IsNullOrEmpty(ResetShortcut);

        bool recording = !Disabled && _recording.Value;
        var live = recording ? _liveModifiers.Value : KeyModifiers.None;
        var pending = recording ? null : _pending.Value;
        string? nudge = _nudge.Value;
        bool settled = _settled.Value;
        string announcement = _announcement.Value;

        var shown = pending?.Gesture ?? current;
        IReadOnlyList<ShortcutKeyCap> caps = recording
            ? ShortcutFormatter.Tokens(live, PhysicalKey.Unknown, platform)
            : shown is { } g
                ? ShortcutFormatter.Tokens(g, platform)
                : Array.Empty<ShortcutKeyCap>();

        bool pressed = recording || (settled && pending is null);
        bool isWarning = !recording && pending is not null;

        _lastGesture = current;
        _lastPlatform = platform;
        _lastPalette = palette;
        _lastMotion = motion;
        _lastCaps = caps;

        // Bind imperative animator to component lifecycle & sync recording dot breathing (ZERO DOM rebuilds!)
        _animator.BindHost(() => IsMounted, () => Root?.Clock);
        _animator.SyncBreathing(recording, motion);

        if (_popTriggerCaps > 0)
        {
            int count = Math.Min(_popTriggerCaps, caps.Count);
            bool stagger = _popTriggerStagger;
            _popTriggerCaps = 0;
            _popTriggerStagger = false;
            if (count > 0)
            {
                _animator.TriggerCapPop(count, stagger, motion);
            }
        }

        if (!_readyNotified && OnReady is { } onReady)
        {
            _readyNotified = true;
            onReady(this);
        }

        // Message priority: Conflict (warning) > nudge > recording hint > description
        string? messageKey = null;
        bool messageWarning = false;
        string? messageText = null;
        string? messageStrong = null;
        bool messageHasActions = false;

        if (pending is not null)
        {
            var fmt = ShortcutFormatter.Format(pending.Gesture, platform).Text;
            messageKey = "c-" + fmt;
            messageWarning = true;
            messageText = pending.Reserved ? "Reserved for" : "Already used by";
            messageStrong = pending.Binding.Label;
            messageHasActions = true;
        }
        else if (!string.IsNullOrEmpty(nudge))
        {
            messageKey = "n-" + nudge;
            messageText = nudge;
        }
        else if (recording && !string.IsNullOrEmpty(RecordingHint))
        {
            messageKey = "rec";
            messageText = RecordingHint;
        }
        else if (!string.IsNullOrEmpty(Description))
        {
            messageKey = "d";
            messageText = Description;
        }

        _lastMessageText = messageText is null
            ? null
            : messageStrong is null ? messageText : $"{messageText} {messageStrong}";

        // Build content row inside the recorder button
        var contentRow = new Div
        {
            Class = "flex min-w-0 flex-1 items-center gap-1",
        };

        if (recording)
        {
            var dot = new Div
            {
                Ref = _dotRef,
                Class = "shrink-0 rounded-pill pointer-events-none",
                Style = FormattableString.Invariant(
                    $"width:{ShortcutRecorderTokens.RecordingDotDiameter:0}px;height:{ShortcutRecorderTokens.RecordingDotDiameter:0}px;margin:0 {ShortcutRecorderTokens.RecordingDotMarginRight:0}px 0 {ShortcutRecorderTokens.RecordingDotMarginLeft:0}px;background-color:{ShortcutRecorderTokens.ToCssRgba(palette.Accent)};"),
            };
            dot.Attributes["data-slot"] = "arc-shortcut-dot";
            dot.Attributes["aria-hidden"] = "true";
            contentRow.Children.Add(dot);
        }

        if (caps.Count > 0)
        {
            string capFill = ShortcutRecorderTokens.ToCssRgba(
                isWarning ? palette.KeyCapWarningFill
                : pressed ? palette.KeyCapPressedFill
                : palette.KeyCapFill);
            string capEdge = ShortcutRecorderTokens.ToCssRgba(
                isWarning ? palette.KeyCapWarningEdge
                : pressed ? palette.KeyCapPressedEdge
                : palette.KeyCapEdge);
            string capInk = ShortcutRecorderTokens.ToCssRgba(
                pressed ? palette.KeyCapPressedInk : palette.KeyCapInk);
            int bottomBorder = pressed ? 1 : (int)ShortcutRecorderTokens.KeyCapBottomEdge;
            string dropTransform = pressed && motion == ArcMotionLevel.Full ? "transform:translateY(1px);" : "";

            for (int i = 0; i < caps.Count; i++)
            {
                var cap = caps[i];
                var capNode = new Div
                {
                    Key = $"cap-{cap.Id}",
                    Ref = _animator.GetCapRef(i),
                    Class = "inline-flex items-center justify-center rounded-[8px] font-medium text-[12px] leading-none select-none pointer-events-none",
                    Style = FormattableString.Invariant(
                        $"height:{ShortcutRecorderTokens.KeyCapHeight:0}px;min-width:{ShortcutRecorderTokens.KeyCapMinWidth:0}px;padding:0 {ShortcutRecorderTokens.KeyCapPaddingX:0}px {ShortcutRecorderTokens.KeyCapPaddingBottom:0}px;background-color:{capFill};color:{capInk};border-style:solid;border-color:{capEdge};border-width:1px 1px {bottomBorder}px 1px;{dropTransform}"),
                    Children = [new UIText(cap.Label) { Class = "leading-none" }],
                };
                capNode.Attributes["data-slot"] = "arc-shortcut-cap";
                capNode.Attributes["data-key-id"] = cap.Id;
                capNode.Attributes["data-pressed"] = pressed ? "true" : "false";
                capNode.Attributes["data-warning"] = isWarning ? "true" : "false";
                capNode.Attributes["aria-hidden"] = "true";
                contentRow.Children.Add(capNode);
            }
        }
        else
        {
            string hintText = recording ? (RecordingPlaceholder ?? "Press keys") : (Placeholder ?? "Record shortcut");
            var hintSpan = new UIText(hintText)
            {
                Class = ArcParts.Cn(
                    "truncate text-sm select-none pointer-events-none",
                    recording ? "font-medium text-secondary" : "text-muted"),
                Style = FormattableString.Invariant($"padding-left:{ShortcutRecorderTokens.PlaceholderInset:0}px;"),
            };
            hintSpan.Attributes["data-slot"] = recording ? "arc-shortcut-prompt" : "arc-shortcut-placeholder";
            contentRow.Children.Add(hintSpan);
        }

        // Recorder toggle button (fills field row, aria-pressed while recording)
        string stateSpoken = recording
            ? "Recording"
            : shown is { } sg
                ? ShortcutFormatter.Format(sg, platform).Spoken
                : (Placeholder ?? "Record shortcut");
        string accessibleName = string.IsNullOrEmpty(Label) ? stateSpoken : $"{Label} {stateSpoken}";

        string frameStyle = recording
            ? FormattableString.Invariant(
                $"border-color:{ShortcutRecorderTokens.ToCssRgba(palette.Accent)};background-color:{ShortcutRecorderTokens.ToCssRgba(palette.RecordingTint)};")
            : isWarning
                ? FormattableString.Invariant($"border-color:{ShortcutRecorderTokens.ToCssRgba(palette.Warning)};")
                : "";

        var recorderButton = new Div
        {
            Ref = _recorderRef,
            Role = Role.Button,
            TabIndex = Disabled ? -1 : 0,
            Class = "flex min-w-0 flex-1 h-full items-center outline-none select-none cursor-pointer",
            Style = FormattableString.Invariant(
                $"padding:0 {ShortcutRecorderTokens.RecorderPaddingRight:0}px 0 {ShortcutRecorderTokens.RecorderPaddingLeft:0}px;"),
            OnClick = _ =>
            {
                if (Disabled) return;
                if (_recording.Peek())
                {
                    EndRecording();
                    Announce(CanceledAnnouncement);
                }
                else
                {
                    BeginRecording();
                }
                _recorderRef.Current?.Focus();
            },
            OnBlur = _ =>
            {
                if (_recording.Peek())
                {
                    EndRecording();
                    _nudge.Value = null;
                }
            },
            OnKeyDown = e => HandleKeyDown(e),
            OnKeyUp = e => HandleKeyUp(e),
            Children = [contentRow],
        };
        recorderButton.Attributes["data-slot"] = "arc-shortcut-button";
        recorderButton.Attributes["aria-pressed"] = recording ? "true" : "false";
        recorderButton.Attributes["aria-label"] = accessibleName;
        if (!string.IsNullOrEmpty(_lastMessageText))
        {
            recorderButton.Attributes["aria-description"] = _lastMessageText;
        }

        // Trailing action buttons: Reset & Clear
        bool canReset = !recording && !Disabled && hasResetTarget
            && (pending is not null || !ShortcutFormatter.AreEquivalent(current, resetTarget, platform));
        bool canClear = !recording && !Disabled && current is not null && pending is null;

        var frameChildren = new NodeList { recorderButton };
        if (canReset || canClear)
        {
            var actions = new Div
            {
                Class = "flex shrink-0 items-center",
                Style = FormattableString.Invariant(
                    $"gap:{ShortcutRecorderTokens.ActionsSpacing:0}px;margin-right:{ShortcutRecorderTokens.ActionsMarginRight:0}px;"),
            };

            if (canReset)
            {
                string resetSpoken = resetTarget is { } rt
                    ? ShortcutFormatter.Format(rt, platform).Spoken
                    : "none";
                var resetBtn = ArcParts.IconButton(
                    ArcIcons.RotateCcw,
                    $"Reset to {resetSpoken}",
                    e =>
                    {
                        e.StopPropagation();
                        Commit(resetTarget, null);
                        _recorderRef.Current?.Focus();
                    },
                    "size-8 rounded-[13px]",
                    Disabled);
                resetBtn.Attributes["data-slot"] = "arc-shortcut-reset";
                actions.Children.Add(resetBtn);
            }

            if (canClear)
            {
                var clearBtn = ArcParts.IconButton(
                    ArcIcons.X,
                    ClearText ?? "Clear shortcut",
                    e =>
                    {
                        e.StopPropagation();
                        Commit(null, null);
                        _recorderRef.Current?.Focus();
                    },
                    "size-8 rounded-[13px]",
                    Disabled);
                clearBtn.Attributes["data-slot"] = "arc-shortcut-clear";
                actions.Children.Add(clearBtn);
            }

            frameChildren.Add(actions);
        }

        // Field frame (retains data-slot="arc-shortcut-recorder" for 100% backward compatibility)
        var frame = new Div
        {
            Ref = _frameRef,
            Class = ArcParts.Cn(
                "inline-flex h-[var(--arc-control-md)] w-full min-w-0 items-center justify-between gap-1 rounded-control border shadow-resting " +
                "transition-[border-color,background-color,box-shadow] outline-none " +
                "focus-within:ring-2 focus-within:ring-focus-ring",
                recording
                    ? "border-accent ring-2 ring-focus-ring"
                    : isWarning
                        ? "border-warning"
                        : "border-border bg-surface hover:border-border-strong",
                Disabled ? "pointer-events-none opacity-50" : null,
                string.IsNullOrEmpty(Label) && messageText is null ? Class : null),
            Style = frameStyle,
            Children = frameChildren,
        };
        frame.Attributes["data-slot"] = "arc-shortcut-recorder";
        frame.Attributes["data-recording"] = recording ? "true" : "false";
        frame.Attributes["data-conflict"] = isWarning ? "true" : "false";
        frame.Attributes["data-settled"] = settled ? "true" : "false";
        frame.Attributes["data-platform"] = platform == ShortcutPlatform.Mac ? "mac" : "other";
        if (Disabled) frame.Attributes["data-disabled"] = "true";

        // Polite live region for assistive technology announcements
        var liveRegion = new Div
        {
            Class = "sr-only",
            Children = [new UIText(announcement)],
        };
        liveRegion.Attributes["data-slot"] = "arc-shortcut-live";
        liveRegion.Attributes["aria-live"] = "polite";
        liveRegion.Attributes["aria-atomic"] = "true";

        // Build wrapper only when needed (or always return structured field wrapper)
        var rootChildren = new NodeList();
        if (!string.IsNullOrEmpty(Label) && IsLabelVisible)
        {
            var labelNode = new UIText(Label)
            {
                Class = "mb-1.5 block text-[13px] font-medium text-foreground select-none",
            };
            labelNode.Attributes["data-slot"] = "arc-shortcut-label";
            rootChildren.Add(labelNode);
        }

        rootChildren.Add(frame);

        if (messageText is not null)
        {
            rootChildren.Add(BuildMessageRow(messageKey!, messageWarning, messageText, messageStrong, messageHasActions, palette));
        }

        rootChildren.Add(liveRegion);

        var root = new Div
        {
            Class = ArcParts.Cn("flex w-full min-w-0 flex-col", Class),
            Children = rootChildren,
        };
        return ArcParts.Style(root, "arc-shortcut-field", null, null, Rest);
    }

    private Node BuildMessageRow(
        string key,
        bool isWarning,
        string text,
        string? strong,
        bool hasActions,
        ShortcutRecorderPalette palette)
    {
        var copyChildren = new NodeList();
        if (isWarning)
        {
            var warnDot = new Div
            {
                Class = "inline-block shrink-0 rounded-pill",
                Style = FormattableString.Invariant(
                    $"width:{ShortcutRecorderTokens.WarningDotDiameter:0}px;height:{ShortcutRecorderTokens.WarningDotDiameter:0}px;margin-right:7px;background-color:{ShortcutRecorderTokens.ToCssRgba(palette.Warning)};"),
            };
            warnDot.Attributes["aria-hidden"] = "true";
            copyChildren.Add(warnDot);
        }

        copyChildren.Add(new Span(strong is null ? text : text + " ")
        {
            Class = isWarning ? "text-warning" : "text-muted",
        });

        if (strong is not null)
        {
            copyChildren.Add(new Span(strong)
            {
                Class = "font-medium text-foreground",
            });
        }

        var copyRow = new Div
        {
            Class = "flex min-w-0 items-center text-xs leading-[1.4]",
            Children = copyChildren,
        };

        var rowChildren = new NodeList { copyRow };
        if (hasActions)
        {
            var useAnywayBtn = new UIButton
            {
                Class = "inline-flex items-center text-xs font-medium text-foreground underline underline-offset-[3px] hover:opacity-80 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded",
                OnClick = e =>
                {
                    e.StopPropagation();
                    ConfirmConflict();
                },
                Children = [new UIText(UseAnywayText ?? "Use anyway")],
            };
            useAnywayBtn.Attributes["type"] = "button";
            useAnywayBtn.Attributes["data-slot"] = "arc-shortcut-use-anyway";

            var cancelBtn = new UIButton
            {
                Class = "inline-flex items-center text-xs text-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded",
                OnClick = e =>
                {
                    e.StopPropagation();
                    CancelConflict();
                },
                Children = [new UIText(CancelText ?? "Cancel")],
            };
            cancelBtn.Attributes["type"] = "button";
            cancelBtn.Attributes["data-slot"] = "arc-shortcut-cancel";

            var actionsRow = new Div
            {
                Class = "flex shrink-0 items-center gap-3",
                Children = [useAnywayBtn, cancelBtn],
            };
            rowChildren.Add(actionsRow);
        }

        var row = new Div
        {
            Key = "msg-" + key,
            Class = "flex flex-wrap items-baseline justify-between gap-x-3 gap-y-0.5 pt-2 text-xs",
            Children = rowChildren,
        };
        row.Attributes["data-slot"] = "arc-shortcut-message";
        row.Attributes["data-tone"] = isWarning ? "warning" : "hint";
        return row;
    }

    // ---- Keyboard handling (1:1 TKCode.Arc state machine) --------------------------------------

    private void HandleKeyDown(KeyEvent e)
    {
        if (Disabled) return;

        if (!_recording.Peek())
        {
            if ((e.PhysicalKey is PhysicalKey.Backspace or PhysicalKey.Delete
                 || string.Equals(e.Key, "Backspace", StringComparison.Ordinal)
                 || string.Equals(e.Key, "Delete", StringComparison.Ordinal))
                && _lastGesture is not null)
            {
                e.PreventDefault();
                e.StopPropagation();
                Commit(null, null);
                return;
            }

            if (e.PhysicalKey is PhysicalKey.Enter or PhysicalKey.Space
                || string.Equals(e.Key, "Enter", StringComparison.Ordinal)
                || string.Equals(e.Key, " ", StringComparison.Ordinal))
            {
                e.PreventDefault();
                e.StopPropagation();
                BeginRecording();
            }
            return;
        }

        var modifiers = e.Modifiers & ShortcutFormatter.AllModifiers;
        if ((e.PhysicalKey == PhysicalKey.Tab || string.Equals(e.Key, "Tab", StringComparison.Ordinal))
            && modifiers == KeyModifiers.None)
        {
            // Tab is never recorded: recording stops and focus moves on naturally.
            EndRecording();
            return;
        }

        // The chord belongs to the recorder: keep it from window shortcuts.
        e.PreventDefault();
        e.StopPropagation();

        bool bare = modifiers == KeyModifiers.None;
        if (bare && (e.PhysicalKey == PhysicalKey.Escape || string.Equals(e.Key, "Escape", StringComparison.Ordinal)))
        {
            EndRecording();
            Announce(CanceledAnnouncement);
            return;
        }

        if (bare && (e.PhysicalKey is PhysicalKey.Backspace or PhysicalKey.Delete
                     || string.Equals(e.Key, "Backspace", StringComparison.Ordinal)
                     || string.Equals(e.Key, "Delete", StringComparison.Ordinal)))
        {
            EndRecording();
            Commit(null, null);
            return;
        }

        var gesture = ShortcutFormatter.FromKeyEvent(e);
        if (gesture is null)
        {
            var nextLive = ShortcutFormatter.LiveModifiers(e, down: true);
            if (_liveModifiers.Peek() != nextLive)
            {
                _liveModifiers.Value = nextLive;
            }
            return;
        }

        bool strong = (modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0;
        bool functionKey = ShortcutFormatter.IsFunctionKey(gesture.Value.Key);
        if (IsModifierRequired && !strong && !functionKey)
        {
            string hint = _lastPlatform == ShortcutPlatform.Mac
                ? "Include ⌘, ⌃, or ⌥"
                : "Include Ctrl or Alt";
            _nudge.Value = hint;
            Announce(hint);
            var nextLive = ShortcutFormatter.LiveModifiers(e, down: true);
            if (_liveModifiers.Peek() != nextLive)
            {
                _liveModifiers.Value = nextLive;
            }
            _animator.TriggerShake(_lastMotion);
            return;
        }

        EndRecording();

        var conflict = ConflictFor(gesture.Value);
        if (conflict is not null)
        {
            _pending.Value = conflict;
            _nudge.Value = null;
            string spoken = ShortcutFormatter.Format(gesture.Value, _lastPlatform).Spoken;
            Announce($"{spoken} is {(conflict.Reserved ? "reserved for" : "used by")} {conflict.Binding.Label}. Use anyway, or record another.");
            _animator.TriggerShake(_lastMotion);
            return;
        }

        Commit(gesture.Value, null);
    }

    private void HandleKeyUp(KeyEvent e)
    {
        if (!_recording.Peek()) return;
        var nextLive = ShortcutFormatter.LiveModifiers(e, down: false);
        if (_liveModifiers.Peek() != nextLive)
        {
            _liveModifiers.Value = nextLive;
        }
    }

    // ---- State transitions ---------------------------------------------------------------------

    private void BeginRecording()
    {
        if (Disabled) return;
        StopSettleTimer();
        _settled.Value = false;
        _pending.Value = null;
        _nudge.Value = null;
        _liveModifiers.Value = KeyModifiers.None;
        _recording.Value = true;
        Announce(RecordingAnnouncement);
    }

    private void EndRecording()
    {
        _recording.Value = false;
        _liveModifiers.Value = KeyModifiers.None;
        _animator.StopBreathing();
    }

    private void Commit(KeyGesture? next, ShortcutBinding? replaced)
    {
        var platform = _lastPlatform;
        var previous = _lastGesture;
        string oldStr = ShortcutFormatter.FormatCanonical(previous, platform);
        string newStr = ShortcutFormatter.FormatCanonical(next, platform);

        _pending.Value = null;
        _nudge.Value = null;

        bool isControlled = Value.HasValue || _wasValueControlled || Shortcut is not null;
        if (!isControlled)
        {
            _uncontrolledInitialized = true;
            _uncontrolled.Value = next;
        }

        _lastGesture = next;

        if (next is { } committed)
        {
            int capCount = ShortcutFormatter.Tokens(committed, platform).Count;
            _popTriggerCaps = capCount;
            _popTriggerStagger = true;
            StartSettleHold();
            string spoken = ShortcutFormatter.Format(committed, platform).Spoken;
            Announce($"Shortcut set to {spoken}");
        }
        else
        {
            StopSettleTimer();
            _settled.Value = false;
            Announce(ClearedAnnouncement);
        }

        ValueChanged?.Invoke(next);
        ShortcutChanged?.Invoke(newStr);
        OnValueChanged?.Invoke(new ShortcutRecorderValueChange(previous, next, oldStr, newStr, replaced));
    }

    private void StartSettleHold()
    {
        StopSettleTimer();
        if (_lastMotion == ArcMotionLevel.Off || Root?.Clock is not { } clock)
        {
            _settled.Value = false;
            return;
        }

        _settled.Value = true;
        _settleTimer = clock.Schedule(TimeSpan.FromMilliseconds(ShortcutRecorderTokens.SettleHoldMs), () =>
        {
            _settleTimer?.Dispose();
            _settleTimer = null;
            if (IsMounted)
            {
                _settled.Value = false;
            }
        });
    }

    private void StopSettleTimer()
    {
        _settleTimer?.Dispose();
        _settleTimer = null;
    }

    private PendingConflict? ConflictFor(KeyGesture gesture)
    {
        var platform = _lastPlatform;
        if (_lastGesture is { } current && ShortcutFormatter.AreEquivalent(current, gesture, platform))
        {
            return null;
        }

        if (Bindings is { Count: > 0 } bindings)
        {
            for (int i = 0; i < bindings.Count; i++)
            {
                var binding = bindings[i];
                if (binding.Gesture is { } taken && ShortcutFormatter.AreEquivalent(taken, gesture, platform))
                {
                    return new PendingConflict(gesture, binding, Reserved: false);
                }
            }
        }

        if (IsReservedWarningEnabled)
        {
            var reservedList = ShortcutFormatter.ReservedBindings(platform);
            for (int i = 0; i < reservedList.Count; i++)
            {
                var reserved = reservedList[i];
                if (reserved.Gesture is { } taken && ShortcutFormatter.AreEquivalent(taken, gesture, platform))
                {
                    return new PendingConflict(gesture, reserved, Reserved: true);
                }
            }
        }

        return null;
    }

    private void Announce(string message)
    {
        if (string.Equals(message, _lastAnnouncement, StringComparison.Ordinal))
        {
            return;
        }
        _lastAnnouncement = message;
        _announcement.Value = message;
    }

    private KeyGesture? ResolveCurrentGesture(ShortcutPlatform platform)
    {
        if (Value.HasValue)
        {
            _wasValueControlled = true;
            return Value;
        }
        if (_wasValueControlled && ValueChanged is not null)
        {
            return null;
        }
        if (Shortcut is not null)
        {
            return ShortcutFormatter.TryParse(Shortcut, platform, out var parsed) ? parsed : null;
        }
        if (!_uncontrolledInitialized)
        {
            // Read state to establish subscription without mutating State in Build()
            var stored = _uncontrolled.Value;
            if (stored.HasValue) return stored;
            if (DefaultValue.HasValue) return DefaultValue;
            if (!string.IsNullOrEmpty(DefaultShortcut)
                && ShortcutFormatter.TryParse(DefaultShortcut, platform, out var parsedDefault))
            {
                return parsedDefault;
            }
            return null;
        }
        return _uncontrolled.Value;
    }

    private KeyGesture? ResolveResetGesture(ShortcutPlatform platform)
    {
        if (ResetValue.HasValue)
        {
            return ResetValue;
        }
        if (!string.IsNullOrEmpty(ResetShortcut)
            && ShortcutFormatter.TryParse(ResetShortcut, platform, out var parsed))
        {
            return parsed;
        }
        return null;
    }
}
