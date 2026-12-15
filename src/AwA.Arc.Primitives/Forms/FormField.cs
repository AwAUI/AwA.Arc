using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;
using UIInput = AwAUI.UI.Input;
using UILabel = AwAUI.UI.Label;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Control props a <see cref="FormField"/> wires onto its control: <c>id</c>, <c>aria-describedby</c>,
/// <c>aria-invalid</c>, <c>aria-required</c> and <c>disabled</c>. Passed to <see cref="FormField.ControlBuilder"/> and
/// provided as context, so a custom control rendered deeper than the field's direct child can read it with
/// <c>TryUse&lt;FormFieldControlProps&gt;(out var control)</c> (Arc's <c>useFormField</c>; absent outside a field).
/// </summary>
public sealed record FormFieldControlProps(
    string Id,
    string? AriaDescribedBy,
    bool AriaInvalid,
    bool AriaRequired,
    bool Disabled)
{
    /// <summary>
    /// Spreads the props onto <paramref name="node"/> (the render-prop equivalent of <c>{...control}</c>): sets the id
    /// unless the node already has one, the aria attributes, and <c>disabled</c> on native inputs and buttons.
    /// </summary>
    public T ApplyTo<T>(T node) where T : ElementNode
    {
        ArgumentNullException.ThrowIfNull(node);
        if (string.IsNullOrEmpty(node.Id)) node.Id = Id;
        node.Attributes["aria-describedby"] = AriaDescribedBy;
        node.Attributes["aria-invalid"] = AriaInvalid ? "true" : null;
        node.Attributes["aria-required"] = AriaRequired ? "true" : null;
        if (Disabled)
        {
            switch (node)
            {
                case UIInput input: input.Disabled = true; break;
                case AwAUI.UI.Button button: button.Disabled = true; break;
                default: node.Attributes["aria-disabled"] = "true"; break;
            }
        }
        return node;
    }
}

/// <summary>
/// Wraps one control with a label, a quiet Required or Optional marker, a hint, a character count and a validation
/// message. The message line under the control is always reserved, so an error, a success note or the hint swap in
/// place without moving the form below; a message that wraps opens its extra line on a spring. Ids,
/// <c>aria-describedby</c>, <c>aria-invalid</c> and <c>aria-required</c> are wired for you.
/// </summary>
/// <remarks>
/// Pass a native <see cref="UIInput"/> / <see cref="TextArea"/> (wired and styled to match Arc's Input and Textarea),
/// any component that accepts an id (the field mirrors the aria props onto the element carrying the control id), or a
/// <see cref="ControlBuilder"/> render prop that places the props itself via <see cref="FormFieldControlProps.ApplyTo{T}"/>.
/// FormField does not validate: compute <see cref="Error"/> yourself and choose when to show it.
/// </remarks>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Observer is detached in the effect cleanup.")]
public sealed partial class FormField : Component
{
    private const string NativeFieldBase =
        "w-full min-w-0 rounded-control border bg-surface text-sm text-foreground placeholder:text-muted outline-none " +
        "transition-[border-color,box-shadow,background-color] duration-[160ms] ease-[var(--ease-arc-standard)] " +
        "focus-visible:ring-2 focus-visible:ring-focus-ring " +
        "disabled:cursor-not-allowed disabled:bg-surface-muted disabled:opacity-60";

    private const string NativeFieldRest = "border-border-strong hover:border-foreground focus:border-foreground";
    private const string NativeFieldInvalid = "border-danger hover:border-danger focus:border-danger";
    private const string NativeInputSize = "h-[var(--arc-control-md)] px-3.5";
    private const string NativeTextAreaSize = "min-h-[88px] p-3 leading-5";

    private readonly string _autoId = ArcParts.NextId("arc-field");
    private readonly State<int> _observedCount = new(0);
    private readonly State<string?> _discoveredId = new((string?)null);
    private readonly Ref<Element> _controlSlotRef = new();

    /// <summary>Visible label text, tied to the control with <c>for</c>. Required (or <see cref="LabelNode"/>).</summary>
    public string? Label { get; set; }

    /// <summary>Custom label content when the label is not plain text.</summary>
    public Node? LabelNode { get; set; }

