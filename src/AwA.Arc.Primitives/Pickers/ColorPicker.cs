using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UiColor = AwAUI.Color;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Full-fidelity Arc color picker ported 1:1 from official <c>TKCode.Arc/Pickers/ColorPicker</c>.
/// <para>
/// Features a 2D Saturation/Value color pad with spring-following draggable crosshair thumb, rubber-band
/// edge stretch, and keyboard arrow stepping (<c>Shift</c> for 10× coarse steps); spectrum Hue and optional
/// Alpha/Opacity sliders with crisp 5px checkerboard backdrop; <c>HEX</c>/<c>RGB</c>/<c>HSL</c>/<c>OKLCH</c>
/// format switcher with tolerant parser and Copy → Check button; live WCAG 2.1 contrast ratio readout
/// (<c>ColorPickerRatioText</c> + <c>AAA</c>/<c>AA</c>/<c>AA large</c>/<c>Fails</c> pill) against Light/Dark
/// or custom backgrounds; curated preset swatch row with active ring; optional saved swatches with reorder/delete;
/// and live OKLCH (L, C, H) readout.
/// </para>
/// <para>
/// All continuous visual surfaces (live preview chip/hex, 2D pad, Hue rail, Alpha rail, WCAG contrast row)
/// render on retained <see cref="DrawingSurface"/>s with cached gradients and pre-shaped glyph
/// <see cref="AwAUI.Text.TextLayout"/>s — strictly <b>0 per-frame DOM rebuilds</b> during 60/120Hz drags and
/// <b>0 idle timers</b> once settled or unmounted.
/// </para>
/// </summary>
public sealed partial class ColorPicker : Component
{
    private static readonly UiColor[] s_defaultSwatches =
    [
        ArcPalette.GetSeed(ArcAccentPreset.Neutral),
        ArcPalette.GetSeed(ArcAccentPreset.Violet),
        ArcPalette.GetSeed(ArcAccentPreset.Blue),
        ArcPalette.GetSeed(ArcAccentPreset.Green),
        ArcPalette.GetSeed(ArcAccentPreset.Amber),
        ArcPalette.GetSeed(ArcAccentPreset.Orange),
        ArcPalette.GetSeed(ArcAccentPreset.Coral),
        ArcPalette.GetSeed(ArcAccentPreset.Rose),
    ];

    private static readonly UiColor s_fallbackColor = ArcPalette.GetSeed(ArcAccentPreset.Blue);
    private static readonly UiColor s_darkContrastSurface = new(0.094f, 0.094f, 0.106f, 1f); // #18181B
    private static readonly string[] s_formatLabels = ["HEX", "RGB", "HSL", "OKLCH"];

    private ControllableState<UiColor> _color => field ??= new();
    private ControllableState<ColorPickerFormat> _format => field ??= new();
    private ControllableState<IReadOnlyList<ColorSwatch>> _savedSwatches => field ??= new();
    private State<string?> _draft => field ??= new((string?)null);
    private State<bool> _invalid => field ??= new(false);
    private State<bool> _copied => field ??= new(false);
    private State<bool> _contrastDarkToggle => field ??= new(false);

    private Ref<Element> _headerRef => field ??= new();
    private Ref<Element> _areaRef => field ??= new();
    private Ref<Element> _hueRef => field ??= new();
    private Ref<Element> _alphaRef => field ??= new();
    private Ref<Element> _contrastRef => field ??= new();

    private ColorPickerRenderer _renderer => field ??= new();
    private ColorPickerMotionState _motion => field ??= new();

    private ColorPickerHsva _hsva;
    private UiColor _lastSyncedColor;
    private bool _hasInitializedHsva;
    private ColorPickerFormat _activeFormat = ColorPickerFormat.Hex;
    private IReadOnlyList<ColorSwatch> _currentSavedSwatches = Array.Empty<ColorSwatch>();
    private ColorPickerPalette _palette;
    private UiColor _effectiveContrastBg = UiColor.White;

    private long _areaPointerId = -1;
    private long _huePointerId = -1;
    private long _alphaPointerId = -1;
    private bool _areaFocused;
    private bool _hueFocused;
    private bool _alphaFocused;

    private IDisposable? _motionTimer;
    private Action? _frameTick;
    private IDisposable? _copyTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

    private Action<DrawingSurfacePaintContext>? _drawHeaderDelegate;
    private Action<DrawingSurfacePaintContext>? _drawAreaDelegate;
    private Action<DrawingSurfacePaintContext>? _drawHueDelegate;
    private Action<DrawingSurfacePaintContext>? _drawAlphaDelegate;
    private Action<DrawingSurfacePaintContext>? _drawContrastDelegate;

    private int _paintVersion;
    private int _buildCount;
    private int _paintCount;

    // ---- Public API (100% backward compatible + 1:1 TKCode.Arc fidelity) ----------------------

    /// <summary>Controlled selected color. Leave null for uncontrolled mode.</summary>
    public UiColor? Color { get; set; }

    /// <summary>Initial color when uncontrolled.</summary>
    public UiColor? DefaultColor { get; set; }

    /// <summary>Callback invoked when the selected color changes.</summary>
    public Action<UiColor>? ColorChanged { get; set; }

    /// <summary>Optional custom preset swatch palette; defaults to Arc's eight accent presets.</summary>
    public IReadOnlyList<UiColor>? Swatches { get; set; }

    /// <summary>When true (default), displays live OKLCH lightness, chroma, and hue values.</summary>
    public bool ShowOklchInfo { get; set; } = true;

    /// <summary>Controlled value field format (<c>HEX</c>, <c>RGB</c>, <c>HSL</c>, <c>OKLCH</c>).</summary>
    public ColorPickerFormat? Format { get; set; }

    /// <summary>Initial value field format when uncontrolled (default <see cref="ColorPickerFormat.Hex"/>).</summary>
    public ColorPickerFormat DefaultFormat { get; set; } = ColorPickerFormat.Hex;

    /// <summary>Callback invoked when the active format changes.</summary>
    public Action<ColorPickerFormat>? FormatChanged { get; set; }

