using System;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIPortal = AwAUI.UI.Portal;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Controls when <see cref="OnScreenKeyboardHost"/> automatically opens its touch keyboard overlay.</summary>
public enum OnScreenKeyboardActivationMode
{
    /// <summary>Opens automatically only when an input is focused via touch (or pen when enabled), ignoring mouse clicks.</summary>
    TouchOnly,

    /// <summary>Opens automatically whenever an eligible editable input inside the host receives focus.</summary>
    Always,

    /// <summary>Never opens automatically; open explicitly via <see cref="OnScreenKeyboardHostController.Show"/>.</summary>
    Manual,
}

/// <summary>Controls how <see cref="OnScreenKeyboardHost"/> keeps the focused input visible above the docked keyboard.</summary>
public enum OnScreenKeyboardAvoidanceMode
{
    /// <summary>Scrolls scrollable ancestors into view and shifts the host viewport if the target remains overlapped.</summary>
    Auto,

    /// <summary>Shifts the host content vertically when the focused input overlaps the bottom-docked keyboard.</summary>
    ShiftOnly,

    /// <summary>Disables automatic viewport avoidance.</summary>
    None,
}

/// <summary>Resolved keyboard layout, numeric range metadata, and behavior for a target input element.</summary>
public sealed record OnScreenKeyboardTargetOptions(
    OnScreenKeyboardPreset Preset = OnScreenKeyboardPreset.Qwerty,
    double? Min = null,
    double? Max = null,
    string? Unit = null,
    string? Label = null,
    bool Enabled = true,
    OnScreenKeyboardActivationMode? ActivationMode = null,
    bool HideOnEnter = true);

/// <summary>
/// Attachable helpers for configuring <see cref="OnScreenKeyboardHost"/> behavior on
/// <see cref="Input"/>, <see cref="NumberField"/>, <see cref="PasswordField"/>, <see cref="LazyValueField"/>,
/// or raw <see cref="AwAUI.UI.Input"/> elements via unmatched attributes (<c>Rest</c>).
/// </summary>
public static class OnScreenKeyboardInput
{
    public const string PresetAttribute = "data-arc-osk-preset";
    public const string MinAttribute = "data-arc-osk-min";
    public const string MaxAttribute = "data-arc-osk-max";
    public const string UnitAttribute = "data-arc-osk-unit";
    public const string LabelAttribute = "data-arc-osk-label";
    public const string EnabledAttribute = "data-arc-osk-enabled";
    public const string ActivationAttribute = "data-arc-osk-activation";
    public const string HideOnEnterAttribute = "data-arc-osk-hide-on-enter";

    /// <summary>
    /// Creates an <see cref="AttributeDictionary"/> configuring on-screen keyboard metadata for a form field.
    /// Pass the returned dictionary to <c>Rest</c> on <see cref="Input"/>, <see cref="NumberField"/>,
    /// <see cref="PasswordField"/>, or <see cref="LazyValueField"/>.
    /// </summary>
    public static AttributeDictionary Attributes(
        OnScreenKeyboardPreset? preset = null,
        double? min = null,
        double? max = null,
        string? unit = null,
        string? label = null,
        bool enabled = true,
        OnScreenKeyboardActivationMode? activationMode = null,
        bool? hideOnEnter = null)
    {
        var attrs = new AttributeDictionary();
        if (preset.HasValue)
        {
            attrs[PresetAttribute] = FormatPreset(preset.Value);
        }
        if (min.HasValue)
        {
            attrs[MinAttribute] = min.Value.ToString("R", CultureInfo.InvariantCulture);
        }
        if (max.HasValue)
        {
            attrs[MaxAttribute] = max.Value.ToString("R", CultureInfo.InvariantCulture);
        }
        if (!string.IsNullOrEmpty(unit))
        {
            attrs[UnitAttribute] = unit;
        }
        if (!string.IsNullOrEmpty(label))
        {
            attrs[LabelAttribute] = label;
        }
        if (!enabled)
        {
            attrs[EnabledAttribute] = "false";
        }
        if (activationMode.HasValue)
        {
            attrs[ActivationAttribute] = FormatActivationMode(activationMode.Value);
        }
        if (hideOnEnter.HasValue)
        {
            attrs[HideOnEnterAttribute] = hideOnEnter.Value ? "true" : "false";
        }
        return attrs;
    }

    /// <summary>Creates an <see cref="AttributeDictionary"/> opting a field out of automatic on-screen keyboard activation.</summary>
    public static AttributeDictionary Disabled() => new() { [EnabledAttribute] = "false" };