    /// <summary>Helper copy under the control. An error or success message takes its place on the same line; it returns when the message clears.</summary>
    public string? Hint { get; set; }

    /// <summary>Custom hint content.</summary>
    public Node? HintNode { get; set; }

    /// <summary>Validation message. Any value marks the control <c>aria-invalid</c> and turns its border to the danger color.</summary>
    public string? Error { get; set; }

    /// <summary>Custom error content (counts as an error when set).</summary>
    public Node? ErrorNode { get; set; }

    /// <summary>Positive confirmation such as an available username. Shown with a check; ignored while there is an error.</summary>
    public string? Success { get; set; }

    /// <summary>Custom success content.</summary>
    public Node? SuccessNode { get; set; }

    /// <summary>
    /// Adds <c>aria-required</c> to the control and a quiet Required marker beside the label. Does not add the native
    /// <c>required</c> attribute, so no platform validation bubble ever appears.
    /// </summary>
    public bool Required { get; set; }

    /// <summary>Shows a quiet Optional marker instead (read as part of the label). Use either marker consistently across a form.</summary>
    public bool Optional { get; set; }

    /// <summary>
    /// Shows a count such as 42/160 on the message line. The limit is soft: typing past it turns the count and the
    /// control to the danger color and marks it invalid, so nothing is silently cut off.
    /// </summary>
    public int? MaxLength { get; set; }

    /// <summary>Current length, when the field cannot read it. By default the count follows the control's value, controlled or uncontrolled.</summary>
    public int? Count { get; set; }

    /// <summary>Control id. An id on the child itself wins; otherwise one is generated.</summary>
    public string? Id { get; set; }