    /// <summary>When true (default), displays the Alpha/Opacity slider with checkerboard backdrop.</summary>
    public bool ShowAlpha { get; set; } = true;

    /// <summary>When true (default), displays the live WCAG contrast sample, ratio readout, and AA/AAA grade pill.</summary>
    public bool ShowContrast { get; set; } = true;

    /// <summary>Optional explicit background color for WCAG contrast computation. When null, toggles between Light and Dark backgrounds.</summary>
    public UiColor? ContrastBackground { get; set; }

    /// <summary>Helper text next to the WCAG contrast ratio (default <c>"against background"</c>).</summary>
    public string AgainstBackgroundText { get; set; } = "against background";

    /// <summary>Validation error text shown when an invalid color string is submitted.</summary>
    public string InvalidColorText { get; set; } = "Enter a hex, RGB, HSL, or OKLCH color";

    /// <summary>Optional label displayed above the live hex readout in the header.</summary>
    public string? Label { get; set; }

    /// <summary>When true (default), displays the Copy → Check button next to the formatted value input.</summary>
    public bool ShowCopyButton { get; set; } = true;

    /// <summary>Optional callback invoked with the formatted color text when copied.</summary>
    public Action<string>? OnCopy { get; set; }

    /// <summary>When true (or when <see cref="SavedSwatches"/>/<see cref="SavedSwatchesChanged"/> is set), displays the saveable swatches row.</summary>
    public bool AllowSaveSwatches { get; set; }

    /// <summary>Controlled saved swatches list (newest first).</summary>
    public IReadOnlyList<ColorSwatch>? SavedSwatches { get; set; }

    /// <summary>Callback invoked when saved swatches are added, reordered, or removed.</summary>
    public Action<IReadOnlyList<ColorSwatch>>? SavedSwatchesChanged { get; set; }

    /// <summary>Maximum number of saved swatches (default 7, matching TKCode.Arc).</summary>
    public int MaxSwatches { get; set; } = 7;

    /// <summary>Optional per-instance motion level override (<see cref="ArcMotionLevel.Full"/>, <see cref="ArcMotionLevel.Reduced"/>, or <see cref="ArcMotionLevel.Off"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Additional HTML/ARIA attributes merged onto the root container.</summary>
    public AttributeDictionary? Rest { get; set; }

    // ---- Inspection Properties (1:1 TKCode.Arc + Perf Instrumentation) ------------------------

    /// <summary>Current color as upper-case CSS hex (<c>#RRGGBB</c> or <c>#RRGGBBAA</c> when translucent).</summary>
    public string HexValue => ColorPickerMath.ToHex(_hsva);

    /// <summary>Current color formatted in the active <see cref="ColorPickerFormat"/>.</summary>
    public string FormattedValue => ColorPickerMath.Format(_hsva, _activeFormat);

    /// <summary>WCAG 2.1 contrast ratio of the current color over the effective contrast background (1..21).</summary>
    public double ContrastRatio => ColorPickerMath.Contrast(_hsva, ColorPickerMath.Rgba(_effectiveContrastBg));

    /// <summary>WCAG grade of <see cref="ContrastRatio"/>: <c>"AAA"</c>, <c>"AA"</c>, <c>"AA large"</c>, or <c>"Fails"</c>.</summary>
    public string ContrastGrade => ColorPickerMath.Level(ContrastRatio);

    /// <summary>Whether the value input currently has an invalid draft error.</summary>
    public bool IsInputInvalid => _invalid.Peek();

    internal int BuildCount => _buildCount;
    internal int PaintCount => _paintCount;
    internal bool IsMotionRunning => _motionTimer is not null;
    internal bool IsDragging => _motion.IsAnyDragging;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.MotionLevel;

    protected override void OnUnmount()
    {
        StopMotionLoop();
        _copyTimer?.Dispose();
        _copyTimer = null;

        if (_motion.AreaActive && _areaPointerId >= 0) _areaRef.Current?.ReleasePointerCapture(_areaPointerId);
        if (_motion.HueActive && _huePointerId >= 0) _hueRef.Current?.ReleasePointerCapture(_huePointerId);
        if (_motion.AlphaActive && _alphaPointerId >= 0) _alphaRef.Current?.ReleasePointerCapture(_alphaPointerId);

        _motion.AreaActive = false;
        _motion.HueActive = false;
        _motion.AlphaActive = false;
        _areaPointerId = -1;
        _huePointerId = -1;
        _alphaPointerId = -1;
    }