    /// <summary>
    /// Attaches on-screen keyboard metadata attributes directly onto an <see cref="ElementNode"/> (e.g. raw <see cref="AwAUI.UI.Input"/>).
    /// </summary>
    public static TNode Attach<TNode>(
        TNode node,
        OnScreenKeyboardPreset? preset = null,
        double? min = null,
        double? max = null,
        string? unit = null,
        string? label = null,
        bool enabled = true,
        OnScreenKeyboardActivationMode? activationMode = null,
        bool? hideOnEnter = null)
        where TNode : ElementNode
    {
        ArgumentNullException.ThrowIfNull(node);
        node.MergeAttributes(Attributes(preset, min, max, unit, label, enabled, activationMode, hideOnEnter));
        return node;
    }

    /// <summary>
    /// Resolves effective <see cref="OnScreenKeyboardTargetOptions"/> by inspecting <paramref name="element"/>
    /// and its ancestors up to the enclosing <see cref="OnScreenKeyboardHost"/>, with automatic fallback to
    /// <see cref="InputElement.InputMode"/> and ARIA range attributes (<c>aria-valuemin</c>/<c>aria-valuemax</c>).
    /// </summary>
    public static OnScreenKeyboardTargetOptions ResolveFor(
        Element element,
        OnScreenKeyboardPreset fallbackPreset = OnScreenKeyboardPreset.Qwerty)
    {
        ArgumentNullException.ThrowIfNull(element);

        string? presetAttr = null;
        string? minAttr = null;
        string? maxAttr = null;
        string? unitAttr = null;
        string? labelAttr = null;
        string? enabledAttr = null;
        string? activationAttr = null;
        string? hideOnEnterAttr = null;

        for (Element? cur = element; cur is not null; cur = cur.Parent)
        {
            presetAttr ??= cur.GetAttribute(PresetAttribute);
            minAttr ??= cur.GetAttribute(MinAttribute) ?? cur.GetAttribute("aria-valuemin");
            maxAttr ??= cur.GetAttribute(MaxAttribute) ?? cur.GetAttribute("aria-valuemax");
            unitAttr ??= cur.GetAttribute(UnitAttribute);
            labelAttr ??= cur.GetAttribute(LabelAttribute) ?? cur.GetAttribute("aria-label");
            enabledAttr ??= cur.GetAttribute(EnabledAttribute);
            activationAttr ??= cur.GetAttribute(ActivationAttribute);
            hideOnEnterAttr ??= cur.GetAttribute(HideOnEnterAttribute);

            if (string.Equals(cur.GetAttribute("data-slot"), "arc-osk-host", StringComparison.Ordinal))
            {
                break;
            }
        }

        double? min = ParseNullableDouble(minAttr);
        double? max = ParseNullableDouble(maxAttr);
        bool enabled = !string.Equals(enabledAttr, "false", StringComparison.OrdinalIgnoreCase);
        bool hideOnEnter = !string.Equals(hideOnEnterAttr, "false", StringComparison.OrdinalIgnoreCase);
        var activation = ParseActivationMode(activationAttr);

        OnScreenKeyboardPreset preset;
        if (!TryParsePreset(presetAttr, out preset))
        {
            if (element is InputElement input)
            {
                if (string.Equals(input.InputMode, "numeric", StringComparison.OrdinalIgnoreCase))
                {
                    preset = OnScreenKeyboardPreset.Digits;
                }
                else if (string.Equals(input.InputMode, "decimal", StringComparison.OrdinalIgnoreCase))
                {
                    preset = min is >= 0 ? OnScreenKeyboardPreset.Numeric : OnScreenKeyboardPreset.SignedNumeric;
                }
                else
                {
                    preset = fallbackPreset;
                }
            }
            else
            {
                preset = fallbackPreset;
            }
        }

        return new OnScreenKeyboardTargetOptions(
            Preset: preset,
            Min: min,
            Max: max,
            Unit: unitAttr,
            Label: labelAttr,
            Enabled: enabled,
            ActivationMode: activation,
            HideOnEnter: hideOnEnter);
    }

    internal static string? ValidateValue(
        string value,
        OnScreenKeyboardTargetOptions options,
        bool isPassword = false)
    {
        if (isPassword)
        {
            return null;
        }

        bool isNumericPreset = options.Preset is OnScreenKeyboardPreset.Numeric
            or OnScreenKeyboardPreset.SignedNumeric
            or OnScreenKeyboardPreset.Digits;

        if (!isNumericPreset && !options.Min.HasValue && !options.Max.HasValue)
        {
            return null;
        }

        string trimmed = value.Trim();
        if (trimmed.Length == 0)
        {
            return null;
        }

        if (options.Preset == OnScreenKeyboardPreset.Digits)
        {
            if (!long.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out long digits))
            {
                return "Enter digits only";
            }
            if (options.Min.HasValue && digits < options.Min.Value)
            {
                return FormatMinViolation(options.Min.Value, options.Unit);
            }
            if (options.Max.HasValue && digits > options.Max.Value)
            {
                return FormatMaxViolation(options.Max.Value, options.Unit);
            }
            return null;
        }