    /// <summary>Disables the control and mutes the label.</summary>
    public bool Disabled { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to the theme's motion level).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>The one control (native input / textarea, or any component that accepts an id).</summary>
    public Node? Child { get; set; }

    /// <summary>Alternative to <see cref="Child"/> for markup-style content; should hold one control.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Render prop: receives the control props to place yourself, e.g. on an input nested in an input group.</summary>
    public Func<FormFieldControlProps, Node>? ControlBuilder { get; set; }

    /// <summary>Classes merged onto the wrapper.</summary>
    public string? Class { get; set; }

    /// <summary>Inline styles on the wrapper.</summary>
    public string? Style { get; set; }

    /// <summary>Other attributes are forwarded to the wrapper.</summary>
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var motion = MotionLevelOverride ?? ArcThemeManager.MotionLevel;
        string baseId = !string.IsNullOrWhiteSpace(Id) ? Id! : _autoId;

        // The one control: a native element node is wired and styled directly; anything else is mirrored after commit.
        ElementNode? nativeChild = null;
        if (ControlBuilder is null)
        {
            if (Child is ElementNode direct) nativeChild = direct;
            else if (Child is null && Children is { Count: 1 } && Children[0] is ElementNode only) nativeChild = only;
        }

        string controlId;
        if (nativeChild is not null)
        {
            if (string.IsNullOrEmpty(nativeChild.Id)) nativeChild.Id = baseId;
            controlId = nativeChild.Id!;
        }
        else
        {
            controlId = ControlBuilder is null && _discoveredId.Value is { Length: > 0 } discovered ? discovered : baseId;
        }

        string labelId = baseId + "-label";
        string messageId = baseId + "-message";
        string countId = baseId + "-count";

        bool hasError = !string.IsNullOrEmpty(Error) || ErrorNode is not null;
        bool hasSuccess = !hasError && (!string.IsNullOrEmpty(Success) || SuccessNode is not null);
        bool hasHint = !hasError && !hasSuccess && (!string.IsNullOrEmpty(Hint) || HintNode is not null);
        bool hasMessage = hasError || hasSuccess || hasHint;

        int? maxLen = MaxLength is > 0 ? MaxLength : null;
        int currentCount = Count ?? (nativeChild is UIInput { Value: { } controlledText } ? controlledText.Length : _observedCount.Value);
        bool overLimit = maxLen is int limit && currentCount > limit;
        bool isInvalid = hasError || overLimit;

        string? describedBy = (hasMessage, maxLen.HasValue) switch
        {
            (true, true) => messageId + " " + countId,
            (true, false) => messageId,
            (false, true) => countId,
            _ => null,
        };

        var controlProps = new FormFieldControlProps(controlId, describedBy, isInvalid, Required, Disabled);

        if (nativeChild is not null)
        {
            WireNative(nativeChild, controlProps);
        }

        bool mirror = nativeChild is null && ControlBuilder is null;
        bool needsCountObserver = maxLen.HasValue && Count is null;
        bool disabled = Disabled;
        bool required = Required;

        // Mirror id / aria wiring onto the element carrying the control (components that only forward an id, such as Select).
        UseEffect(() =>
        {
            if (!mirror || _controlSlotRef.Current is not { } slot) return null;
            var target = FindControlElement(slot, controlId);
            if (target is null) return null;

            if (target.Id is { Length: > 0 } ownId)
            {
                if (!string.Equals(ownId, controlId, StringComparison.Ordinal) && !string.Equals(_discoveredId.Peek(), ownId, StringComparison.Ordinal))
                {
                    _discoveredId.Value = ownId;
                }
                target.SetAttributeOverride("aria-labelledby", null);
            }
            else
            {
                // No id to point the label at: name the control by the label instead.
                target.SetAttributeOverride("aria-labelledby", labelId);
            }

            target.SetAttributeOverride("aria-describedby", describedBy);
            target.SetAttributeOverride("aria-invalid", isInvalid ? "true" : null);
            target.SetAttributeOverride("aria-required", required ? "true" : null);
            target.SetAttributeOverride("aria-disabled", disabled ? "true" : null);
            target.SetAttributeOverride("data-invalid", isInvalid ? "true" : null);

            // Turn the visible border of the control (or its field chrome) to the danger color.
            var chrome = FindBorderHost(target, slot);
            chrome.SetStyleOverride("border-color", isInvalid ? "var(--arc-danger)" : null);

            if (needsCountObserver && target is InputElement input && input.Value.Length != _observedCount.Peek())
            {
                _observedCount.Value = input.Value.Length;
            }
            return null;
        });

        // The count follows the control's value (typing, paste, controlled updates) without a handler on the control.
        UseEffect(() =>
        {
            if (!needsCountObserver || Root is not { } root) return null;
            var observer = new ValueObserver(this);
            root.AddObserver(observer);
            SyncObservedCount();
            return () => root.RemoveObserver(observer);
        }, needsCountObserver);

        var wrapperChildren = new NodeList(3);

        // 1. Label row: a real <label> tied to the control; the marker shares the row and wraps only for very long labels.
        if (!string.IsNullOrEmpty(Label) || LabelNode is not null)
        {
            var labelChildren = new NodeList { LabelNode ?? new Span(Label!) };
            if (Required)
            {
                // Hidden from assistive tech: aria-required already conveys it.
                var marker = new Span("Required") { Class = "text-xs font-normal text-muted" };
                marker.Attributes["aria-hidden"] = "true";
                marker.Attributes["data-slot"] = "arc-form-field-required";
                labelChildren.Add(marker);
            }
            else if (Optional)
            {
                // Read as part of the label.
                var marker = new Span("Optional") { Class = "text-xs font-normal text-muted" };
                marker.Attributes["data-slot"] = "arc-form-field-optional";
                labelChildren.Add(marker);
            }

            var label = new UILabel
            {
                Id = labelId,
                For = controlId,
                Class = ArcParts.Cn(
                    "inline-flex flex-wrap items-baseline gap-x-2 gap-y-0.5 self-start text-sm font-medium leading-5 select-none transition-colors duration-[160ms]",
                    Disabled ? "text-muted cursor-not-allowed" : "text-foreground cursor-default"),
                Children = labelChildren,
                OnClick = _ => ActivateControl(controlId),
            };
            label.Attributes["data-slot"] = "arc-form-field-label";
            wrapperChildren.Add(label);
        }

        // 2. Control slot.
        var slotChildren = new NodeList(1);
        if (ControlBuilder is not null)
        {
            slotChildren.Add(ControlBuilder(controlProps));
        }
        else
        {
            if (Child is not null) slotChildren.Add(Child);
            if (Children is not null) slotChildren.AddRange(Children);
        }

        var controlSlot = new Div
        {
            Ref = _controlSlotRef,
            Class = ArcParts.Cn("w-full min-w-0", Disabled && nativeChild is null ? "pointer-events-none opacity-60" : null),
            Children = slotChildren,
        };
        controlSlot.Attributes["data-slot"] = "arc-form-field-control";
        if (isInvalid) controlSlot.Attributes["data-invalid"] = "true";
        if (Disabled && nativeChild is null) controlSlot.Attributes["inert"] = "";
        wrapperChildren.Add(controlSlot);

        // 3. Reserved message line + count on the right edge of its first line.
        string messageKey;
        Node? messageContent = null;
        if (hasError)
        {
            messageKey = "error:" + (Error ?? "node");
            messageContent = MessageRow(ArcIcons.CircleAlert, "text-danger", ErrorNode ?? new Span(Error!));
        }
        else if (hasSuccess)
        {
            messageKey = "success:" + (Success ?? "node");
            messageContent = MessageRow(ArcIcons.CircleCheck, "text-success", SuccessNode ?? new Span(Success!));
        }
        else if (hasHint)
        {
            messageKey = "hint:" + (Hint ?? "node");
            messageContent = new Span
            {
                Class = "block text-xs leading-5 text-secondary",
                Children = [HintNode ?? new Span(Hint!)],
            };
        }
        else
        {
            messageKey = "";
        }

        var messageCell = new Div
        {
            Id = messageId,
            Class = "min-w-0 flex-1",
            Children =
            [
                new FormFieldMessageLine
                {
                    ContentKey = messageKey,
                    Content = messageContent,
                    Motion = motion,
                },
            ],
        };
        messageCell.Attributes["data-slot"] = "arc-form-field-message";
        // Polite live region: a new error or success note is announced without stealing focus.
        messageCell.Attributes["aria-live"] = "polite";
        messageCell.Attributes["aria-atomic"] = "true";

        var footer = new Div
        {
            Class = "flex min-h-5 w-full items-start justify-between gap-3",
            Children = [messageCell],
        };
        footer.Attributes["data-slot"] = "arc-form-field-footer";

        if (maxLen is int limitVal)
        {
            footer.Children.Add(BuildCount(countId, currentCount, limitVal, overLimit, motion));
        }

        wrapperChildren.Add(footer);

        // Each field aligns to the top, so a wrapped message in one grid column never moves its neighbour's control.
        var root = ArcParts.Style(
            new Div { Children = wrapperChildren },
            "arc-form-field",
            "flex w-full min-w-0 flex-col gap-1.5 self-start",
            Class,
            Rest);

        if (!string.IsNullOrEmpty(Style)) root.Style = Style;
        if (isInvalid) root.Attributes["data-invalid"] = "true";
        if (hasSuccess) root.Attributes["data-success"] = "true";
        if (Disabled) root.Attributes["data-disabled"] = "true";

        return Provide(controlProps, root);
    }