    protected override Node Build()
    {
        _buildCount++;

        var tokens = ArcThemeManager.Tokens;
        _palette = ColorPickerPalette.Resolve(tokens);

        var current = _color.Sync(Color, DefaultColor ?? s_fallbackColor, ColorChanged);
        var activeFormat = _format.Sync(Format, DefaultFormat, FormatChanged);
        _activeFormat = activeFormat;
        var saved = _savedSwatches.Sync(SavedSwatches, Array.Empty<ColorSwatch>(), SavedSwatchesChanged);
        _currentSavedSwatches = saved;

        _effectiveContrastBg = ContrastBackground ?? (_contrastDarkToggle.Value ? s_darkContrastSurface : UiColor.White);

        if (!_hasInitializedHsva)
        {
            _hasInitializedHsva = true;
            _lastSyncedColor = current;
            _hsva = ColorPickerMath.FromColor(current, 220.0);
            _motion.SnapAll(_hsva, ContrastRatio);
        }
        else if (!_motion.IsAnyDragging && !ColorPickerMath.ColorsClose(_lastSyncedColor, current))
        {
            _lastSyncedColor = current;
            _hsva = ColorPickerMath.FromColor(current, _hsva.H);
            bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
            _motion.SetTargets(_hsva, ContrastRatio, animate);
            if (animate && !_motion.IsSettled)
            {
                EnsureMotionLoop();
            }
            else if (!animate)
            {
                StopMotionLoop();
            }
        }
        else if (!_motion.IsAnyDragging)
        {
            // Contrast background or motion level may have changed without color changing
            bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
            _motion.SetTargets(_hsva, ContrastRatio, animate);
            if (animate && !_motion.IsSettled)
            {
                EnsureMotionLoop();
            }
            else if (!animate)
            {
                StopMotionLoop();
            }
        }

        _drawHeaderDelegate ??= DrawHeaderSurface;
        _drawAreaDelegate ??= DrawAreaSurface;
        _drawHueDelegate ??= DrawHueSurface;
        _drawAlphaDelegate ??= DrawAlphaSurface;
        _drawContrastDelegate ??= DrawContrastSurface;

        _paintVersion++;

        string formattedValue = ColorPickerMath.Format(_hsva, activeFormat);
        string inputValue = _draft.Value ?? formattedValue;
        bool isInvalid = _invalid.Value;
        bool isCopied = _copied.Value;
        var motionLevel = EffectiveMotionLevel;
        string transitionCls = motionLevel == ArcMotionLevel.Off ? "" : "transition-colors duration-150";

        var rootChildren = new NodeList(8);

        // 1. Live Preview Header (retained DrawingSurface: 32px chip over checkerboard + label + live hex)
        var headerSurface = new DrawingSurface(_drawHeaderDelegate)
        {
            Ref = _headerRef,
            Width = ColorPickerTokens.ContentWidth,
            Height = ColorPickerTokens.ChipDiameter,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            Role = Role.Image,
            AriaLabel = (string.IsNullOrEmpty(Label) ? "Selected color " : Label + " ") + HexValue,
            Class = "block w-full",
            Style = $"height: {ColorPickerTokens.ChipDiameter.ToString(CultureInfo.InvariantCulture)}px;",
        };
        headerSurface.Attributes["data-slot"] = "arc-color-header";
        rootChildren.Add(headerSurface);

        // 2. 2D Saturation/Value Color Pad (retained DrawingSurface)
        var areaSurface = new DrawingSurface(_drawAreaDelegate)
        {
            Ref = _areaRef,
            Width = ColorPickerTokens.ContentWidth,
            Height = ColorPickerTokens.AreaHeight,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            TabIndex = 0,
            Role = Role.Slider,
            AriaLabel = "Saturation and brightness",
            Class = "block w-full cursor-crosshair outline-none select-none",
            Style = $"height: {ColorPickerTokens.AreaHeight.ToString(CultureInfo.InvariantCulture)}px;",
            OnPointerDown = OnAreaPointerDown,
            OnPointerMove = OnAreaPointerMove,
            OnPointerUp = OnAreaPointerUp,
            OnPointerCancel = OnAreaPointerUp,
            OnKeyDown = OnAreaKeyDown,
            OnFocus = _ => { _areaFocused = true; InvalidateSurfaces(); },
            OnBlur = _ => { _areaFocused = false; InvalidateSurfaces(); },
        };
        areaSurface.Attributes["data-slot"] = "arc-color-pad";
        areaSurface.Attributes["aria-valuetext"] = string.Format(
            CultureInfo.InvariantCulture,
            "Saturation {0}%, brightness {1}%",
            Math.Round(_hsva.S * 100.0),
            Math.Round(_hsva.V * 100.0));
        rootChildren.Add(areaSurface);

        // 3. Hue Spectrum Slider (retained DrawingSurface)
        var hueSurface = new DrawingSurface(_drawHueDelegate)
        {
            Ref = _hueRef,
            Width = ColorPickerTokens.ContentWidth,
            Height = ColorPickerTokens.SliderHitHeight,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            TabIndex = 0,
            Role = Role.Slider,
            AriaLabel = "Hue",
            Class = "block w-full cursor-pointer outline-none select-none",
            Style = $"height: {ColorPickerTokens.SliderHitHeight.ToString(CultureInfo.InvariantCulture)}px;",
            OnPointerDown = OnHuePointerDown,
            OnPointerMove = OnHuePointerMove,
            OnPointerUp = OnHuePointerUp,
            OnPointerCancel = OnHuePointerUp,
            OnKeyDown = OnHueKeyDown,
            OnFocus = _ => { _hueFocused = true; InvalidateSurfaces(); },
            OnBlur = _ => { _hueFocused = false; InvalidateSurfaces(); },
        };
        hueSurface.Attributes["data-slot"] = "arc-color-hue";
        hueSurface.Attributes["aria-valuemin"] = "0";
        hueSurface.Attributes["aria-valuemax"] = "360";
        hueSurface.Attributes["aria-valuenow"] = Math.Round(_hsva.H).ToString(CultureInfo.InvariantCulture);
        rootChildren.Add(hueSurface);

        // 4. Optional Alpha/Opacity Slider (retained DrawingSurface)
        if (ShowAlpha)
        {
            var alphaSurface = new DrawingSurface(_drawAlphaDelegate)
            {
                Ref = _alphaRef,
                Width = ColorPickerTokens.ContentWidth,
                Height = ColorPickerTokens.SliderHitHeight,
                PaintVersion = _paintVersion,
                ClipToBounds = false,
                TabIndex = 0,
                Role = Role.Slider,
                AriaLabel = "Opacity",
                Class = "block w-full cursor-pointer outline-none select-none",
                Style = $"height: {ColorPickerTokens.SliderHitHeight.ToString(CultureInfo.InvariantCulture)}px;",
                OnPointerDown = OnAlphaPointerDown,
                OnPointerMove = OnAlphaPointerMove,
                OnPointerUp = OnAlphaPointerUp,
                OnPointerCancel = OnAlphaPointerUp,
                OnKeyDown = OnAlphaKeyDown,
                OnFocus = _ => { _alphaFocused = true; InvalidateSurfaces(); },
                OnBlur = _ => { _alphaFocused = false; InvalidateSurfaces(); },
            };
            alphaSurface.Attributes["data-slot"] = "arc-color-alpha";
            alphaSurface.Attributes["aria-valuemin"] = "0";
            alphaSurface.Attributes["aria-valuemax"] = "100";
            alphaSurface.Attributes["aria-valuenow"] = Math.Round(_hsva.A * 100.0).ToString(CultureInfo.InvariantCulture);
            rootChildren.Add(alphaSurface);
        }

        // 5. Format Switcher + Validated Value Input + Copy -> Check Button
        var formatBtn = new UIButton
        {
            AriaLabel = $"Format: {s_formatLabels[(int)activeFormat]}. Switch format",
            Class = ArcParts.Cn(
                "inline-flex h-full min-w-[54px] shrink-0 items-center justify-center border-r border-border-subtle px-2.5 text-[11px] font-semibold tracking-wider text-secondary hover:bg-surface-muted hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                transitionCls),
            OnClick = _ => CycleFormat(),
            Children = [new UIText(s_formatLabels[(int)activeFormat])],
        };
        formatBtn.Attributes["type"] = "button";
        formatBtn.Attributes["data-slot"] = "arc-color-format";
        formatBtn.Attributes["data-format"] = activeFormat.ToString().ToLowerInvariant();

        var valueInput = new UIInput
        {
            Value = inputValue,
            Placeholder = "#2F6BFF",
            AriaLabel = $"Color in {s_formatLabels[(int)activeFormat]}",
            Class = "h-full min-w-0 flex-1 bg-transparent px-2.5 font-mono text-xs text-foreground outline-none",
            OnInput = e =>
            {
                string text = e.Value ?? string.Empty;
                _draft.Value = text == formattedValue ? null : text;
                if (_invalid.Peek())
                {
                    _invalid.Value = false;
                }
                if (ColorPickerMath.Parse(text, _hsva.H) is { } liveParsed)
                {
                    CommitHsva(liveParsed, clearDraft: false, updateDomState: true);
                }
            },
            OnKeyDown = e =>
            {
                if (e.Key == "Escape" && _draft.Peek() is not null)
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    _draft.Value = null;
                    _invalid.Value = false;
                }
            },
            OnSubmit = e =>
            {
                SubmitDraftText(e.Value);
            },
            OnBlur = _ =>
            {
                if (_draft.Peek() is { } pending)
                {
                    if (!SubmitDraftText(pending))
                    {
                        _draft.Value = null;
                        _invalid.Value = false;
                    }
                }
            },
        };
        valueInput.Attributes["data-slot"] = "arc-color-input";

        var fieldChildren = new NodeList(3) { formatBtn, valueInput };
        if (ShowCopyButton)
        {
            var copyBtn = new UIButton
            {
                AriaLabel = isCopied ? "Copied color" : "Copy color value",
                Class = ArcParts.Cn(
                    "inline-flex size-8 mr-1 shrink-0 items-center justify-center rounded-[10px] text-secondary hover:bg-surface-muted hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                    isCopied ? "text-success" : null,
                    transitionCls),
                OnClick = _ => CopyFormattedValue(),
                Children =
                [
                    ArcParts.Glyph(
                        isCopied ? ArcIcons.Check : ArcIcons.Copy,
                        "size-3.5 pointer-events-none"),
                ],
            };
            copyBtn.Attributes["type"] = "button";
            copyBtn.Attributes["data-slot"] = "arc-color-copy";
            copyBtn.Attributes["data-copied"] = isCopied ? "true" : "false";
            fieldChildren.Add(copyBtn);
        }

        var fieldRow = new Div
        {
            Class = ArcParts.Cn(
                "flex h-[40px] items-center overflow-hidden rounded-[14px] border bg-surface-muted/60",
                isInvalid ? "border-danger ring-1 ring-danger/40" : "border-border focus-within:border-accent"),
            Children = fieldChildren,
        };
        fieldRow.Attributes["data-slot"] = "arc-color-field";
        if (isInvalid)
        {
            fieldRow.Attributes["data-invalid"] = "true";
        }
        rootChildren.Add(fieldRow);

        if (isInvalid)
        {
            var errorNode = new UIText(InvalidColorText)
            {
                Class = "px-1 -mt-1.5 text-[11px] font-medium text-danger",
            };
            errorNode.Attributes["data-slot"] = "arc-color-error";
            errorNode.Attributes["role"] = "alert";
            rootChildren.Add(errorNode);
        }

        // 6. Live WCAG Contrast Row (retained DrawingSurface + optional Light/Dark background toggle)
        if (ShowContrast)
        {
            var contrastSurface = new DrawingSurface(_drawContrastDelegate)
            {
                Ref = _contrastRef,
                Width = ContrastBackground is null ? ColorPickerTokens.ContentWidth - 32f : ColorPickerTokens.ContentWidth,
                Height = ColorPickerTokens.ContrastRowHeight,
                PaintVersion = _paintVersion,
                ClipToBounds = false,
                Role = Role.Image,
                AriaLabel = string.Format(
                    CultureInfo.InvariantCulture,
                    "Contrast {0:0.00} to 1, {1}",
                    ContrastRatio,
                    ContrastGrade == "Fails" ? "fails" : "passes " + ContrastGrade),
                Class = "block min-w-0 flex-1",
                Style = $"height: {ColorPickerTokens.ContrastRowHeight.ToString(CultureInfo.InvariantCulture)}px;",
            };
            contrastSurface.Attributes["data-slot"] = "arc-color-contrast";
            contrastSurface.Attributes["data-grade"] = ContrastGrade;

            var contrastChildren = new NodeList(2) { contrastSurface };
            if (ContrastBackground is null)
            {
                bool darkBg = _contrastDarkToggle.Value;
                var bgToggle = new UIButton
                {
                    AriaLabel = darkBg ? "Switch contrast background to light" : "Switch contrast background to dark",
                    Class = ArcParts.Cn(
                        "inline-flex size-7 shrink-0 items-center justify-center rounded-control border border-border-subtle bg-surface-muted/60 text-secondary hover:bg-surface-muted hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                        transitionCls),
                    OnClick = _ => _contrastDarkToggle.Value = !_contrastDarkToggle.Peek(),
                    Children = [ArcParts.Glyph(darkBg ? ArcIcons.Sun : ArcIcons.Moon, "size-3.5 pointer-events-none")],
                };
                bgToggle.Attributes["type"] = "button";
                bgToggle.Attributes["data-slot"] = "arc-color-contrast-bg-toggle";
                bgToggle.Attributes["data-contrast-bg"] = darkBg ? "dark" : "light";
                contrastChildren.Add(bgToggle);
            }

            var contrastWrap = new Div
            {
                Class = "flex items-center gap-1.5",
                Children = contrastChildren,
            };
            rootChildren.Add(contrastWrap);
        }

        // 7. Curated Preset Swatch Row (100% backward compatible with data-slot="arc-color-swatch")
        var paletteSwatches = Swatches is { Count: > 0 } custom ? custom : s_defaultSwatches;
        var swatchButtons = new NodeList(paletteSwatches.Count);
        for (int i = 0; i < paletteSwatches.Count; i++)
        {
            var swatch = paletteSwatches[i];
            string swatchHex = ColorPickerMath.ToHex(swatch);
            bool isSelected = ColorPickerMath.ColorsClose(swatch, current);
            bool lightIcon = Oklch.Contrast(UiColor.White, swatch) >= 4.5;

            var btnChildren = new NodeList();
            if (isSelected)
            {
                btnChildren.Add(ArcParts.Glyph(
                    ArcIcons.Check,
                    ArcParts.Cn("size-3.5 pointer-events-none", lightIcon ? "text-white" : "text-black")));
            }

            var captured = swatch;
            var btn = new UIButton
            {
                Key = "swatch-" + i.ToString(CultureInfo.InvariantCulture),
                AriaLabel = "Select color " + swatchHex,
                Class = ArcParts.Cn(
                    "flex size-7 items-center justify-center rounded-pill border border-border outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                    motionLevel == ArcMotionLevel.Full ? "transition-transform hover:scale-110" : transitionCls,
                    isSelected ? "ring-2 ring-focus-ring ring-offset-2" : null),
                Style = "background-color: " + swatchHex + ";",
                OnClick = _ =>
                {
                    _draft.Value = null;
                    _invalid.Value = false;
                    var nextHsva = ColorPickerMath.FromColor(captured, _hsva.H);
                    CommitHsva(nextHsva, clearDraft: true, updateDomState: true);
                },
                Children = btnChildren,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-color-swatch";
            if (isSelected)
            {
                btn.Attributes["data-selected"] = "true";
            }
            swatchButtons.Add(btn);
        }

        var swatchesGroup = new Div
        {
            Role = Role.Group,
            AriaLabel = "Color swatches",
            Class = "flex flex-wrap items-center gap-2",
            Children = swatchButtons,
        };
        swatchesGroup.Attributes["data-slot"] = "arc-color-swatches";
        rootChildren.Add(swatchesGroup);

        // 8. Optional Saved Swatches Row (1:1 TKCode.Arc dashed "+" save + reorder/delete)
        if (AllowSaveSwatches || SavedSwatches is not null || SavedSwatchesChanged is not null)
        {
            var savedNodes = new NodeList(saved.Count + 1);
            var addBtn = new UIButton
            {
                Key = "save-swatch-btn",
                AriaLabel = "Save " + HexValue,
                Class = ArcParts.Cn(
                    "flex size-[30px] shrink-0 items-center justify-center rounded-pill border border-dashed border-border-strong text-secondary hover:border-foreground hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                    transitionCls),
                OnClick = _ => SaveCurrentSwatch(),
                Children = [ArcParts.Glyph(ArcIcons.Plus, "size-3.5 pointer-events-none")],
            };
            addBtn.Attributes["type"] = "button";
            addBtn.Attributes["data-slot"] = "arc-color-save-swatch";
            savedNodes.Add(addBtn);

            for (int i = 0; i < saved.Count; i++)
            {
                var item = saved[i];
                int idx = i;
                string itemHex = ColorPickerMath.ToHex(item.Color);
                bool isCurrent = string.Equals(itemHex, HexValue, StringComparison.OrdinalIgnoreCase);

                var sBtn = new UIButton
                {
                    Key = "saved-" + item.Id,
                    AriaLabel = $"{itemHex}. Alt and arrow keys to move, Delete to remove",
                    Class = ArcParts.Cn(
                        "flex size-[30px] shrink-0 items-center justify-center rounded-pill border border-border outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                        isCurrent ? "ring-2 ring-focus-ring ring-offset-1" : null),
                    Style = "background-color: " + itemHex + ";",
                    OnClick = _ =>
                    {
                        var parsed = ColorPickerMath.FromColor(item.Color, _hsva.H);
                        CommitHsva(parsed, clearDraft: true, updateDomState: true);
                    },
                    OnKeyDown = e =>
                    {
                        if (e.Key is "Delete" or "Backspace")
                        {
                            e.PreventDefault();
                            RemoveSavedSwatch(item.Id);
                        }
                        else if (e.Modifiers.HasFlag(KeyModifiers.Alt) && e.Key == "ArrowLeft")
                        {
                            e.PreventDefault();
                            MoveSavedSwatch(idx, idx - 1);
                        }
                        else if (e.Modifiers.HasFlag(KeyModifiers.Alt) && e.Key == "ArrowRight")
                        {
                            e.PreventDefault();
                            MoveSavedSwatch(idx, idx + 1);
                        }
                    },
                };
                sBtn.Attributes["type"] = "button";
                sBtn.Attributes["data-slot"] = "arc-color-saved-swatch";
                if (isCurrent)
                {
                    sBtn.Attributes["data-selected"] = "true";
                }
                savedNodes.Add(sBtn);
            }

            var savedRow = new Div
            {
                Role = Role.Group,
                AriaLabel = "Saved swatches",
                Class = "flex flex-wrap items-center gap-1.5 border-t border-border-subtle pt-2.5",
                Children = savedNodes,
            };
            savedRow.Attributes["data-slot"] = "arc-color-saved-row";
            rootChildren.Add(savedRow);
        }

        // 9. Optional OKLCH (L, C, H) Readout (100% backward compatible when ShowOklchInfo == true)
        if (ShowOklchInfo)
        {
            var (l, c, h) = ColorPickerMath.RgbToOklch(ColorPickerMath.HsvToRgb(_hsva), _hsva.H);
            var oklchStrip = new Div
            {
                Class = "flex items-center justify-between gap-2 rounded-control border border-border-subtle bg-surface-muted px-3 py-2 text-xs tabular-nums",
                Children =
                [
                    new UIText("OKLCH") { Class = "font-semibold text-muted" },
                    new Div
                    {
                        Class = "flex items-center gap-3 font-mono text-secondary",
                        Children =
                        [
                            new UIText(string.Format(CultureInfo.InvariantCulture, "L {0:0.00}", l)),
                            new UIText(string.Format(CultureInfo.InvariantCulture, "C {0:0.000}", c)),
                            new UIText(string.Format(CultureInfo.InvariantCulture, "H {0:0}°", h)),
                        ],
                    },
                ],
            };
            oklchStrip.Attributes["data-slot"] = "arc-color-oklch";
            rootChildren.Add(oklchStrip);
        }

        var root = ArcParts.Style(
            new Div { Children = rootChildren },
            "arc-color-picker",
            "flex w-[304px] flex-col gap-3 rounded-panel border border-border bg-surface p-[15px] shadow-resting",
            Class,
            Rest);
        return root;
    }

    // ---- DrawingSurface Paint Callbacks -------------------------------------------------------

    private void DrawHeaderSurface(DrawingSurfacePaintContext ctx)
    {
        _paintCount++;
        _renderer.DrawPreviewHeader(ctx, _hsva, Label, in _palette);
    }

    private void DrawAreaSurface(DrawingSurfacePaintContext ctx)
    {
        _paintCount++;
        _renderer.DrawAreaPad(ctx, _hsva, _motion, in _palette, _areaFocused);
    }

    private void DrawHueSurface(DrawingSurfacePaintContext ctx)
    {
        _paintCount++;
        _renderer.DrawHueSlider(ctx, _hsva, _motion, in _palette, _hueFocused);
    }

    private void DrawAlphaSurface(DrawingSurfacePaintContext ctx)
    {
        _paintCount++;
        _renderer.DrawAlphaSlider(ctx, _hsva, _motion, in _palette, _alphaFocused);
    }

    private void DrawContrastSurface(DrawingSurfacePaintContext ctx)
    {
        _paintCount++;
        _renderer.DrawContrastRow(ctx, _hsva, _motion, _effectiveContrastBg, AgainstBackgroundText, in _palette);
    }

    private void InvalidateSurfaces()
    {
        if (_headerRef.Current is DrawingSurfaceElement h) h.InvalidatePaint();
        if (_areaRef.Current is DrawingSurfaceElement a) a.InvalidatePaint();
        if (_hueRef.Current is DrawingSurfaceElement hu) hu.InvalidatePaint();
        if (_alphaRef.Current is DrawingSurfaceElement al) al.InvalidatePaint();
        if (_contrastRef.Current is DrawingSurfaceElement co) co.InvalidatePaint();
    }

    // ---- Motion Loop (Zero Idle Timers) -------------------------------------------------------

    private void EnsureMotionLoop()
    {
        if (_motionTimer is not null) return;
        if (EffectiveMotionLevel != ArcMotionLevel.Full || _motion.IsSettled) return;
        var clock = Root?.Clock;
        if (clock is null)
        {
            _motion.SnapAll(_hsva, ContrastRatio);
            InvalidateSurfaces();
            return;
        }
        _hasLastTickTime = false;
        _motionTimer = clock.ScheduleFrame(_frameTick ??= OnMotionTick);
    }

    private void StopMotionLoop()
    {
        _motionTimer?.Dispose();
        _motionTimer = null;
        _hasLastTickTime = false;
    }

    private void OnMotionTick()
    {
        _motionTimer = null;
        if (!IsMounted)
        {
            _hasLastTickTime = false;
            return;
        }
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _motion.SnapAll(_hsva, ContrastRatio);
            StopMotionLoop();
            InvalidateSurfaces();
            return;
        }

        double dt = 1.0 / 60.0;
        if (Root?.Clock is { } clock)
        {
            var now = clock.Now;
            if (_hasLastTickTime)
            {
                double elapsed = (now - _lastTickTime).TotalSeconds;
                if (elapsed > 0.0005 && elapsed < 0.25)
                {
                    dt = elapsed;
                }
            }
            _lastTickTime = now;
            _hasLastTickTime = true;
        }

        bool stillMoving = _motion.Step(dt);
        InvalidateSurfaces();
        if (stillMoving && Root?.Clock is { } nextClock && IsMounted)
        {
            _motionTimer = nextClock.ScheduleFrame(_frameTick ??= OnMotionTick);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    // ---- Color Commit & Zero-DOM-Rebuild Drag Pipeline ----------------------------------------

    private void CommitHsva(ColorPickerHsva next, bool clearDraft, bool updateDomState)
    {
        _hsva = next;
        var color = ColorPickerMath.ToColor(next);
        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        _motion.SetTargets(_hsva, ContrastRatio, animate);

        if (animate && !_motion.IsSettled)
        {
            EnsureMotionLoop();
        }
        else if (!animate)
        {
            StopMotionLoop();
        }

        InvalidateSurfaces();

        if (updateDomState)
        {
            _lastSyncedColor = color;
            if (clearDraft && _draft.Peek() is not null)
            {
                _draft.Value = null;
            }
            if (_invalid.Peek())
            {
                _invalid.Value = false;
            }
            _color.Set(color);
        }
        else
        {
            // Zero-DOM-rebuild drag path: emit ColorChanged only if quantized color changed,
            // without mutating internal State<T> until PointerUp!
            if (!ColorPickerMath.ColorsClose(_lastSyncedColor, color))
            {
                _lastSyncedColor = color;
                ColorChanged?.Invoke(color);
            }
        }
    }

    private void FinalizeDragCommit()
    {
        var color = ColorPickerMath.ToColor(_hsva);
        _lastSyncedColor = color;
        if (_draft.Peek() is not null)
        {
            _draft.Value = null;
        }
        if (_invalid.Peek())
        {
            _invalid.Value = false;
        }
        // Single commit on PointerUp to sync DOM input text, swatch ring, and OKLCH readout.
        _color.Set(color);
    }

    // ---- 2D Area Pad Pointer & Keyboard -------------------------------------------------------

    private void OnAreaPointerDown(PointerEvent e)
    {
        if (_areaRef.Current is not { } el) return;
        e.StopPropagation();
        _motion.AreaActive = true;
        _areaPointerId = e.PointerId;
        el.SetPointerCapture(e.PointerId);
        ApplyAreaPointer(e.Position, el);
    }

    private void OnAreaPointerMove(PointerEvent e)
    {
        if (!_motion.AreaActive || _areaRef.Current is not { } el) return;
        e.StopPropagation();
        ApplyAreaPointer(e.Position, el);
    }

    private void OnAreaPointerUp(PointerEvent e)
    {
        if (!_motion.AreaActive) return;
        _motion.AreaActive = false;
        _motion.AreaOverflowX = 0.0;
        _motion.AreaOverflowY = 0.0;
        _areaRef.Current?.ReleasePointerCapture(e.PointerId);
        _areaPointerId = -1;
        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        _motion.SetTargets(_hsva, ContrastRatio, animate);
        if (animate && !_motion.IsSettled) EnsureMotionLoop();
        InvalidateSurfaces();
        FinalizeDragCommit();
    }

    private void ApplyAreaPointer(Point pos, Element el)
    {
        var rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f || rect.Height <= 0f) return;

        double rawX = (pos.X - rect.Left) / rect.Width;
        double rawY = (pos.Y - rect.Top) / rect.Height;
        double sx = Math.Clamp(rawX, 0.0, 1.0);
        double sy = Math.Clamp(rawY, 0.0, 1.0);

        bool full = EffectiveMotionLevel == ArcMotionLevel.Full;
        _motion.AreaOverflowX = full ? RubberBand.Apply((rawX - sx) * rect.Width, ColorPickerTokens.Stretch) : 0.0;
        _motion.AreaOverflowY = full ? RubberBand.Apply((rawY - sy) * rect.Height, ColorPickerTokens.Stretch) : 0.0;

        CommitHsva(_hsva with { S = sx, V = 1.0 - sy }, clearDraft: false, updateDomState: false);
    }

    private void OnAreaKeyDown(KeyEvent e)
    {
        bool big = e.Modifiers.HasFlag(KeyModifiers.Shift) || e.Key is "PageUp" or "PageDown";
        double step = big ? 0.10 : 0.01;
        double dx = 0.0, dy = 0.0;
        switch (e.Key)
        {
            case "ArrowRight": dx = step; break;
            case "ArrowLeft": dx = -step; break;
            case "ArrowUp": dy = -step; break;
            case "ArrowDown": dy = step; break;
            case "PageUp": dx = 0.10; break;
            case "PageDown": dx = -0.10; break;
            default: return;
        }
        e.PreventDefault();
        double curY = 1.0 - _hsva.V;
        double nextX = Math.Clamp(_hsva.S + dx, 0.0, 1.0);
        double nextY = Math.Clamp(curY + dy, 0.0, 1.0);
        if (Math.Abs(nextX - _hsva.S) < 1e-9 && Math.Abs(nextY - curY) < 1e-9)
        {
            bool full = EffectiveMotionLevel == ArcMotionLevel.Full;
            _motion.KickArea(Math.Sign(dx), Math.Sign(dy), full);
            if (full) EnsureMotionLoop();
            return;
        }
        CommitHsva(_hsva with { S = nextX, V = 1.0 - nextY }, clearDraft: true, updateDomState: true);
    }

    // ---- Hue Slider Pointer & Keyboard --------------------------------------------------------

    private void OnHuePointerDown(PointerEvent e)
    {
        if (_hueRef.Current is not { } el) return;
        e.StopPropagation();
        _motion.HueActive = true;
        _huePointerId = e.PointerId;
        el.SetPointerCapture(e.PointerId);
        ApplyHuePointer(e.Position, el);
    }

    private void OnHuePointerMove(PointerEvent e)
    {
        if (!_motion.HueActive || _hueRef.Current is not { } el) return;
        e.StopPropagation();
        ApplyHuePointer(e.Position, el);
    }

    private void OnHuePointerUp(PointerEvent e)
    {
        if (!_motion.HueActive) return;
        _motion.HueActive = false;
        _motion.HueOverflowX = 0.0;
        _hueRef.Current?.ReleasePointerCapture(e.PointerId);
        _huePointerId = -1;
        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        _motion.SetTargets(_hsva, ContrastRatio, animate);
        if (animate && !_motion.IsSettled) EnsureMotionLoop();
        InvalidateSurfaces();
        FinalizeDragCommit();
    }

    private void ApplyHuePointer(Point pos, Element el)
    {
        var rect = el.GetBoundingClientRect();
        float travel = rect.Width - ColorPickerTokens.TrackEnd * 2f;
        if (travel <= 0f) return;

        double raw = (pos.X - rect.Left - ColorPickerTokens.TrackEnd) / travel;
        double clamped = Math.Clamp(raw, 0.0, 1.0);
        bool full = EffectiveMotionLevel == ArcMotionLevel.Full;
        _motion.HueOverflowX = full ? RubberBand.Apply((raw - clamped) * travel, ColorPickerTokens.Stretch) : 0.0;

        double hue = Math.Clamp(clamped * 360.0, 0.0, 359.9);
        CommitHsva(_hsva with { H = hue }, clearDraft: false, updateDomState: false);
    }

    private void OnHueKeyDown(KeyEvent e)
    {
        bool big = e.Modifiers.HasFlag(KeyModifiers.Shift) || e.Key is "PageUp" or "PageDown";
        double step = big ? 10.0 : 1.0;
        double? absolute = null;
        double delta = 0.0;
        switch (e.Key)
        {
            case "Home": absolute = 0.0; break;
            case "End": absolute = 359.9; break;
            case "ArrowRight":
            case "ArrowUp": delta = step; break;
            case "ArrowLeft":
            case "ArrowDown": delta = -step; break;
            case "PageUp": delta = 10.0; break;
            case "PageDown": delta = -10.0; break;
            default: return;
        }
        e.PreventDefault();
        double next = absolute ?? Math.Clamp(_hsva.H + delta, 0.0, 359.9);
        if (Math.Abs(next - _hsva.H) < 1e-6 && absolute is null)
        {
            bool full = EffectiveMotionLevel == ArcMotionLevel.Full;
            _motion.KickHue(Math.Sign(delta), full);
            if (full) EnsureMotionLoop();
            return;
        }
        CommitHsva(_hsva with { H = next }, clearDraft: true, updateDomState: true);
    }

    // ---- Alpha Slider Pointer & Keyboard ------------------------------------------------------

    private void OnAlphaPointerDown(PointerEvent e)
    {
        if (_alphaRef.Current is not { } el) return;
        e.StopPropagation();
        _motion.AlphaActive = true;
        _alphaPointerId = e.PointerId;
        el.SetPointerCapture(e.PointerId);
        ApplyAlphaPointer(e.Position, el);
    }

    private void OnAlphaPointerMove(PointerEvent e)
    {
        if (!_motion.AlphaActive || _alphaRef.Current is not { } el) return;
        e.StopPropagation();
        ApplyAlphaPointer(e.Position, el);
    }

    private void OnAlphaPointerUp(PointerEvent e)
    {
        if (!_motion.AlphaActive) return;
        _motion.AlphaActive = false;
        _motion.AlphaOverflowX = 0.0;
        _alphaRef.Current?.ReleasePointerCapture(e.PointerId);
        _alphaPointerId = -1;
        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        _motion.SetTargets(_hsva, ContrastRatio, animate);
        if (animate && !_motion.IsSettled) EnsureMotionLoop();
        InvalidateSurfaces();
        FinalizeDragCommit();
    }

    private void ApplyAlphaPointer(Point pos, Element el)
    {
        var rect = el.GetBoundingClientRect();
        float travel = rect.Width - ColorPickerTokens.TrackEnd * 2f;
        if (travel <= 0f) return;

        double raw = (pos.X - rect.Left - ColorPickerTokens.TrackEnd) / travel;
        double clamped = Math.Clamp(raw, 0.0, 1.0);
        bool full = EffectiveMotionLevel == ArcMotionLevel.Full;
        _motion.AlphaOverflowX = full ? RubberBand.Apply((raw - clamped) * travel, ColorPickerTokens.Stretch) : 0.0;

        CommitHsva(_hsva with { A = clamped }, clearDraft: false, updateDomState: false);
    }

    private void OnAlphaKeyDown(KeyEvent e)
    {
        bool big = e.Modifiers.HasFlag(KeyModifiers.Shift) || e.Key is "PageUp" or "PageDown";
        double step = big ? 0.10 : 0.01;
        double? absolute = null;
        double delta = 0.0;
        switch (e.Key)
        {
            case "Home": absolute = 0.0; break;
            case "End": absolute = 1.0; break;
            case "ArrowRight":
            case "ArrowUp": delta = step; break;
            case "ArrowLeft":
            case "ArrowDown": delta = -step; break;
            case "PageUp": delta = 0.10; break;
            case "PageDown": delta = -0.10; break;
            default: return;
        }
        e.PreventDefault();
        double next = absolute ?? Math.Clamp(_hsva.A + delta, 0.0, 1.0);
        if (Math.Abs(next - _hsva.A) < 1e-6 && absolute is null)
        {
            bool full = EffectiveMotionLevel == ArcMotionLevel.Full;
            _motion.KickAlpha(Math.Sign(delta), full);
            if (full) EnsureMotionLoop();
            return;
        }
        CommitHsva(_hsva with { A = next }, clearDraft: true, updateDomState: true);
    }

    // ---- Format, Draft Validation, Copy & Saved Swatches --------------------------------------

    private void CycleFormat()
    {
        var next = (ColorPickerFormat)(((int)_activeFormat + 1) % 4);
        _activeFormat = next;
        _draft.Value = null;
        _invalid.Value = false;
        _format.Set(next);
    }

    private bool SubmitDraftText(string? raw)
    {
        if (ColorPickerMath.Parse(raw, _hsva.H) is not { } parsed)
        {
            _invalid.Value = true;
            return false;
        }
        _draft.Value = null;
        _invalid.Value = false;
        CommitHsva(parsed, clearDraft: true, updateDomState: true);
        return true;
    }

    private void CopyFormattedValue()
    {
        string text = FormattedValue;
        if (Root?.Input.Clipboard is { } clipboard)
        {
            _ = clipboard.SetTextAsync(text);
        }
        OnCopy?.Invoke(text);
        _copied.Value = true;

        _copyTimer?.Dispose();
        _copyTimer = null;
        if (Root?.Clock is { } clock)
        {
            _copyTimer = clock.Schedule(TimeSpan.FromMilliseconds(1400), () =>
            {
                _copyTimer = null;
                if (IsMounted)
                {
                    _copied.Value = false;
                }
            });
        }
    }

    private void SaveCurrentSwatch()
    {
        int cap = Math.Max(0, MaxSwatches);
        var currentList = _currentSavedSwatches;
        var next = new List<ColorSwatch>(Math.Min(cap, currentList.Count + 1));
        if (cap > 0)
        {
            next.Add(ColorSwatch.Create(ColorPickerMath.ToColor(_hsva)));
            for (int i = 0; i < currentList.Count && next.Count < cap; i++)
            {
                next.Add(currentList[i]);
            }
        }
        _currentSavedSwatches = next;
        _savedSwatches.Set(next);
    }

    private void MoveSavedSwatch(int from, int to)
    {
        var currentList = _currentSavedSwatches;
        if (from < 0 || from >= currentList.Count || to < 0 || to >= currentList.Count || from == to)
        {
            return;
        }
        var next = new List<ColorSwatch>(currentList);
        var item = next[from];
        next.RemoveAt(from);
        next.Insert(to, item);
        _currentSavedSwatches = next;
        _savedSwatches.Set(next);
    }

    private void RemoveSavedSwatch(string id)
    {
        var currentList = _currentSavedSwatches;
        var next = new List<ColorSwatch>(currentList.Count);
        for (int i = 0; i < currentList.Count; i++)
        {
            if (!string.Equals(currentList[i].Id, id, StringComparison.Ordinal))
            {
                next.Add(currentList[i]);
            }
        }
        _currentSavedSwatches = next;
        _savedSwatches.Set(next);
    }
}