        if (!double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out double num) || !double.IsFinite(num))
        {
            return "Invalid number";
        }
        if (options.Preset == OnScreenKeyboardPreset.Numeric && num < 0)
        {
            return "Must be non-negative";
        }
        if (options.Min.HasValue && num < options.Min.Value)
        {
            return FormatMinViolation(options.Min.Value, options.Unit);
        }
        if (options.Max.HasValue && num > options.Max.Value)
        {
            return FormatMaxViolation(options.Max.Value, options.Unit);
        }
        return null;
    }

    private static string FormatMinViolation(double min, string? unit)
    {
        string suffix = string.IsNullOrEmpty(unit) ? "" : " " + unit;
        return FormattableString.Invariant($"Below min ({min:0.####}{suffix})");
    }

    private static string FormatMaxViolation(double max, string? unit)
    {
        string suffix = string.IsNullOrEmpty(unit) ? "" : " " + unit;
        return FormattableString.Invariant($"Above max ({max:0.####}{suffix})");
    }

    private static string FormatPreset(OnScreenKeyboardPreset preset) => preset switch
    {
        OnScreenKeyboardPreset.Numeric => "numeric",
        OnScreenKeyboardPreset.SignedNumeric => "signed-numeric",
        OnScreenKeyboardPreset.Digits => "digits",
        _ => "qwerty",
    };

    private static bool TryParsePreset(string? value, out OnScreenKeyboardPreset preset)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            preset = OnScreenKeyboardPreset.Qwerty;
            return false;
        }

        switch (value.Trim().ToLowerInvariant())
        {
            case "numeric":
                preset = OnScreenKeyboardPreset.Numeric;
                return true;
            case "signednumeric":
            case "signed-numeric":
                preset = OnScreenKeyboardPreset.SignedNumeric;
                return true;
            case "digits":
                preset = OnScreenKeyboardPreset.Digits;
                return true;
            case "qwerty":
                preset = OnScreenKeyboardPreset.Qwerty;
                return true;
            default:
                preset = OnScreenKeyboardPreset.Qwerty;
                return false;
        }
    }

    private static string FormatActivationMode(OnScreenKeyboardActivationMode mode) => mode switch
    {
        OnScreenKeyboardActivationMode.Always => "always",
        OnScreenKeyboardActivationMode.Manual => "manual",
        _ => "touch",
    };

    private static OnScreenKeyboardActivationMode? ParseActivationMode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim().ToLowerInvariant() switch
        {
            "touch" or "touchonly" or "touch-only" => OnScreenKeyboardActivationMode.TouchOnly,
            "always" => OnScreenKeyboardActivationMode.Always,
            "manual" => OnScreenKeyboardActivationMode.Manual,
            _ => null,
        };
    }

    private static double? ParseNullableDouble(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }
        return double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && double.IsFinite(v)
            ? v
            : null;
    }
}

/// <summary>Imperative controller for <see cref="OnScreenKeyboardHost"/>.</summary>
public sealed class OnScreenKeyboardHostController
{
    private OnScreenKeyboardHost? _host;

    internal void Attach(OnScreenKeyboardHost host) => _host = host;

    internal void Detach(OnScreenKeyboardHost host)
    {
        if (ReferenceEquals(_host, host))
        {
            _host = null;
        }
    }

    /// <summary>Whether the keyboard overlay is currently visible.</summary>
    public bool IsOpen => _host?.CurrentIsOpen ?? false;

    /// <summary>Currently targeted input element, if any.</summary>
    public Element? ActiveTarget => _host?.CurrentTarget;

    /// <summary>Resolved keyboard preset for the active target.</summary>
    public OnScreenKeyboardPreset ActivePreset => _host?.CurrentOptions.Preset ?? OnScreenKeyboardPreset.Qwerty;

    /// <summary>Resolved target options for the active input.</summary>
    public OnScreenKeyboardTargetOptions? ActiveOptions => _host?.CurrentOptions;

    /// <summary>Current live validation error for the active target value, or null when valid.</summary>
    public string? ValidationMessage => _host?.CurrentValidationMessage;

    /// <summary>True when <see cref="ValidationMessage"/> is non-empty.</summary>
    public bool IsValueInvalid => !string.IsNullOrEmpty(ValidationMessage);

    /// <summary>Current vertical viewport avoidance shift in logical pixels.</summary>
    public double AvoidanceOffset => _host?.CurrentAvoidanceOffset ?? 0;