    private static Span MessageRow(AwAUI.Svg.SvgDocument icon, string tone, Node text) => new()
    {
        // Errors and success pair an icon with text and never rely on color alone.
        Class = ArcParts.Cn("flex items-start gap-1.5 text-xs leading-5", tone),
        Children =
        [
            ArcParts.Glyph(icon, "mt-[3px] size-3.5 shrink-0 pointer-events-none"),
            new Span { Class = "min-w-0", Children = [text] },
        ],
    };

    private static Span BuildCount(string countId, int count, int limit, bool overLimit, ArcMotionLevel motion)
    {
        string tone = overLimit ? "text-danger" : "text-muted";
        string countText = count.ToString(CultureInfo.InvariantCulture);
        string limitText = limit.ToString(CultureInfo.InvariantCulture);

        // Read as "42 of 160 characters"; within the last 10% it also says how many are left or over.
        int remaining = limit - count;
        bool nearEnd = count >= limit * 0.9;
        string spoken = !nearEnd
            ? $"{countText} of {limitText} characters"
            : remaining >= 0
                ? $"{countText} of {limitText} characters, {remaining.ToString(CultureInfo.InvariantCulture)} left"
                : $"{countText} of {limitText} characters, {(-remaining).ToString(CultureInfo.InvariantCulture)} over";

        // Digits roll up as the count grows and down as it shrinks on the snappy spring, in tabular numerals.
        var digits = new AnimatedCounter
        {
            Value = count,
            Format = "0",
            UseGrouping = false,
            Spring = ArcSpring.Snappy,
            Falloff = RollingDigitsFalloff.Eased,
            IsInstant = motion != ArcMotionLevel.Full,
            Class = ArcParts.Cn("font-normal text-xs leading-5", tone),
        };

        var visible = new Span
        {
            Class = ArcParts.Cn("inline-flex items-baseline tabular-nums", tone),
            Children = [digits, new Span("/" + limitText)],
        };
        visible.Attributes["aria-hidden"] = "true";

        var badge = new Span
        {
            Id = countId,
            Class = ArcParts.Cn("inline-flex shrink-0 items-baseline text-xs leading-5 tabular-nums select-none transition-colors duration-[160ms]", tone),
            Children = [visible, new Span(spoken) { Class = "sr-only" }],
        };
        badge.Attributes["data-slot"] = "arc-form-field-count";
        if (overLimit) badge.Attributes["data-over-limit"] = "true";
        return badge;
    }

    private static void WireNative(ElementNode node, FormFieldControlProps props)
    {
        props.ApplyTo(node);
        if (props.AriaInvalid) node.Attributes["data-invalid"] = "true";

        // Native inputs and textareas get the Input / Textarea look; the border eases between rest, hover, focus and invalid.
        if (node is UIInput input)
        {
            string size = input is TextArea ? NativeTextAreaSize : NativeInputSize;
            node.Class = ArcParts.Cn(
                NativeFieldBase + " " + size,
                NativeFieldRest,
                node.Class.Text,
                props.AriaInvalid ? NativeFieldInvalid : null);
        }
    }

    private void ActivateControl(string controlId)
    {
        if (Disabled || _controlSlotRef.Current is not { } slot) return;
        var target = FindControlElement(slot, controlId);
        if (target is null) return;
        target.Focus();
        // A popup trigger such as Select opens its menu, like clicking a native select's label.
        if (target is not InputElement && target.GetAttribute("aria-haspopup") is not null && Root is { } root)
        {
            root.Input.DispatchClick(target);
        }
    }

    private void SyncObservedCount()
    {
        if (!IsMounted || Count is not null || _controlSlotRef.Current is not { } slot) return;
        int len = FindControlElement(slot, "") is InputElement input ? input.Value.Length : 0;
        if (len != _observedCount.Peek())
        {
            _observedCount.Value = len;
        }
    }

    private void OnObservedValueChanged(Element element)
    {
        if (!IsMounted || _controlSlotRef.Current is not { } slot || !slot.IsInclusiveAncestorOf(element)) return;
        int len = element is InputElement input ? input.Value.Length : 0;
        if (len == _observedCount.Peek()) return;
        // Value changes can arrive mid-reconcile (controlled updates); write state after layout.
        Root?.RequestAfterLayout(SyncObservedCount);
    }

    private static Element FindBorderHost(Element control, Element slot)
    {
        // Arc's Input draws its border on a wrapper around a borderless inner input.
        var parent = control.Parent;
        if (control is InputElement && parent is not null && !ReferenceEquals(parent, slot)
            && string.Equals(parent.GetAttribute("data-slot"), "arc-input", StringComparison.Ordinal))
        {
            return parent;
        }
        return control;
    }