    /// <summary>Opens the keyboard overlay targeting <paramref name="target"/> (or the currently focused input).</summary>
    public void Show(Element? target = null, OnScreenKeyboardTargetOptions? options = null)
        => _host?.Show(target, options);

    /// <summary>Hides the keyboard overlay without clearing focus from the active input.</summary>
    public void Hide() => _host?.Hide();
}

/// <summary>
/// Touch popup host and form integration wrapper for <see cref="OnScreenKeyboard"/>.
/// Provides conditional touch-only activation, a non-focus-stealing bottom-docked overlay,
/// live numeric range hints and validation feedback, and automatic viewport avoidance so
/// focused inputs remain visible above the keyboard.
/// </summary>
public sealed partial class OnScreenKeyboardHost : Component
{
    private const double DefaultFallbackKeyboardHeight = 280.0;

    private ControllableState<bool> _open => field ??= new();
    private State<int> _revision => field ??= new(0);
    private State<double> _avoidanceShift => field ??= new(0.0);
    private Ref<Element> _hostRef => field ??= new();
    private Ref<Element> _overlayRef => field ??= new();

    private Element? _activeTarget;
    private OnScreenKeyboardTargetOptions _activeOptions = new();
    private string? _validationMessage;
    private PointerType _lastPointerType = PointerType.Mouse;
    private bool _hasPointerInteraction;
    private bool _suppressBlurClose;
    private OnScreenKeyboardHostController? _attachedController;

    /// <summary>Hosted form/application content.</summary>
    public NodeList? Children { get; set; }

    /// <summary>When the keyboard overlay opens automatically (default <see cref="OnScreenKeyboardActivationMode.TouchOnly"/>).</summary>
    public OnScreenKeyboardActivationMode ActivationMode { get; set; } = OnScreenKeyboardActivationMode.TouchOnly;

    /// <summary>Treats stylus/pen input as touch when <see cref="ActivationMode"/> is <see cref="OnScreenKeyboardActivationMode.TouchOnly"/> (default true).</summary>
    public bool IncludePenAsTouch { get; set; } = true;

    /// <summary>Fallback preset when a target input does not specify a preset or numeric <c>InputMode</c>.</summary>
    public OnScreenKeyboardPreset DefaultPreset { get; set; } = OnScreenKeyboardPreset.Qwerty;

    /// <summary>Optional custom layout overriding presets for all inputs inside this host.</summary>
    public OnScreenKeyboardLayout? CustomLayout { get; set; }

    /// <summary>Viewport avoidance strategy when the bottom-docked overlay overlaps the focused input (default <see cref="OnScreenKeyboardAvoidanceMode.Auto"/>).</summary>
    public OnScreenKeyboardAvoidanceMode AvoidanceMode { get; set; } = OnScreenKeyboardAvoidanceMode.Auto;

    /// <summary>Extra clearance above the keyboard overlay when shifting/scrolling the focused input (default 16px).</summary>
    public double AvoidancePadding { get; set; } = 16.0;

    /// <summary>Displays the header/range/validation bar above the keypad when numeric metadata or label is present (default true).</summary>
    public bool ShowHeaderBar { get; set; } = true;

    /// <summary>Automatically closes the overlay when the Enter/Return key is pressed (default true).</summary>
    public bool CloseOnEnter { get; set; } = true;

    /// <summary>Automatically closes the overlay when focus leaves editable inputs inside the host (default true).</summary>
    public bool CloseOnBlur { get; set; } = true;

    /// <summary>Portal Z-order of the docked keyboard overlay (default 1200).</summary>
    public int ZOrder { get; set; } = 1200;

    /// <summary>Optional controlled visibility state.</summary>
    public bool? Open { get; set; }

    /// <summary>Invoked when overlay visibility changes.</summary>
    public Action<bool>? OpenChanged { get; set; }

    /// <summary>Optional imperative controller for programmatic show/hide and diagnostics.</summary>
    public OnScreenKeyboardHostController? Controller { get; set; }

    /// <summary>Invoked when the keyboard opens or closes, reporting the active target element and open state.</summary>
    public Action<Element?, bool>? VisibilityChanged { get; set; }

    /// <summary>Forwarded callback invoked on every virtual key press.</summary>
    public Action<OnScreenKeyboardKey, string?>? OnKeyInvoked { get; set; }

    /// <summary>Optional custom live validator for the active input value.</summary>
    public Func<Element, string, OnScreenKeyboardTargetOptions, string?>? CustomValidator { get; set; }

    /// <summary>Additional Tailwind classes merged onto the host root container.</summary>
    public string? Class { get; set; }