    private static Element? FindControlElement(Element container, string preferredId)
    {
        Element? firstInteractive = null;
        return Walk(container, preferredId, ref firstInteractive) ?? firstInteractive;

        static Element? Walk(Element node, string id, ref Element? fallback)
        {
            if (id.Length > 0 && string.Equals(node.Id, id, StringComparison.Ordinal))
            {
                return node;
            }
            if (fallback is null && IsControl(node))
            {
                fallback = node;
            }
            foreach (var child in node.Children)
            {
                var match = Walk(child, id, ref fallback);
                if (match is not null) return match;
            }
            return null;
        }

        static bool IsControl(Element el) =>
            el is InputElement ||
            string.Equals(el.Tag, "input", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(el.Tag, "textarea", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(el.Tag, "select", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(el.Tag, "button", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(el.GetAttribute("role"), "combobox", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Watches value changes of inputs (one observer per counting field; ignores everything else).</summary>
    private sealed class ValueObserver(FormField owner) : ElementTreeObserver
    {
        public override void OnPropertyChanged(Element element, string name)
        {
            if (element is InputElement && string.Equals(name, "value", StringComparison.Ordinal))
            {
                owner.OnObservedValueChanged(element);
            }
        }
    }
}

/// <summary>
/// FormField's reserved message line. A new message rises 4px into place and unblurs over 240ms while the one it
/// replaces drops 3px and fades in 120ms in the same cell. The line keeps one line of height reserved; when a message
/// wraps, the extra height opens on the smooth spring (never overshoots) and returns to <c>auto</c> at rest.
/// Reduced motion crossfades without travel or blur and changes height at once.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Timers and motion values are disposed in Component.OnUnmount.")]
internal sealed partial class FormFieldMessageLine : Component
{
    private static readonly TimeSpan s_exitDuration = TimeSpan.FromMilliseconds(120);
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly State<int> _generation = new(0);
    private readonly State<bool> _exiting = new(false);
    private readonly State<bool> _heightAnimating = new(false);
    private readonly Ref<Element> _outerRef = new();
    private readonly Ref<Element> _innerRef = new();
    private readonly Ref<Element> _exitRef = new();
    private readonly MotionValue _height = new();
    private readonly System.Collections.Generic.KeyValuePair<string, string>[] _exitStyles = new System.Collections.Generic.KeyValuePair<string, string>[2];

    private string? _lastKey;
    private Node? _lastContent;
    private Node? _exitContent;
    private int _exitGeneration;
    private double _heldHeight;
    private IDisposable? _exitTimer;
    private TimeSpan _exitStart;

    public string ContentKey { get; set; } = "";
    public Node? Content { get; set; }
    public ArcMotionLevel Motion { get; set; } = ArcMotionLevel.Full;

    protected override void OnUnmount()
    {
        _exitTimer?.Dispose();
        _exitTimer = null;
        _height.Dispose();
    }

    protected override Node Build()
    {
        string key = ContentKey ?? "";
        var motion = Motion;
        Node? content = Content;

        // Zero-frame swap detection: render the incoming enter and the outgoing exit on the very frame the key changes.
        bool swapping = _lastKey is not null && !string.Equals(_lastKey, key, StringComparison.Ordinal);
        int gen = _generation.Value + (swapping ? 1 : 0);
        bool animateSwap = motion != ArcMotionLevel.Off;

        Node? exitNode = null;
        if (animateSwap && swapping && _lastContent is not null) exitNode = _lastContent;
        else if (animateSwap && !swapping && _exiting.Value) exitNode = _exitContent;
        int exitGen = swapping ? gen : _exitGeneration;

        // Hold the current height on the swap frame so the line never jumps before the spring starts.
        bool springHeight = motion == ArcMotionLevel.Full;
        if (swapping && springHeight && !_heightAnimating.Peek())
        {
            _heldHeight = _outerRef.Current is { IsAttached: true } outerEl ? outerEl.BoundingRect.Height : 0;
        }
        bool holdHeight = springHeight && (_heightAnimating.Value || (swapping && _heldHeight > 0.5));
        double lockedHeight = _heightAnimating.Peek() ? _height.Peek() : _heldHeight;

        UseEffect(() =>
        {
            if (_lastKey is null)
            {
                _lastKey = key;
                _lastContent = content;
                return null;
            }
            if (string.Equals(_lastKey, key, StringComparison.Ordinal))
            {
                _lastContent = content;
                return null;
            }

            var previous = _lastContent;
            _lastKey = key;
            _lastContent = content;
            _generation.Value = gen;

            _exitTimer?.Dispose();
            _exitTimer = null;
            if (animateSwap && previous is not null && Root?.Clock is { } clock)
            {
                _exitContent = previous;
                _exitGeneration = gen;
                _exiting.Value = true;
                _exitStart = clock.Now;
                _exitTimer = clock.Schedule(s_frameStep, () => StepExit(motion));
            }
            else if (_exiting.Peek())
            {
                _exitContent = null;
                _exiting.Value = false;
            }

            if (!springHeight)
            {
                return null;
            }

            double from = _heightAnimating.Peek() ? _height.Peek() : _heldHeight;
            bool cancelled = false;
            Root?.RequestAfterLayout(() =>
            {
                if (cancelled || !IsMounted || _innerRef.Current is not { IsAttached: true } inner) return;
                double to = Math.Max(inner.BoundingRect.Height, 20.0);
                if (from <= 0.5 || Math.Abs(to - from) < 0.5)
                {
                    StopHeight();
                    return;
                }
                if (!_heightAnimating.Peek())
                {
                    _height.Jump(from);
                    _heightAnimating.Value = true;
                }
                _height.OnUpdate = h => _outerRef.Current?.SetStyleOverride("height", FormattableString.Invariant($"{Math.Max(0, h):0.##}px"));
                _height.AnimateTo(Root?.Clock, to, ArcSpring.Smooth, onSettled: () =>
                {
                    if (!cancelled && IsMounted) StopHeight();
                });
            });
            return () => { cancelled = true; };
        }, key, motion);

        var children = new NodeList(2);
        if (content is not null)
        {
            string? enter = gen > 0 && animateSwap
                ? (motion == ArcMotionLevel.Full ? "animate-arc-blur-swap" : "animate-arc-fade-in")
                : null;
            children.Add(new Div
            {
                Key = FormattableString.Invariant($"in-{gen}"),
                Class = ArcParts.Cn("block w-full", enter),
                Children = [content],
            });
        }

        if (exitNode is not null)
        {
            var outgoing = new Div
            {
                Key = FormattableString.Invariant($"out-{exitGen}"),
                Ref = _exitRef,
                Class = "pointer-events-none absolute inset-x-0 top-0 select-none",
                Children = [exitNode],
            };
            outgoing.Attributes["aria-hidden"] = "true";
            children.Add(outgoing);
        }

        var inner = new Div
        {
            Ref = _innerRef,
            Class = "w-full min-h-5",
            Children = children,
        };

        var outer = new Div
        {
            Ref = _outerRef,
            Class = ArcParts.Cn("relative w-full min-h-5", holdHeight ? "overflow-hidden" : null),
            Style = holdHeight && lockedHeight > 0.5 ? FormattableString.Invariant($"height: {lockedHeight:0.##}px;") : null,
            Children = [inner],
        };
        outer.Attributes["data-slot"] = "arc-form-field-message-line";
        return outer;
    }

    private void StepExit(ArcMotionLevel motion)
    {
        _exitTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock) return;

        double t = Math.Clamp((clock.Now - _exitStart).TotalMilliseconds / s_exitDuration.TotalMilliseconds, 0.0, 1.0);
        double e = EaseStandard(t);
        if (_exitRef.Current is { } el)
        {
            _exitStyles[0] = new("opacity", FormattableString.Invariant($"{1.0 - e:0.###}"));
            _exitStyles[1] = new("transform", motion == ArcMotionLevel.Full
                ? FormattableString.Invariant($"translateY({3.0 * e:0.##}px)")
                : "translateY(0px)");
            el.SetStyleOverrides(_exitStyles);
        }

        if (t >= 1.0)
        {
            _exitContent = null;
            _exiting.Value = false;
            return;
        }
        _exitTimer = clock.Schedule(s_frameStep, () => StepExit(motion));
    }

    private void StopHeight()
    {
        _height.Stop();
        _height.OnUpdate = null;
        _outerRef.Current?.SetStyleOverride("height", null);
        _heldHeight = 0;
        if (_heightAnimating.Peek()) _heightAnimating.Value = false;
    }

    /// <summary>Arc's standard ease <c>cubic-bezier(0.22, 1, 0.36, 1)</c>.</summary>
    private static double EaseStandard(double t) => TextEffectMotionMath.EaseStandard(t);
}