    /// <summary>Additional Tailwind classes merged onto the bottom-docked overlay panel.</summary>
    public string? OverlayClass { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    internal bool CurrentIsOpen => _open.Value;
    internal Element? CurrentTarget => _activeTarget;
    internal OnScreenKeyboardTargetOptions CurrentOptions => _activeOptions;
    internal string? CurrentValidationMessage => _validationMessage;
    internal double CurrentAvoidanceOffset => _avoidanceShift.Peek();

    /// <summary>Programmatically opens the keyboard overlay for <paramref name="target"/> (or the focused input).</summary>
    public void Show(Element? target = null, OnScreenKeyboardTargetOptions? options = null)
    {
        Element? resolvedTarget = target ?? Root?.FocusManager.FocusedElement ?? _activeTarget;
        if (resolvedTarget is not null)
        {
            _activeTarget = resolvedTarget;
            _activeOptions = options ?? OnScreenKeyboardInput.ResolveFor(resolvedTarget, DefaultPreset);
            if (!resolvedTarget.IsFocused && resolvedTarget.IsAttached)
            {
                resolvedTarget.Focus(new FocusOptions { PreventScroll = true });
            }
        }
        else if (options is not null)
        {
            _activeOptions = options;
        }

        RefreshValidation(bump: false);
        SetOpenCore(true);
        BumpRevision();
        ScheduleAvoidanceCheck();
    }

    /// <summary>Hides the keyboard overlay without altering input focus.</summary>
    public void Hide()
    {
        SetOpenCore(false);
        ResetAvoidance();
        BumpRevision();
    }

    protected override void OnUnmount()
    {
        _attachedController?.Detach(this);
        _attachedController = null;
        _activeTarget = null;
    }

    protected override Node Build()
    {
        _ = _revision.Value;

        if (!ReferenceEquals(_attachedController, Controller))
        {
            _attachedController?.Detach(this);
            _attachedController = Controller;
            _attachedController?.Attach(this);
        }

        bool isOpen = _open.Sync(Open.HasValue, Open ?? false, false, OpenChanged);
        double shift = isOpen ? _avoidanceShift.Value : 0.0;

        UseEffect(() =>
        {
            if (Root is not { } root)
            {
                return null;
            }

            void OnPreviewPointerDown(PointerEvent e)
            {
                if (!IsMounted) return;

                // Tapping anywhere inside the keyboard overlay must never steal focus or close the host
                if (_overlayRef.Current is { IsAttached: true } overlayEl
                    && e.Target is not null
                    && overlayEl.IsInclusiveAncestorOf(e.Target))
                {
                    _suppressBlurClose = true;
                    return;
                }

                _suppressBlurClose = false;
                _lastPointerType = e.PointerType;
                _hasPointerInteraction = true;

                // If user taps an already-focused input with touch while keyboard is hidden, re-open it
                if (!_open.Value && e.Target is not null && IsInsideHost(e.Target))
                {
                    var tappedInput = FindEditableInput(e.Target);
                    if (tappedInput is not null && ReferenceEquals(root.FocusManager.FocusedElement, tappedInput))
                    {
                        TryActivateForInput(tappedInput, FocusOrigin.Pointer);
                    }
                }
            }

            void OnFocusChanged(FocusChangedEventArgs args)
            {
                if (!IsMounted) return;

                if (args.NewFocus is InputElement input
                    && !input.ReadOnly
                    && !input.IsDisabled
                    && IsInsideHost(input))
                {
                    TryActivateForInput(input, args.Origin);
                    return;
                }

                if (_suppressBlurClose)
                {
                    _suppressBlurClose = false;
                    return;
                }

                // Focus moved outside editable inputs
                if (CloseOnBlur && _open.Value)
                {
                    _activeTarget = null;
                    _validationMessage = null;
                    SetOpenCore(false);
                    ResetAvoidance();
                    BumpRevision();
                }
            }

            void OnLayout(UIRoot _)
            {
                if (!IsMounted || !_open.Value) return;
                UpdateAvoidance(root);
            }

            root.Input.PreviewPointerDown += OnPreviewPointerDown;
            root.FocusManager.FocusChanged += OnFocusChanged;
            root.LayoutCompleted += OnLayout;

            return () =>
            {
                root.Input.PreviewPointerDown -= OnPreviewPointerDown;
                root.FocusManager.FocusChanged -= OnFocusChanged;
                root.LayoutCompleted -= OnLayout;
            };
        }, ActivationMode, IncludePenAsTouch, DefaultPreset, AvoidanceMode, AvoidancePadding, CloseOnBlur);

        string contentStyle = shift > 0.5
            ? FormattableString.Invariant($"transform: translateY(-{shift:0.##}px); transition: transform 160ms ease-out;")
            : "";

        var content = new Div
        {
            Class = "relative w-full h-full min-w-0",
            Style = contentStyle,
            Children = Children ?? [],
        };
        content.Attributes["data-slot"] = "arc-osk-host-content";
        content.Attributes["data-avoidance-offset"] = shift.ToString("0.##", CultureInfo.InvariantCulture);

        var hostChildren = new NodeList(2) { content };
        if (isOpen)
        {
            hostChildren.Add(BuildOverlayPortal());
        }

        var hostDiv = new Div
        {
            Ref = _hostRef,
            Children = hostChildren,
        };
        hostDiv.Attributes["data-open"] = isOpen ? "true" : "false";
        hostDiv.Attributes["data-activation-mode"] = ActivationMode.ToString().ToLowerInvariant();

        return ArcParts.Style(hostDiv, "arc-osk-host", "relative w-full h-full min-w-0", Class, Rest);
    }

    private Node BuildOverlayPortal()
    {
        var opts = _activeOptions;
        bool isPassword = _activeTarget is InputElement { IsPassword: true };
        string liveValue = _activeTarget is InputElement ie ? ie.Value : "";
        string? validationError = _validationMessage;
        bool isInvalid = !string.IsNullOrEmpty(validationError);

        bool isNumericPreset = opts.Preset is OnScreenKeyboardPreset.Numeric
            or OnScreenKeyboardPreset.SignedNumeric
            or OnScreenKeyboardPreset.Digits;
        bool hasHeaderContent = ShowHeaderBar && (isNumericPreset
            || opts.Min.HasValue
            || opts.Max.HasValue
            || !string.IsNullOrEmpty(opts.Unit)
            || !string.IsNullOrEmpty(opts.Label)
            || isInvalid);

        var panelChildren = new NodeList(2);

        if (hasHeaderContent)
        {
            panelChildren.Add(BuildHeaderBar(opts, liveValue, isPassword, validationError, isInvalid));
        }

        var keyboard = new OnScreenKeyboard
        {
            Preset = opts.Preset,
            Layout = CustomLayout,
            TargetElement = _activeTarget,
            OnKeyInvoked = (key, text) => OnKeyInvoked?.Invoke(key, text),
            OnKeyDispatched = (key, _) => HandleAfterKeyDispatched(key),
            OnHideRequested = Hide,
            Class = "border-0 shadow-none rounded-none bg-transparent p-0",
        };
        panelChildren.Add(keyboard);

        var overlayPanel = new Div
        {
            Ref = _overlayRef,
            Class = ArcParts.Cn(
                "flex w-full flex-col gap-2 border-t border-border bg-surface-raised/95 px-3 pt-2.5 pb-3 shadow-floating select-none",
                OverlayClass),
            Style = "position: fixed; left: 0; right: 0; bottom: 0;",
            OnPointerDown = e =>
            {
                // Keep focus on the active input across every tap inside the keyboard host
                _suppressBlurClose = true;
                e.PreventDefault();
            },
            Children = panelChildren,
        };
        overlayPanel.Attributes["data-slot"] = "arc-osk-host-overlay";
        overlayPanel.Attributes["data-preset"] = opts.Preset.ToString().ToLowerInvariant();
        overlayPanel.Attributes["data-invalid"] = isInvalid ? "true" : "false";
        overlayPanel.Attributes["role"] = "region";
        overlayPanel.Attributes["aria-label"] = "On-screen keyboard host";

        return new UIPortal
        {
            ZOrder = ZOrder,
            Children = [overlayPanel],
        };
    }

    private Node BuildHeaderBar(
        OnScreenKeyboardTargetOptions opts,
        string liveValue,
        bool isPassword,
        string? validationError,
        bool isInvalid)
    {
        var leftItems = new NodeList(4);

        if (!string.IsNullOrEmpty(opts.Label))
        {
            var labelSpan = new Span(opts.Label)
            {
                Class = "text-xs font-semibold text-foreground truncate",
            };
            labelSpan.Attributes["data-slot"] = "arc-osk-label";
            leftItems.Add(labelSpan);
        }

        string? rangeText = FormatRangeHint(opts.Min, opts.Max, opts.Unit);
        if (!string.IsNullOrEmpty(rangeText))
        {
            var rangeBadge = new Span(rangeText)
            {
                Class = "inline-flex items-center rounded-pill bg-surface-muted px-2 py-0.5 text-xs font-medium tabular-nums text-secondary",
            };
            rangeBadge.Attributes["data-slot"] = "arc-osk-range";
            leftItems.Add(rangeBadge);
        }

        if (!isPassword && !string.IsNullOrEmpty(opts.Unit) && string.IsNullOrEmpty(rangeText))
        {
            var unitBadge = new Span(opts.Unit)
            {
                Class = "inline-flex items-center rounded-pill bg-surface-muted px-2 py-0.5 text-xs font-medium text-secondary",
            };
            unitBadge.Attributes["data-slot"] = "arc-osk-unit";
            leftItems.Add(unitBadge);
        }

        if (isInvalid)
        {
            var errSpan = new Span(validationError!)
            {
                Class = "inline-flex items-center rounded-pill bg-danger-subtle px-2 py-0.5 text-xs font-medium text-danger",
            };
            errSpan.Attributes["data-slot"] = "arc-osk-validation";
            errSpan.Attributes["role"] = "status";
            leftItems.Add(errSpan);
        }
        else if (!isPassword && !string.IsNullOrEmpty(liveValue))
        {
            string previewText = string.IsNullOrEmpty(opts.Unit) ? liveValue : liveValue + " " + opts.Unit;
            var previewSpan = new Span(previewText)
            {
                Class = "text-xs font-medium tabular-nums text-muted truncate",
            };
            previewSpan.Attributes["data-slot"] = "arc-osk-preview";
            leftItems.Add(previewSpan);
        }

        var leftGroup = new Div
        {
            Class = "flex min-w-0 flex-1 flex-wrap items-center gap-2",
            Children = leftItems,
        };

        var hideBtn = new UIButton
        {
            TabIndex = -1,
            Class = "inline-flex h-7 items-center gap-1 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground outline-none cursor-pointer",
            OnPointerDown = e =>
            {
                _suppressBlurClose = true;
                e.PreventDefault();
            },
            OnClick = _ => Hide(),
            Children = [new UIText("Hide")],
        };
        hideBtn.Attributes["type"] = "button";
        hideBtn.Attributes["data-slot"] = "arc-osk-hide";

        var header = new Div
        {
            Class = ArcParts.Cn(
                "flex w-full items-center justify-between gap-2 rounded-control border px-2.5 py-1.5",
                isInvalid
                    ? "border-danger/60 bg-danger-subtle/40"
                    : "border-border-subtle bg-surface"),
            Children = [leftGroup, hideBtn],
        };
        header.Attributes["data-slot"] = "arc-osk-header";
        header.Attributes["data-invalid"] = isInvalid ? "true" : "false";
        return header;
    }

    private void TryActivateForInput(InputElement input, FocusOrigin origin)
    {
        var opts = OnScreenKeyboardInput.ResolveFor(input, DefaultPreset);
        if (!opts.Enabled)
        {
            if (_open.Value)
            {
                Hide();
            }
            return;
        }

        var effectiveMode = opts.ActivationMode ?? ActivationMode;
        bool lastWasTouch = _hasPointerInteraction
            && IsTouchLike(_lastPointerType)
            && !(Root?.FocusManager.LastInteractionWasKeyboard ?? false);

        bool shouldOpen = effectiveMode switch
        {
            OnScreenKeyboardActivationMode.Always => true,
            OnScreenKeyboardActivationMode.Manual => _open.Value,
            OnScreenKeyboardActivationMode.TouchOnly =>
                (origin == FocusOrigin.Pointer && lastWasTouch)
                || (origin == FocusOrigin.Programmatic && lastWasTouch)
                || (_open.Value && origin != FocusOrigin.Pointer),
            _ => false,
        };

        if (!shouldOpen)
        {
            if (_open.Value && origin == FocusOrigin.Pointer && !IsTouchLike(_lastPointerType))
            {
                _activeTarget = null;
                _validationMessage = null;
                SetOpenCore(false);
                ResetAvoidance();
                BumpRevision();
            }
            return;
        }

        _activeTarget = input;
        _activeOptions = opts;
        RefreshValidation(bump: false);
        SetOpenCore(true);
        BumpRevision();
        ScheduleAvoidanceCheck();
    }

    private void HandleAfterKeyDispatched(OnScreenKeyboardKey key)
    {
        RefreshValidation(bump: true);
        if (key.Kind == OnScreenKeyboardKeyKind.Enter && CloseOnEnter && _activeOptions.HideOnEnter && string.IsNullOrEmpty(_validationMessage))
        {
            Hide();
        }
    }

    private void RefreshValidation(bool bump)
    {
        string? nextError = null;
        if (_activeTarget is InputElement input)
        {
            string val = input.Value;
            nextError = CustomValidator is not null
                ? CustomValidator(input, val, _activeOptions)
                : OnScreenKeyboardInput.ValidateValue(val, _activeOptions, input.IsPassword);
        }

        bool changed = !string.Equals(_validationMessage, nextError, StringComparison.Ordinal);
        _validationMessage = nextError;
        if (bump || changed)
        {
            BumpRevision();
        }
    }

    private void ScheduleAvoidanceCheck()
    {
        if (Root is { } root)
        {
            root.RequestAfterLayout(() =>
            {
                if (IsMounted && _open.Value)
                {
                    UpdateAvoidance(root);
                }
            });
        }
    }

    private void UpdateAvoidance(UIRoot root)
    {
        if (AvoidanceMode == OnScreenKeyboardAvoidanceMode.None)
        {
            ResetAvoidance();
            return;
        }

        if (_activeTarget is not { IsAttached: true } target)
        {
            ResetAvoidance();
            return;
        }

        double viewportHeight = ResolveViewportHeight(root);
        if (!double.IsFinite(viewportHeight) || viewportHeight <= 0)
        {
            return;
        }

        double overlayHeight = _overlayRef.Current is { IsAttached: true } ov && ov.BoundingRect.IsFinite && ov.BoundingRect.Height > 1
            ? ov.BoundingRect.Height
            : DefaultFallbackKeyboardHeight;

        double clearance = double.IsFinite(AvoidancePadding) && AvoidancePadding >= 0 ? AvoidancePadding : 16.0;
        double keyboardTop = viewportHeight - overlayHeight;

        // First attempt ancestor scroll-into-view in Auto mode
        if (AvoidanceMode == OnScreenKeyboardAvoidanceMode.Auto)
        {
            var scroller = FindAncestorScrollController(target);
            if (scroller is not null)
            {
                var rect = target.GetBoundingClientRect();
                if (rect.IsFinite && rect.Bottom + clearance > keyboardTop)
                {
                    _ = scroller.ScrollIntoView(target, ScrollAlignment.Center);
                }
            }
        }

        // Compute unshifted target bottom to avoid oscillating shift feedback
        double currentShift = _avoidanceShift.Peek();
        var targetRect = target.GetBoundingClientRect();
        if (!targetRect.IsFinite)
        {
            return;
        }

        double unshiftedBottom = targetRect.Bottom + currentShift;
        double overlap = unshiftedBottom + clearance - keyboardTop;
        double desiredShift = overlap > 0 ? Math.Min(overlap, overlayHeight) : 0.0;

        if (Math.Abs(desiredShift - currentShift) > 0.5)
        {
            _avoidanceShift.Value = desiredShift;
        }
    }

    private void ResetAvoidance()
    {
        if (_avoidanceShift.Peek() != 0.0)
        {
            _avoidanceShift.Value = 0.0;
        }
    }

    private void SetOpenCore(bool next)
    {
        bool prev = _open.Value;
        _open.Set(next);
        if (prev != next)
        {
            VisibilityChanged?.Invoke(_activeTarget, next);
        }
    }

    private bool IsInsideHost(Element element)
        => _hostRef.Current is { IsAttached: true } host && host.IsInclusiveAncestorOf(element);

    private bool IsTouchLike(PointerType type)
        => type == PointerType.Touch || (IncludePenAsTouch && type == PointerType.Pen);

    private double ResolveViewportHeight(UIRoot root)
    {
        if (root.RootElement.BoundingRect.IsFinite && root.RootElement.BoundingRect.Height > 1)
        {
            return root.RootElement.BoundingRect.Height;
        }
        if (_hostRef.Current is { IsAttached: true } hostEl && hostEl.BoundingRect.IsFinite && hostEl.BoundingRect.Height > 1)
        {
            return hostEl.BoundingRect.Height;
        }
        return 0;
    }

    private static InputElement? FindEditableInput(Element start)
    {
        for (Element? cur = start; cur is not null; cur = cur.Parent)
        {
            if (cur is InputElement input && !input.ReadOnly && !input.IsDisabled)
            {
                return input;
            }
        }
        return null;
    }

    private static ScrollController? FindAncestorScrollController(Element start)
    {
        for (Element? cur = start.Parent; cur is not null; cur = cur.Parent)
        {
            if (cur.ScrollController is { } sc)
            {
                return sc;
            }
            if (string.Equals(cur.GetAttribute("data-slot"), "arc-osk-host", StringComparison.Ordinal))
            {
                break;
            }
        }
        return null;
    }

    private static string? FormatRangeHint(double? min, double? max, string? unit)
    {
        string suffix = string.IsNullOrEmpty(unit) ? "" : " " + unit;
        if (min.HasValue && max.HasValue)
        {
            return FormattableString.Invariant($"Range: {min.Value:0.####} – {max.Value:0.####}{suffix}");
        }
        if (min.HasValue)
        {
            return FormattableString.Invariant($"Min: {min.Value:0.####}{suffix}");
        }
        if (max.HasValue)
        {
            return FormattableString.Invariant($"Max: {max.Value:0.####}{suffix}");
        }
        return null;
    }

    private void BumpRevision()
    {
        _revision.Update(static v => unchecked(v + 1));
    }
}
