using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using ArcSwitch = AwA.Arc.Switch;
using UIButton = AwAUI.UI.Button;
using UIPortal = AwAUI.UI.Portal;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// A stack of nested modal sheets for short drill-down flows (settings, filters, account details): each level opens
/// on top of the last while levels below scale down by 5%, darken, and keep a strip of their top edge in view
/// (10 px for bottom sheets, 14 px for centered dialogs). Below <see cref="Breakpoint"/> levels are bottom sheets
/// with a grabber that can be dragged or flicked down to close with iOS rubber-band overshoot; at or above it they
/// become 440 px centered dialogs.
/// </summary>
public sealed partial class SheetStack : Component
{
    private const double FrameIntervalMs = 16.0;
    private const double DefaultStandaloneHeight = 520.0;
    private const double DefaultFallbackWidth = 520.0;
    private const double DefaultFallbackHeight = 520.0;

    private sealed class SheetEntry
    {
        public SheetEntry(SheetStackSheet sheet)
        {
            Sheet = sheet;
        }

        public SheetStackSheet Sheet;
        public readonly Ref<Element> WrapRef = new();
        public readonly Ref<Element> DimRef = new();
        public readonly Ref<Element> BodyRef = new();
        public readonly ScrollController ScrollController = new();

        public bool Exiting;
        public bool Measured;
        public bool PendingEnter;
        public bool SnapOnMeasure;
        public int Index;
        public double Natural;

        public SheetStackSpring Y = new(0.0, 0.1, 5.0);
        public SheetStackSpring Height = new(0.0, 0.1, 5.0);
        public SheetStackSpring Depth = new(0.0, 0.0005, 0.005);
        public SheetStackTween Fade = new(1.0);

        public Element? Opener;

        // Cached style strings to prevent redundant layout invalidation in LayoutCompleted.
        public string? LastLeft;
        public string? LastTop;
        public string? LastWidth;
        public string? LastMaxHeight;
        public string? LastHeight;
        public string? LastTransform;
        public string? LastOpacity;
        public string? LastPointerEvents;
        public string? LastZIndex;
        public string? LastDimOpacity;
    }

    // State bumped ONLY on structural transitions (sheet mount/unmount, mode switch, default standalone toggles).
    // NEVER mutated inside the 60fps animation frame loop (zero per-frame DOM rebuilds).
    private readonly State<int> _mountRev = new(0);

    // Standalone default preview state (used only when Sheets is null).
    private readonly State<string> _standaloneAvatarId = new(SheetStackSamples.DefaultAvatar.Id);
    private readonly State<string> _standaloneName = new(SheetStackSamples.Name);
    private readonly State<string> _standaloneRole = new(SheetStackSamples.Role);
    private readonly State<bool> _standaloneOffline = new(true);
    private readonly State<bool> _standaloneSpellCheck = new(false);

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _layerRef = new();
    private readonly Ref<Element> _scrimRef = new();

    private readonly List<SheetEntry> _entries = new();
    private readonly SheetStackDragModel _dragModel = new();

    private IReadOnlyList<SheetStackSheet> _resolvedSheets = Array.Empty<SheetStackSheet>();
    private string[] _current = Array.Empty<string>();
    private string[]? _lastControlledStack;
    private bool _initialized;
    private bool _readyNotified;
    private bool _layoutHooked;
    private bool _dialog;
    private bool _modeEvaluated;
    private Size _hostSize = new((float)DefaultFallbackWidth, (float)DefaultFallbackHeight);
    private SheetStackMetrics _metrics = SheetStackMetrics.Default;

    private SheetStackSpring _reference = new(0.0, 0.05, 1.0);
    private SheetStackTween _scrimFade = new(0.0);
    private bool _referenceValid;
    private bool _linked;
    private double _scrimOpacity;

    // Active drag tracking.
    private long _activePointerId = -1;
    private PointerType _activePointerType = PointerType.Mouse;
    private bool _pressInBody;
    private bool _dragRejected;
    private double _dragBase;
    private SheetEntry? _dragEntry;

    // Frame loop state.
    private IDisposable? _animTimer;
    private TimeSpan _lastFrameTime;
    private bool _hasLastFrameTime;

    /// <summary>The declared levels the stack can open, bottom to top in any order; each needs a unique <see cref="SheetStackSheet.Id"/>.</summary>
    public IReadOnlyList<SheetStackSheet>? Sheets { get; set; }

    /// <summary>Page content displayed underneath the modal sheet layer.</summary>
    public Node? Content { get; set; }

    /// <summary>Optional child nodes displayed underneath the modal sheet layer when <see cref="Content"/> is null.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Controlled open sheet ids, bottom first. When null, the stack manages its own open list.</summary>
    public IReadOnlyList<string>? Stack { get; set; }

    /// <summary>Initial open sheet ids for uncontrolled mode.</summary>
    public IReadOnlyList<string>? DefaultStack { get; set; }

    /// <summary>Sheets, dialogs, or width-responsive (<see cref="SheetStackMode.Auto"/>, default).</summary>
    public SheetStackMode Mode { get; set; } = SheetStackMode.Auto;

    /// <summary>Width at or above which <see cref="SheetStackMode.Auto"/> presents centered dialogs (default 640 px).</summary>
    public double Breakpoint { get; set; } = 640.0;

    /// <summary>
    /// When true, the sheets and scrim cover only this control (clipped to its corner radius);
    /// when false (default when <see cref="Content"/> is supplied), they cover the whole window via <see cref="Portal"/>.
    /// </summary>
    public bool IsContained { get; set; }

    /// <summary>Customizable labels for the close button and back button accessible name.</summary>
    private SheetStackLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public SheetStackLabels Labels
    {
        get => _labelsOverride ?? SheetStackLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Optional per-instance motion level override (defaults to <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Optional container corner radius in pixels (defaults to <see cref="ArcDesignTokens.RadiusSurface"/>).</summary>
    public double? CornerRadius { get; set; }

    /// <summary>Optional minimum height for the container stage.</summary>
    public double? MinHeight { get; set; }

    /// <summary>Legacy callback invoked whenever the open stack changes.</summary>
    public Action<IReadOnlyList<string>>? OnStackChanged { get; set; }

    /// <summary>Rich event invoked whenever the open stack changes, including old stack, new stack, and change reason.</summary>
    public Action<SheetStackChangedEventArgs>? StackChanged { get; set; }

    /// <summary>Cancelable event invoked before pushing a sheet id; set <see cref="System.ComponentModel.CancelEventArgs.Cancel"/> to keep it closed.</summary>
    public Action<SheetStackPushingEventArgs>? Pushing { get; set; }

    /// <summary>Invoked when the component mounts so callers can hold a reference to call <see cref="Push"/>/<see cref="Pop"/>/<see cref="PopTo"/>/<see cref="Close"/>.</summary>
    public Action<SheetStack>? OnReady { get; set; }

    /// <summary>Additional CSS classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Unmatched attributes forwarded onto the root container.</summary>
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>The resolved presentation mode currently in use: <see cref="SheetStackMode.Sheet"/> or <see cref="SheetStackMode.Dialog"/>.</summary>
    public SheetStackMode ActualMode => _dialog ? SheetStackMode.Dialog : SheetStackMode.Sheet;

    /// <summary>True while at least one level is open.</summary>
    public bool IsOpen => _current.Length > 0;

    /// <summary>Current open sheet ids, bottom first.</summary>
    public IReadOnlyList<string> CurrentStack => _current;

    /// <summary>True while the top sheet is actively being dragged.</summary>
    public bool IsDragging => _dragModel.IsDragging;

    private bool EffectiveIsContained => IsContained || (Content is null && Children is null);

    #region Public operations

    /// <summary>
    /// Opens the level <paramref name="id"/> on top (after <see cref="Pushing"/>). If it is already open,
    /// levels above it close instead. Returns false when no level has that id or the push was cancelled.
    /// </summary>
    public bool Push(string id) => RequestPush(id, trigger: null);

    /// <summary>Closes the top level. Returns false when nothing is open.</summary>
    public bool Pop() => PopTop(SheetStackChangeReason.Programmatic);

    /// <summary>Closes every level above <paramref name="id"/>. Returns false when <paramref name="id"/> is not open.</summary>
    public bool PopTo(string id)
    {
        int index = IndexOf(_current, id);
        if (index < 0)
        {
            return false;
        }
        return ApplyStack(Take(_current, index + 1), SheetStackChangeReason.Programmatic, trigger: null, bumpState: true, snap: false, notify: true);
    }

    /// <summary>Closes every level at once (they leave together).</summary>
    public void Close() => CloseAll(SheetStackChangeReason.Programmatic);

    /// <summary>Backwards-compatible alias for <see cref="Close"/>.</summary>
    public void Clear() => CloseAll(SheetStackChangeReason.Programmatic);

    /// <summary>Replaces the open stack programmatically (pushing new levels and closing removed levels past the common prefix).</summary>
    public bool SetStack(IReadOnlyList<string> ids)
        => ApplyStack(ids ?? Array.Empty<string>(), SheetStackChangeReason.Programmatic, trigger: null, bumpState: true, snap: false, notify: true);

    #endregion

    protected override void OnUnmount()
    {
        StopLoop();
        UnhookLayout();
        CancelActiveDrag(springBack: false);
        _readyNotified = false;
    }

    protected override Node Build()
    {
        _ = _mountRev.Value;
        var tokens = ArcThemeManager.Tokens;
        var motion = ResolveMotionLevel(subscribe: true);
        _ = motion;

        var sheets = ResolveSheets(tokens);
        _resolvedSheets = sheets;

        if (!_initialized)
        {
            _initialized = true;
            _dialog = ResolveInitialDialogMode();
            _modeEvaluated = Mode != SheetStackMode.Auto;

            IReadOnlyList<string> initial = Stack is not null
                ? Stack
                : DefaultStack is not null
                    ? DefaultStack
                    : (Content is null && Children is null && sheets.Count > 0 ? [sheets[0].Id] : Array.Empty<string>());

            if (Stack is not null)
            {
                _lastControlledStack = CopyArray(Stack);
            }

            ApplyStack(initial, SheetStackChangeReason.Programmatic, trigger: null, bumpState: false, snap: true, notify: false);
        }
        else
        {
            // Keep mounted entries' sheet definitions fresh across rebuilds.
            RefreshEntryDefinitions(sheets);

            if (Mode != SheetStackMode.Auto)
            {
                bool forcedDialog = Mode == SheetStackMode.Dialog;
                if (_dialog != forcedDialog)
                {
                    _dialog = forcedDialog;
                    _modeEvaluated = true;
                    UpdateAllEntryTargets(ResolveMotionLevel(subscribe: false));
                }
            }
            else if (_modeEvaluated)
            {
                bool autoDialog = SheetStackLayout.IsDialog(Mode, _hostSize.Width, Breakpoint);
                if (_dialog != autoDialog)
                {
                    _dialog = autoDialog;
                    UpdateAllEntryTargets(ResolveMotionLevel(subscribe: false));
                }
            }

            if (Stack is not null && !SequenceEqual(Stack, _lastControlledStack))
            {
                _lastControlledStack = CopyArray(Stack);
                ApplyStack(Stack, SheetStackChangeReason.Programmatic, trigger: null, bumpState: false, snap: false, notify: false);
            }
        }

        if (!_readyNotified && OnReady is { } ready)
        {
            _readyNotified = true;
            ready(this);
        }

        HookLayout();

        bool contained = EffectiveIsContained;
        bool standaloneCard = !IsContained && Content is null && Children is null;
        double containerRadius = CornerRadius ?? tokens.RadiusSurface;
        bool hasLayer = _entries.Count > 0 || _scrimFade.IsMoving || _scrimOpacity > 0.001;

        var stageContent = BuildStageContent(tokens);
        var rootChildren = new NodeList(2) { stageContent };

        if (hasLayer)
        {
            var layer = BuildOverlayLayer(tokens, contained, containerRadius);
            if (contained)
            {
                rootChildren.Add(layer);
            }
            else
            {
                rootChildren.Add(new UIPortal
                {
                    ZOrder = OverlayZOrder.Default,
                    Children = [layer],
                });
            }
        }

        double? minH = MinHeight ?? (standaloneCard ? DefaultStandaloneHeight : null);
        string heightPart = standaloneCard
            ? FormattableString.Invariant($"min-height: {minH ?? DefaultStandaloneHeight:0.##}px;")
            : FormattableString.Invariant($"height: 100%;{(minH.HasValue ? $" min-height: {minH.Value:0.##}px;" : "")}");
        string rootStyle = contained
            ? FormattableString.Invariant(
                $"position: relative; width: 100%; {heightPart} border-radius: {containerRadius:0.##}px;")
            : FormattableString.Invariant(
                $"position: relative; width: 100%; {heightPart}");

        string defaultClasses = standaloneCard
            ? "flex w-full max-w-[744px] flex-col overflow-hidden border border-border bg-surface-muted text-foreground"
            : "flex h-full w-full flex-col text-foreground";

        var root = new Div
        {
            Ref = _rootRef,
            Style = rootStyle,
            OnClick = OnDeclarativeTriggerClick,
            OnKeyDown = OnStackKeyDown,
            Children = rootChildren,
        };
        root.Attributes["data-open"] = IsOpen ? "true" : "false";
        root.Attributes["data-mode"] = _dialog ? "dialog" : "sheet";
        root.Attributes["data-stack-depth"] = _current.Length.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-contained"] = contained ? "true" : "false";

        return ArcSpecialParts.Style(
            root,
            "arc-sheet-stack",
            defaultClasses,
            Class,
            Rest);
    }

    private Node BuildStageContent(ArcDesignTokens tokens)
    {
        if (Content is not null)
        {
            return new Div
            {
                Class = "flex h-full w-full flex-1 flex-col items-center justify-center",
                Children = [Content],
            };
        }

        if (Children is { Count: > 0 })
        {
            return new Div
            {
                Class = "flex h-full w-full flex-1 flex-col items-center justify-center",
                Children = Children,
            };
        }

        // Default standalone Preview-style stage when caller instantiates `new SheetStack()`.
        var avatar = SheetStackSamples.FindAvatar(_standaloneAvatarId.Value);
        string name = _standaloneName.Value;
        string role = _standaloneRole.Value;

        var openBtn = new ArcButton
        {
            Variant = ButtonVariant.Primary,
            OnClick = _ =>
            {
                if (_resolvedSheets.Count > 0)
                {
                    Push(_resolvedSheets[0].Id);
                }
            },
            Children = [new UIText(_resolvedSheets.Count > 0 ? "Open settings" : "Open sheet")],
        };
        openBtn.Rest = new AttributeDictionary { ["data-slot"] = "arc-sheet-stack-open" };

        return new Div
        {
            Class = "flex h-full w-full flex-1 flex-col items-center justify-center gap-3.5 p-6 text-center",
            Children =
            [
                SheetStackSamples.BuildAvatarNode(avatar, name, 72.0, tokens),
                new Div
                {
                    Class = "flex flex-col items-center gap-0.5",
                    Children =
                    [
                        new UIText(name)
                        {
                            Class = "text-foreground font-medium",
                            Style = FormattableString.Invariant($"font-size: {tokens.TypeLG:0.##}px;"),
                        },
                        new UIText($"{role} · {SheetStackSamples.Team}")
                        {
                            Class = "text-secondary",
                            Style = FormattableString.Invariant($"font-size: {tokens.TypeSM:0.##}px;"),
                        },
                    ],
                },
                openBtn,
            ],
        };
    }

    private Node BuildOverlayLayer(ArcDesignTokens tokens, bool contained, double containerRadius)
    {
        int liveCount = LiveCount;
        var labels = _labelsOverride ?? SheetStackLabels.ResolveCached(ArcLocalization.ResolveManager(this));
        var motion = ResolveMotionLevel(subscribe: false);
        bool fullPose = motion != ArcMotionLevel.Reduced;

        double layerW = _hostSize.Width > 1f ? _hostSize.Width : DefaultFallbackWidth;
        double layerH = _hostSize.Height > 1f ? _hostSize.Height : DefaultFallbackHeight;
        double panelW = SheetStackLayout.PanelWidth(_metrics, layerW, _dialog);
        double panelLeft = Math.Max(0.0, (layerW - panelW) * 0.5);

        double surfaceR = tokens.RadiusSurface;
        string surfaceRadiusCss = _dialog
            ? FormattableString.Invariant($"{surfaceR:0.##}px")
            : FormattableString.Invariant($"{surfaceR:0.##}px {surfaceR:0.##}px 0px 0px");

        Color dimColor = Oklch.ToColor(0.0, 0.0, 0.0, tokens.IsDark ? 0.34 : 0.16);
        string dimBgCss = ArcSpecialParts.CssColor(dimColor);

        var scrimSurface = new DrawingSurface(ctx => PaintScrim(ctx))
        {
            Ref = _scrimRef,
            AlwaysRepaint = false,
            Style = FormattableString.Invariant(
                $"position: absolute; inset: 0; width: 100%; height: 100%; pointer-events: {(liveCount > 0 ? "auto" : "none")};"),
            OnContentBoxChanged = (box, _) => HandleLayerBoxChanged(box.Size),
            OnPointerDown = OnScrimPointerDown,
        };
        scrimSurface.Attributes["data-slot"] = "arc-sheet-stack-scrim";
        scrimSurface.Attributes["aria-hidden"] = "true";

        var layerChildren = new NodeList(_entries.Count + 1) { scrimSurface };

        var top = Top;
        double dragP = _linked && top is not null
            ? SheetStackLayout.DragProgress(top.Y.Value, top.Height.Value)
            : 0.0;

        int liveIdx = 0;
        SheetStackSheet? belowLive = null;

        for (int k = 0; k < _entries.Count; k++)
        {
            var entry = _entries[k];
            var sheet = entry.Sheet;
            bool isExiting = entry.Exiting;
            int discreteDepth = isExiting ? 0 : Math.Max(0, liveCount - 1 - liveIdx);
            bool isTop = !isExiting && discreteDepth == 0;

            string? backText = null;
            string? backName = null;
            if (!isExiting)
            {
                if (belowLive is not null)
                {
                    backText = string.IsNullOrEmpty(belowLive.BackLabel) ? belowLive.Title : belowLive.BackLabel;
                    backName = labels.BackName(backText);
                }
                belowLive = sheet;
                liveIdx++;
            }

            string closeName = liveCount > 1 ? labels.CloseAll : labels.Close;
            double availableH = isExiting
                ? Math.Max(entry.Height.Value, 0.0)
                : SheetStackLayout.AvailableHeight(_metrics, layerH, _dialog, entry.Index);

            double estHeight = entry.Measured && entry.Height.Value > 0.5 ? entry.Height.Value : Math.Min(availableH, 320.0);
            double ownTop = SheetStackLayout.LayoutTop(layerH, estHeight, _dialog);
            double refTop = _referenceValid ? _reference.Value : ownTop;
            double contDepth = entry.Depth.Value;
            if (_linked && !isExiting && !ReferenceEquals(entry, top))
            {
                contDepth -= dragP;
            }

            var pose = SheetStackLayout.Pose(_metrics, _dialog, contDepth, refTop, ownTop, fullPose);
            double fade = Math.Clamp(entry.Fade.Value, 0.0, 1.0);
            double scale = pose.Scale;
            if (motion == ArcMotionLevel.Full && _dialog)
            {
                scale *= SheetStackMotion.DialogEnterScale + (1.0 - SheetStackMotion.DialogEnterScale) * fade;
            }
            double ty = pose.TranslateY + entry.Y.Value;

            // Hide unmeasured newly entering sheets off-frame until OnLayoutCompleted measures real height & initializes Enter.
            double initialOpacity = !entry.Measured && entry.PendingEnter ? 0.0 : fade;
            string transformCss = FormattableString.Invariant($"translateY({ty:0.###}px) scale({scale:0.#####})");
            string heightRule = entry.Height.IsMoving && entry.Height.Value > 1.0
                ? FormattableString.Invariant($"height: {entry.Height.Value:0.##}px; ")
                : "";

            var sheetSurfaceNodes = new NodeList(5);

            // 1. Grabber (Sheet mode only, 36×5 pill, 8px top margin, BorderStrong).
            if (!_dialog)
            {
                var grabber = new Div
                {
                    Class = "shrink-0",
                    Style = FormattableString.Invariant(
                        $"width: {SheetStackLayout.GrabberWidth:0.##}px; height: {SheetStackLayout.GrabberHeight:0.##}px; margin: {SheetStackLayout.GrabberMarginTop:0.##}px auto 0 auto; border-radius: 9999px; background: {ArcSpecialParts.CssColor(tokens.BorderStrong)};"),
                };
                grabber.Attributes["data-slot"] = "arc-sheet-stack-grabber";
                grabber.Attributes["aria-hidden"] = "true";
                sheetSurfaceNodes.Add(grabber);
            }

            // 2. Header: 44px row inside 6 10 2 padding (52px total), 3-column grid (1fr auto 1fr), 8px gap.
            var headerChildren = new NodeList(3);

            if (!string.IsNullOrEmpty(backText))
            {
                var capturedEntry = entry;
                var backBtn = new UIButton
                {
                    Class = "inline-flex items-center justify-start rounded-pill bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground active:scale-[0.96] transition-[background-color,color,transform] cursor-pointer outline-none select-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-surface-raised",
                    Style = FormattableString.Invariant(
                        $"grid-column: 1; justify-self: start; height: {SheetStackLayout.BackButtonHeight:0.##}px; padding: 0 10px 0 4px; gap: {SheetStackLayout.BackButtonGap:0.##}px; max-width: 100%; overflow: hidden;"),
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        if (!capturedEntry.Exiting && ReferenceEquals(capturedEntry, Top))
                        {
                            PopTop(SheetStackChangeReason.Back);
                        }
                    },
                    Children =
                    [
                        ArcSpecialParts.Glyph(ArcIcons.ChevronLeft, "shrink-0 pointer-events-none size-[18px]"),
                        new UIText(backText)
                        {
                            Style = FormattableString.Invariant(
                                $"font-size: {tokens.TypeSM:0.##}px; white-space: nowrap; overflow: hidden; text-overflow: ellipsis;"),
                        },
                    ],
                };
                backBtn.Attributes["type"] = "button";
                backBtn.Attributes["aria-label"] = backName ?? backText;
                backBtn.Attributes["data-slot"] = "arc-sheet-stack-pop";
                backBtn.Attributes["data-role"] = "back";
                headerChildren.Add(backBtn);
            }
            else
            {
                headerChildren.Add(new Div { Style = "grid-column: 1;" });
            }

            var titleNode = new UIText(sheet.Title)
            {
                Class = "text-foreground font-medium select-none",
                Style = FormattableString.Invariant(
                    $"grid-column: 2; text-align: center; font-size: {tokens.TypeBase:0.##}px; letter-spacing: {SheetStackLayout.TitleLetterSpacing:0.##}px; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; max-width: 100%;"),
            };
            titleNode.Attributes["data-slot"] = "arc-sheet-stack-title";
            headerChildren.Add(titleNode);

            var capturedCloseEntry = entry;
            var closeBtn = new UIButton
            {
                Class = "inline-flex items-center justify-center rounded-pill bg-surface-muted text-secondary hover:text-foreground active:scale-[0.96] transition-[background-color,color,transform] cursor-pointer outline-none select-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-surface-raised",
                Style = FormattableString.Invariant(
                    $"grid-column: 3; justify-self: end; width: {SheetStackLayout.CloseButtonSize:0.##}px; height: {SheetStackLayout.CloseButtonSize:0.##}px;"),
                OnClick = e =>
                {
                    e.StopPropagation();
                    if (!capturedCloseEntry.Exiting && ReferenceEquals(capturedCloseEntry, Top))
                    {
                        if (LiveCount > 1)
                        {
                            CloseAll(SheetStackChangeReason.CloseAll);
                        }
                        else
                        {
                            PopTop(SheetStackChangeReason.Close);
                        }
                    }
                },
                Children = [ArcSpecialParts.Glyph(ArcIcons.X, "shrink-0 pointer-events-none size-[18px]")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = closeName;
            closeBtn.Attributes["data-slot"] = "arc-sheet-stack-close";
            headerChildren.Add(closeBtn);

            var header = new Div
            {
                Class = "shrink-0",
                Style = FormattableString.Invariant(
                    $"display: grid; grid-template-columns: 1fr auto 1fr; align-items: center; gap: {SheetStackLayout.HeaderGap:0.##}px; height: {SheetStackLayout.HeaderRowHeight + SheetStackLayout.HeaderPaddingTop + SheetStackLayout.HeaderPaddingBottom:0.##}px; padding: {SheetStackLayout.HeaderPaddingTop:0.##}px {SheetStackLayout.HeaderPaddingRight:0.##}px {SheetStackLayout.HeaderPaddingBottom:0.##}px {SheetStackLayout.HeaderPaddingLeft:0.##}px; box-sizing: border-box;"),
                Children = headerChildren,
            };
            header.Attributes["data-slot"] = "arc-sheet-stack-header";
            sheetSurfaceNodes.Add(header);

            // 3. Optional description under header (16 0 16 4 padding, centered, TypeSM, TextSecondary).
            string? description = !string.IsNullOrEmpty(sheet.Description)
                ? sheet.Description
                : (sheet.Content is null && sheet.ContentBuilder is null && !string.IsNullOrEmpty(sheet.Subtitle)
                    ? sheet.Subtitle
                    : null);
            if (!string.IsNullOrEmpty(description))
            {
                var descNode = new UIText(description)
                {
                    Class = "shrink-0 text-secondary text-center",
                    Style = FormattableString.Invariant(
                        $"padding: 0 16px 4px 16px; font-size: {tokens.TypeSM:0.##}px; line-height: 20px;"),
                };
                descNode.Attributes["data-slot"] = "arc-sheet-stack-description";
                sheetSurfaceNodes.Add(descNode);
            }

            // 4. Scrolling body (8 16 4 padding).
            var ctx = new SheetStackContext(this, sheet.Id, discreteDepth, isTop, ActualMode);
            var bodyContent = BuildSheetBody(sheet, ctx, tokens);
            if (bodyContent is not null)
            {
                var bodyScroller = new Div
                {
                    Ref = entry.BodyRef,
                    ScrollController = entry.ScrollController,
                    Style = "flex: 1 1 auto; min-height: 0; overflow-y: auto; overflow-x: hidden; padding: 8px 16px 4px 16px; overscroll-behavior: contain;",
                    Children = [bodyContent],
                };
                bodyScroller.Attributes["data-slot"] = "arc-sheet-stack-body";
                sheetSurfaceNodes.Add(bodyScroller);
            }

            // 5. Optional pinned footer (12 16 0 padding, right-aligned, 8px gap).
            var footerNode = sheet.FooterBuilder is not null ? sheet.FooterBuilder(ctx) : sheet.Footer;
            if (footerNode is not null)
            {
                var footerWrap = new Div
                {
                    Class = "shrink-0 flex items-center justify-end",
                    Style = FormattableString.Invariant($"padding: 12px 16px 0 16px; gap: {SheetStackLayout.FooterGap:0.##}px;"),
                    Children = [footerNode],
                };
                footerWrap.Attributes["data-slot"] = "arc-sheet-stack-footer";
                sheetSurfaceNodes.Add(footerWrap);
            }

            // Inner surface container clipped to SurfaceCornerRadius with SurfaceRaised + ShadowFloating.
            var surfaceClip = new Div
            {
                Class = "flex flex-col w-full h-full overflow-hidden bg-surface-raised",
                Style = FormattableString.Invariant(
                    $"border-radius: {surfaceRadiusCss}; padding-bottom: {SheetStackLayout.SurfacePaddingBottom:0.##}px; box-shadow: {tokens.ShadowFloating};"),
                Children = sheetSurfaceNodes,
            };

            // PART_Edge: 1px crisp border drawn over surface.
            var edgeOverlay = new Div
            {
                Class = "pointer-events-none absolute inset-0",
                Style = FormattableString.Invariant(
                    $"border: 1px solid {ArcSpecialParts.CssColor(tokens.Border)}; border-radius: {surfaceRadiusCss};"),
            };
            edgeOverlay.Attributes["aria-hidden"] = "true";

            // PART_Dim: depth darkening overlay (black 16% light / 34% dark * pose.Dim).
            var dimOverlay = new Div
            {
                Ref = entry.DimRef,
                Class = "pointer-events-none absolute inset-0",
                Style = FormattableString.Invariant(
                    $"background: {dimBgCss}; border-radius: {surfaceRadiusCss}; opacity: {pose.Dim:0.####};"),
            };
            dimOverlay.Attributes["data-slot"] = "arc-sheet-stack-dim";
            dimOverlay.Attributes["aria-hidden"] = "true";

            var sheetWrap = new Div
            {
                Key = sheet.Id,
                Ref = entry.WrapRef,
                TabIndex = -1,
                Class = "outline-none text-foreground",
                Style = FormattableString.Invariant(
                    $"position: absolute; left: {panelLeft:0.##}px; top: {ownTop:0.##}px; width: {panelW:0.##}px; max-height: {availableH:0.##}px; {heightRule}z-index: {k + 1}; transform-origin: 50% 0%; transform: {transformCss}; opacity: {initialOpacity:0.####}; pointer-events: {(isTop ? "auto" : "none")};"),
                Children = [surfaceClip, edgeOverlay, dimOverlay],
            };
            sheetWrap.Attributes["role"] = "dialog";
            sheetWrap.Attributes["aria-modal"] = isTop ? "true" : "false";
            sheetWrap.Attributes["aria-label"] = sheet.Title;
            sheetWrap.Attributes["data-slot"] = "arc-sheet-stack-sheet";
            sheetWrap.Attributes["data-sheet-id"] = sheet.Id;
            sheetWrap.Attributes["data-depth"] = discreteDepth.ToString(CultureInfo.InvariantCulture);
            sheetWrap.Attributes["data-top"] = isTop ? "true" : "false";
            sheetWrap.Attributes["data-mode"] = _dialog ? "dialog" : "sheet";
            sheetWrap.Attributes["data-dragging"] = _dragModel.IsDragging && ReferenceEquals(_dragEntry, entry) ? "true" : "false";

            // Reset cached style strings after fresh node build so next imperative pass knows exact baseline.
            entry.LastLeft = FormattableString.Invariant($"{panelLeft:0.##}px");
            entry.LastTop = FormattableString.Invariant($"{ownTop:0.##}px");
            entry.LastWidth = FormattableString.Invariant($"{panelW:0.##}px");
            entry.LastMaxHeight = FormattableString.Invariant($"{availableH:0.##}px");
            entry.LastHeight = entry.Height.IsMoving && entry.Height.Value > 1.0
                ? FormattableString.Invariant($"{entry.Height.Value:0.##}px")
                : null;
            entry.LastTransform = transformCss;
            entry.LastOpacity = FormattableString.Invariant($"{initialOpacity:0.####}");
            entry.LastPointerEvents = isTop ? "auto" : "none";
            entry.LastZIndex = (k + 1).ToString(CultureInfo.InvariantCulture);
            entry.LastDimOpacity = FormattableString.Invariant($"{pose.Dim:0.####}");

            layerChildren.Add(sheetWrap);
        }

        string layerStyle = contained
            ? FormattableString.Invariant(
                $"position: absolute; inset: 0; overflow: hidden; border-radius: {containerRadius:0.##}px; pointer-events: {(liveCount > 0 ? "auto" : "none")}; z-index: 20;")
            : FormattableString.Invariant(
                $"position: fixed; inset: 0; overflow: hidden; pointer-events: {(liveCount > 0 ? "auto" : "none")}; z-index: 50;");

        var layer = new Div
        {
            Ref = _layerRef,
            Class = "outline-none",
            Style = layerStyle,
            OnPointerDownCapture = OnLayerPointerDownCapture,
            OnPointerMoveCapture = OnLayerPointerMoveCapture,
            OnPointerUpCapture = OnLayerPointerUpCapture,
            OnPointerCancel = OnLayerPointerCancel,
            OnClick = OnDeclarativeTriggerClick,
            OnKeyDown = OnStackKeyDown,
            Children = layerChildren,
        };
        layer.Attributes["data-slot"] = "arc-sheet-stack-layer";
        layer.Attributes["data-mode"] = _dialog ? "dialog" : "sheet";
        return layer;
    }

    private Node? BuildSheetBody(SheetStackSheet sheet, SheetStackContext ctx, ArcDesignTokens tokens)
    {
        if (sheet.ContentBuilder is not null)
        {
            return sheet.ContentBuilder(ctx);
        }
        if (sheet.Content is not null)
        {
            return sheet.Content;
        }
        if (sheet.NextSheetId is not null)
        {
            string nextId = sheet.NextSheetId;
            var nextBtn = new UIButton
            {
                Class = "inline-flex w-full items-center justify-between rounded-control bg-accent px-3.5 py-2.5 text-sm font-medium text-accent-foreground hover:opacity-90 cursor-pointer",
                OnClick = _ => Push(nextId),
                Children =
                [
                    new UIText(sheet.NextActionLabel ?? "Continue"),
                    ArcSpecialParts.Glyph(ArcIcons.ChevronRight, "size-4 shrink-0 pointer-events-none"),
                ],
            };
            nextBtn.Attributes["type"] = "button";
            nextBtn.Attributes["data-slot"] = "arc-sheet-stack-push";
            return nextBtn;
        }
        _ = tokens;
        return null;
    }

    private IReadOnlyList<SheetStackSheet> ResolveSheets(ArcDesignTokens tokens)
    {
        if (Sheets is { Count: > 0 })
        {
            return Sheets;
        }

        // Rich standalone Account -> Your profile -> Pick avatar default sheets (1:1 with official Preview).
        var currentAvatar = SheetStackSamples.FindAvatar(_standaloneAvatarId.Value);
        string name = _standaloneName.Value;
        string role = _standaloneRole.Value;
        bool offline = _standaloneOffline.Value;
        bool spell = _standaloneSpellCheck.Value;

        return
        [
            new SheetStackSheet("account", "Account")
            {
                ContentBuilder = ctx =>
                {
                    var profileRow = new UIButton
                    {
                        Class = "flex w-full items-center gap-3 rounded-panel border border-border bg-transparent px-3 py-2.5 text-left hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        OnClick = _ => ctx.Push("profile"),
                        Children =
                        [
                            SheetStackSamples.BuildAvatarNode(currentAvatar, name, 44.0, tokens),
                            new Div
                            {
                                Class = "flex flex-1 min-w-0 flex-col",
                                Children =
                                [
                                    new UIText(name)
                                    {
                                        Class = "text-foreground font-medium",
                                        Style = FormattableString.Invariant($"font-size: {tokens.TypeSM:0.##}px;"),
                                    },
                                    new UIText(role)
                                    {
                                        Class = "text-secondary",
                                        Style = FormattableString.Invariant($"font-size: {tokens.TypeXS:0.##}px;"),
                                    },
                                ],
                            },
                            ArcSpecialParts.Glyph(ArcIcons.ChevronRight, "size-[18px] shrink-0 text-muted pointer-events-none"),
                        ],
                    };
                    profileRow.Attributes["type"] = "button";
                    profileRow.Attributes["data-slot"] = "arc-sheet-stack-push";

                    return new Div
                    {
                        Class = "flex flex-col",
                        Style = "gap: 14px;",
                        Children =
                        [
                            profileRow,
                            new Div
                            {
                                Class = "flex flex-col rounded-panel border border-border overflow-hidden",
                                Children =
                                [
                                    BuildStandaloneToggleRow(
                                        "Offline copies",
                                        "Keep recent notes on this device",
                                        offline,
                                        v => _standaloneOffline.Value = v,
                                        tokens),
                                    new Div { Class = "h-px w-full bg-border-subtle" },
                                    BuildStandaloneToggleRow(
                                        "Spell check",
                                        "Underline unknown words while typing",
                                        spell,
                                        v => _standaloneSpellCheck.Value = v,
                                        tokens),
                                ],
                            },
                        ],
                    };
                },
            },
            new SheetStackSheet("profile", "Your profile")
            {
                BackLabel = "Details",
                ContentBuilder = ctx =>
                {
                    var pickBtn = new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        Class = "text-accent-strong",
                        OnClick = _ => ctx.Push("avatar"),
                        Children = [new UIText("Pick avatar")],
                    };
                    pickBtn.Rest = new AttributeDictionary { ["data-slot"] = "arc-sheet-stack-push" };

                    return new Div
                    {
                        Class = "flex flex-col",
                        Style = "gap: 14px;",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col items-center gap-1.5 pt-1 pb-0.5",
                                Children =
                                [
                                    SheetStackSamples.BuildAvatarNode(currentAvatar, name, 76.0, tokens),
                                    pickBtn,
                                ],
                            },
                            BuildStandaloneField("Name", name, v => _standaloneName.Value = v, tokens),
                            BuildStandaloneField("Title", role, v => _standaloneRole.Value = v, tokens),
                        ],
                    };
                },
                FooterBuilder = ctx => new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    OnClick = _ => ctx.Pop(),
                    Children = [new UIText("Done")],
                },
            },
            new SheetStackSheet("avatar", "Pick avatar")
            {
                ContentBuilder = _ =>
                {
                    var gridItems = new NodeList(SheetStackSamples.Avatars.Count);
                    for (int i = 0; i < SheetStackSamples.Avatars.Count; i++)
                    {
                        var choice = SheetStackSamples.Avatars[i];
                        bool selected = string.Equals(choice.Id, _standaloneAvatarId.Value, StringComparison.Ordinal);
                        var btn = new UIButton
                        {
                            Key = choice.Id,
                            Class = "relative flex items-center justify-center rounded-pill bg-transparent cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                            Style = FormattableString.Invariant(
                                $"width: 86px; height: 86px; padding: 5px; box-sizing: border-box; border: 2px solid {(selected ? ArcSpecialParts.CssColor(tokens.Accent) : "transparent")};"),
                            OnClick = _ => _standaloneAvatarId.Value = choice.Id,
                            Children =
                            [
                                new Div
                                {
                                    Style = FormattableString.Invariant($"transform: scale({(selected ? 0.94 : 1.0):0.##});"),
                                    Children = [SheetStackSamples.BuildAvatarNode(choice, name, 76.0, tokens)],
                                },
                            ],
                        };
                        btn.Attributes["type"] = "button";
                        btn.Attributes["aria-label"] = choice.Name;
                        gridItems.Add(btn);
                    }
                    return new Div
                    {
                        Class = "grid grid-cols-3 justify-items-center",
                        Style = "gap: 12px; padding: 4px 4px 8px 4px;",
                        Children = gridItems,
                    };
                },
                FooterBuilder = ctx => new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            OnClick = _ =>
                            {
                                _standaloneAvatarId.Value = "";
                                ctx.Pop();
                            },
                            Children = [new UIText("Remove photo")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Primary,
                            OnClick = _ => ctx.Pop(),
                            Children = [new UIText("Use photo")],
                        },
                    ],
                },
            },
        ];
    }

    private static Node BuildStandaloneToggleRow(
        string title,
        string subtitle,
        bool isChecked,
        Action<bool> onChanged,
        ArcDesignTokens tokens) => new Div
    {
        Class = "flex items-center justify-between gap-3",
        Style = "padding: 12px 14px;",
        Children =
        [
            new Div
            {
                Class = "flex flex-col min-w-0 flex-1",
                Children =
                [
                    new UIText(title)
                    {
                        Class = "text-foreground font-medium",
                        Style = FormattableString.Invariant($"font-size: {tokens.TypeSM:0.##}px;"),
                    },
                    new UIText(subtitle)
                    {
                        Class = "text-secondary",
                        Style = FormattableString.Invariant($"font-size: {tokens.TypeXS:0.##}px;"),
                    },
                ],
            },
            new ArcSwitch
            {
                Checked = isChecked,
                CheckedChanged = onChanged,
            },
        ],
    };

    private static Node BuildStandaloneField(string label, string value, Action<string> onChanged, ArcDesignTokens tokens) => new Div
    {
        Class = "flex flex-col gap-1.5",
        Children =
        [
            new UIText(label)
            {
                Class = "text-foreground font-medium",
                Style = FormattableString.Invariant($"font-size: {tokens.TypeSM:0.##}px;"),
            },
            new ArcInput
            {
                Value = value,
                ValueChanged = onChanged,
            },
        ],
    };

    #region Stack transitions

    private bool RequestPush(string id, Element? trigger)
    {
        if (FindSheet(_resolvedSheets, id) is null)
        {
            return false;
        }
        var args = new SheetStackPushingEventArgs(id, trigger);
        Pushing?.Invoke(args);
        if (args.Cancel)
        {
            return false;
        }
        int existingIdx = IndexOf(_current, id);
        if (existingIdx >= 0)
        {
            return ApplyStack(Take(_current, existingIdx + 1), SheetStackChangeReason.Push, trigger: null, bumpState: true, snap: false, notify: true);
        }
        var next = new string[_current.Length + 1];
        Array.Copy(_current, next, _current.Length);
        next[^1] = id;
        return ApplyStack(next, SheetStackChangeReason.Push, trigger, bumpState: true, snap: false, notify: true);
    }

    private bool PopTop(SheetStackChangeReason reason)
    {
        if (_current.Length == 0)
        {
            return false;
        }
        return ApplyStack(Take(_current, _current.Length - 1), reason, trigger: null, bumpState: true, snap: false, notify: true);
    }

    private void CloseAll(SheetStackChangeReason reason)
    {
        if (_current.Length > 0)
        {
            ApplyStack(Array.Empty<string>(), reason, trigger: null, bumpState: true, snap: false, notify: true);
        }
    }

    private bool ApplyStack(
        IReadOnlyList<string> requested,
        SheetStackChangeReason reason,
        Element? trigger,
        bool bumpState,
        bool snap,
        bool notify)
    {
        var ids = new List<string>(requested.Count);
        var nextSheets = new List<SheetStackSheet>(requested.Count);
        for (int i = 0; i < requested.Count; i++)
        {
            string id = requested[i];
            var found = FindSheet(_resolvedSheets, id);
            if (found is not null && !ContainsId(ids, id))
            {
                ids.Add(id);
                nextSheets.Add(found);
            }
        }

        if (ids.Count == _current.Length)
        {
            bool identical = true;
            for (int i = 0; i < ids.Count; i++)
            {
                if (!string.Equals(ids[i], _current[i], StringComparison.Ordinal))
                {
                    identical = false;
                    break;
                }
            }
            if (identical)
            {
                return false;
            }
        }

        if (_dragModel.IsDragging && reason != SheetStackChangeReason.Drag)
        {
            CancelActiveDrag(springBack: false);
        }

        var oldIds = _current;
        var level = ResolveMotionLevel(subscribe: false);
        bool hadLive = LiveCount > 0;
        var oldTop = Top;
        FoldDrag(oldTop);

        int prefix = 0;
        while (prefix < oldIds.Length && prefix < ids.Count && string.Equals(oldIds[prefix], ids[prefix], StringComparison.Ordinal))
        {
            prefix++;
        }

        SheetEntry? lowestRemoved = null;
        for (int i = oldIds.Length - 1; i >= prefix; i--)
        {
            var entry = FindEntry(oldIds[i]);
            if (entry is null || entry.Exiting)
            {
                continue;
            }
            entry.Exiting = true;
            BeginExit(entry, ReferenceEquals(entry, oldTop), reason, snap ? ArcMotionLevel.Off : level);
            if (entry.Opener is not null || lowestRemoved is null)
            {
                lowestRemoved = entry;
            }
        }

        Element? opener = null;
        if (reason == SheetStackChangeReason.Push || ids.Count > oldIds.Length)
        {
            opener = trigger ?? Root?.FocusManager.FocusedElement;
        }

        for (int i = prefix; i < nextSheets.Count; i++)
        {
            var sheet = nextSheets[i];
            var existing = FindEntry(sheet.Id);
            if (existing is not null)
            {
                _entries.Remove(existing);
                _entries.Add(existing);
                existing.Sheet = sheet;
                existing.Exiting = false;
                if (i == prefix && opener is not null)
                {
                    existing.Opener = opener;
                }
                Revive(existing, snap ? ArcMotionLevel.Off : level);
                continue;
            }

            var created = new SheetEntry(sheet)
            {
                PendingEnter = true,
                SnapOnMeasure = snap || level == ArcMotionLevel.Off,
                Opener = i == prefix ? opener : null,
            };
            _entries.Add(created);
        }

        _current = ids.ToArray();
        UpdateAllEntryTargets(snap ? ArcMotionLevel.Off : level);

        int live = LiveCount;
        if (!hadLive && live > 0)
        {
            _referenceValid = false;
        }

        if (live > 0)
        {
            if (snap || level == ArcMotionLevel.Off)
            {
                _scrimFade.Jump(1.0);
                _scrimOpacity = 1.0;
            }
            else
            {
                _scrimFade.To(1.0, SheetStackMotion.ScrimIn, SheetStackEaseKind.Enter);
            }
        }
        else
        {
            _scrimFade.Jump(_scrimOpacity);
            if (snap || level == ArcMotionLevel.Off)
            {
                _scrimFade.Jump(0.0);
                _scrimOpacity = 0.0;
            }
            else
            {
                _scrimFade.To(0.0, SheetStackMotion.ScrimOut, SheetStackEaseKind.Standard);
            }
        }

        if (snap || level == ArcMotionLevel.Off)
        {
            RemoveFinished(bumpState: false);
        }

        if (bumpState)
        {
            _mountRev.Value = _mountRev.Peek() + 1;
        }

        if (IsMounted && Root is not null)
        {
            bool pushed = nextSheets.Count > prefix;
            var capturedRemoved = lowestRemoved;
            var capturedReason = reason;
            Root.RequestAfterLayout(() =>
            {
                if (!IsMounted) return;
                EnsureLoop();
                MoveFocus(pushed, capturedRemoved, capturedReason);
            });
        }

        if (notify)
        {
            OnStackChanged?.Invoke(_current);
            StackChanged?.Invoke(new SheetStackChangedEventArgs(oldIds, _current, reason));
        }

        return true;
    }

    private void FoldDrag(SheetEntry? top)
    {
        if (!_linked)
        {
            return;
        }
        _linked = false;
        if (top is null)
        {
            return;
        }
        double p = SheetStackLayout.DragProgress(top.Y.Value, top.Height.Value);
        for (int i = 0; i < _entries.Count; i++)
        {
            var entry = _entries[i];
            if (!entry.Exiting && !ReferenceEquals(entry, top))
            {
                entry.Depth.Value -= p;
            }
        }
    }

    private void InitializeEnterAnimation(SheetEntry entry, ArcMotionLevel level)
    {
        entry.PendingEnter = false;
        if (entry.SnapOnMeasure || level == ArcMotionLevel.Off)
        {
            entry.SnapOnMeasure = false;
            entry.Y.Jump(0.0);
            entry.Fade.Jump(1.0);
            return;
        }

        switch (level)
        {
            case ArcMotionLevel.Full when _dialog:
                entry.Y.Jump(SheetStackMotion.DialogEnterOffset);
                entry.Y.To(0.0, SheetStackMotion.Rise);
                entry.Fade.Jump(0.0);
                entry.Fade.To(1.0, SheetStackMotion.DialogFadeIn, SheetStackEaseKind.Standard);
                break;

            case ArcMotionLevel.Full:
                entry.Y.Jump(entry.Height.Value + _metrics.ExitOvershoot);
                entry.Y.To(0.0, SheetStackMotion.Rise);
                entry.Fade.Jump(1.0);
                break;

            case ArcMotionLevel.Reduced:
                entry.Y.Jump(0.0);
                entry.Fade.Jump(0.0);
                entry.Fade.To(1.0, SheetStackMotion.ReducedFadeIn, SheetStackEaseKind.CssEase);
                break;

            default:
                entry.Y.Jump(0.0);
                entry.Fade.Jump(1.0);
                break;
        }
    }

    private void Revive(SheetEntry entry, ArcMotionLevel level)
    {
        entry.PendingEnter = false;
        switch (level)
        {
            case ArcMotionLevel.Full:
                entry.Y.To(0.0, SheetStackMotion.Rise);
                entry.Fade.To(1.0, _dialog ? SheetStackMotion.DialogFadeIn : ArcMotionPresets.Fast, SheetStackEaseKind.Standard);
                break;
            case ArcMotionLevel.Reduced:
                entry.Y.Jump(0.0);
                entry.Fade.To(1.0, SheetStackMotion.ReducedFadeIn, SheetStackEaseKind.CssEase);
                break;
            default:
                entry.Y.Jump(0.0);
                entry.Fade.Jump(1.0);
                break;
        }
    }

    private void BeginExit(SheetEntry entry, bool wasTop, SheetStackChangeReason reason, ArcMotionLevel level)
    {
        double layerH = _hostSize.Height > 1f ? _hostSize.Height : DefaultFallbackHeight;
        switch (level)
        {
            case ArcMotionLevel.Full when _dialog:
                entry.Y.To(
                    wasTop && reason == SheetStackChangeReason.Drag
                        ? Math.Max(entry.Y.Value, 0.0) + entry.Height.Value
                        : SheetStackMotion.DialogEnterOffset,
                    SheetStackMotion.Exit);
                entry.Fade.To(
                    0.0,
                    reason == SheetStackChangeReason.Drag ? SheetStackMotion.DialogDragFadeOut : SheetStackMotion.DialogFadeOut,
                    SheetStackEaseKind.CssEase);
                break;

            case ArcMotionLevel.Full:
                entry.Y.To((wasTop ? entry.Height.Value : layerH) + _metrics.ExitOvershoot, SheetStackMotion.Exit);
                break;

            case ArcMotionLevel.Reduced:
                entry.Y.Jump(entry.Y.Value);
                entry.Fade.To(0.0, SheetStackMotion.ReducedFadeOut, SheetStackEaseKind.CssEase);
                break;

            default:
                entry.Y.Jump(entry.Y.Value);
                entry.Fade.Jump(0.0);
                break;
        }
    }

    private void UpdateAllEntryTargets(ArcMotionLevel level)
    {
        int live = LiveCount;
        double layerH = _hostSize.Height > 1f ? _hostSize.Height : DefaultFallbackHeight;
        int index = 0;
        for (int k = 0; k < _entries.Count; k++)
        {
            var entry = _entries[k];
            if (entry.Exiting)
            {
                continue;
            }
            int depth = live - 1 - index;
            entry.Index = index;
            if (level == ArcMotionLevel.Full && !entry.SnapOnMeasure)
            {
                if (entry.PendingEnter)
                {
                    entry.Depth.Jump(depth);
                }
                else
                {
                    entry.Depth.To(depth, SheetStackMotion.Depth);
                }
            }
            else
            {
                entry.Depth.Jump(depth);
            }

            if (entry.Measured && entry.Natural > 0.0)
            {
                double avail = SheetStackLayout.AvailableHeight(_metrics, layerH, _dialog, index);
                RetargetHeight(entry, Math.Min(entry.Natural, avail), level);
            }
            index++;
        }
    }

    private void RetargetHeight(SheetEntry entry, double target, ArcMotionLevel level)
    {
        if (Math.Abs(entry.Height.Target - target) < 0.01)
        {
            return;
        }
        if (level == ArcMotionLevel.Full && entry.Height.Value > 0.0 && !entry.SnapOnMeasure)
        {
            entry.Height.To(target, SheetStackMotion.Height);
        }
        else
        {
            entry.Height.Jump(target);
        }
    }

    private void RefreshEntryDefinitions(IReadOnlyList<SheetStackSheet> sheets)
    {
        for (int i = 0; i < _entries.Count; i++)
        {
            var found = FindSheet(sheets, _entries[i].Sheet.Id);
            if (found is not null)
            {
                _entries[i].Sheet = found;
            }
        }
    }

    #endregion

    #region Layout & Imperative Frame Loop

    private void HookLayout()
    {
        if (_layoutHooked || Root is null)
        {
            return;
        }
        Root.LayoutCompleted += OnLayoutCompleted;
        _layoutHooked = true;
    }

    private void UnhookLayout()
    {
        if (!_layoutHooked || Root is null)
        {
            return;
        }
        Root.LayoutCompleted -= OnLayoutCompleted;
        _layoutHooked = false;
    }

    private void HandleLayerBoxChanged(Size size)
    {
        if (size.Width > 1f && size.Height > 1f)
        {
            UpdateHostSize(size);
        }
    }

    private void OnLayoutCompleted(UIRoot root)
    {
        if (!IsMounted)
        {
            return;
        }

        // 1. Resolve host size (container rect when contained, viewport when full-window portal).
        Size measuredHost = _hostSize;
        if (EffectiveIsContained)
        {
            if (_rootRef.Current is { } rootEl && rootEl.BoundingRect.Width > 1f && rootEl.BoundingRect.Height > 1f)
            {
                measuredHost = rootEl.BoundingRect.Size;
            }
        }
        else if (root.RootElement is { } rootViewport && rootViewport.BoundingRect.Width > 1f && rootViewport.BoundingRect.Height > 1f)
        {
            measuredHost = rootViewport.BoundingRect.Size;
        }

        bool sizeChanged = UpdateHostSize(measuredHost);

        // 2. Measure every mounted sheet's untransformed BoundingRect.Height.
        var level = ResolveMotionLevel(subscribe: false);
        bool anyStartedAnim = false;
        double layerH = _hostSize.Height > 1f ? _hostSize.Height : DefaultFallbackHeight;

        for (int i = 0; i < _entries.Count; i++)
        {
            var entry = _entries[i];
            if (entry.WrapRef.Current is not { } wrapEl)
            {
                continue;
            }

            double avail = entry.Exiting
                ? Math.Max(entry.Height.Value, 0.0)
                : SheetStackLayout.AvailableHeight(_metrics, layerH, _dialog, entry.Index);

            double rectH = wrapEl.BoundingRect.Height;
            if (rectH <= 0.5)
            {
                continue;
            }

            if (!entry.Measured)
            {
                entry.Measured = true;
                entry.Natural = rectH;
                entry.Height.Jump(Math.Min(rectH, avail));
                if (entry.PendingEnter)
                {
                    InitializeEnterAnimation(entry, level);
                    anyStartedAnim = true;
                }
            }
            else if (!entry.Exiting && !entry.Height.IsMoving && Math.Abs(rectH - entry.Height.Value) > 0.75)
            {
                entry.Natural = rectH;
                RetargetHeight(entry, Math.Min(rectH, avail), level);
                if (entry.Height.IsMoving)
                {
                    anyStartedAnim = true;
                }
            }
        }

        UpdateReference(snap: level == ArcMotionLevel.Off);

        if (_entries.Count > 0 || _scrimFade.IsMoving || sizeChanged)
        {
            ApplyImperativeStyles();
        }

        if (anyStartedAnim || IsAnyAnimationMoving())
        {
            EnsureLoop();
        }
    }

    private bool UpdateHostSize(Size size)
    {
        if (size.Width <= 1f || size.Height <= 1f)
        {
            return false;
        }
        bool changed = Math.Abs(size.Width - _hostSize.Width) > 0.5 || Math.Abs(size.Height - _hostSize.Height) > 0.5;
        _hostSize = size;

        bool nextDialog = SheetStackLayout.IsDialog(Mode, size.Width, Breakpoint);
        if (!_modeEvaluated || _dialog != nextDialog)
        {
            _modeEvaluated = true;
            if (_dialog != nextDialog)
            {
                _dialog = nextDialog;
                UpdateAllEntryTargets(ResolveMotionLevel(subscribe: false));
                if (IsMounted && _entries.Count > 0)
                {
                    // Mode switch changes grabber visibility and corner radii -> one structural rebuild.
                    _mountRev.Value = _mountRev.Peek() + 1;
                }
            }
        }
        else if (changed && _entries.Count > 0)
        {
            UpdateAllEntryTargets(ResolveMotionLevel(subscribe: false));
        }

        return changed;
    }

    private void EnsureLoop()
    {
        if (!IsMounted)
        {
            return;
        }
        var level = ResolveMotionLevel(subscribe: false);
        if (level == ArcMotionLevel.Off || Root?.Clock is null)
        {
            SnapAll(bumpIfChanged: true);
            return;
        }
        if (_animTimer is not null || !IsAnyAnimationMoving())
        {
            return;
        }
        _lastFrameTime = Root.Clock.Now;
        _hasLastFrameTime = true;
        _animTimer = Root.Clock.Schedule(TimeSpan.FromMilliseconds(FrameIntervalMs), OnAnimTick);
    }

    private void StopLoop()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _hasLastFrameTime = false;
    }

    private void OnAnimTick()
    {
        _animTimer = null;
        if (!IsMounted || Root?.Clock is null)
        {
            _hasLastFrameTime = false;
            return;
        }

        var now = Root.Clock.Now;
        double dt = _hasLastFrameTime ? (now - _lastFrameTime).TotalSeconds : FrameIntervalMs / 1000.0;
        _lastFrameTime = now;
        _hasLastFrameTime = true;
        dt = Math.Clamp(dt, 1.0 / 240.0, 0.05);

        bool stillMoving = StepSimulation(dt);

        if (stillMoving)
        {
            _animTimer = Root.Clock.Schedule(TimeSpan.FromMilliseconds(FrameIntervalMs), OnAnimTick);
        }
        else
        {
            _hasLastFrameTime = false;
        }
    }

    private bool StepSimulation(double dt)
    {
        bool moving = false;
        for (int i = 0; i < _entries.Count; i++)
        {
            var entry = _entries[i];
            if (!(_dragModel.IsDragging && ReferenceEquals(entry, _dragEntry)))
            {
                moving |= entry.Y.Step(dt);
            }
            moving |= entry.Height.Step(dt);
            moving |= entry.Depth.Step(dt);
            moving |= entry.Fade.Step(dt);
        }

        // Once a released non-dismissed drag springs completely back to 0, unlink lower levels.
        if (_linked && !_dragModel.IsDragging)
        {
            var top = Top;
            if (top is null || (!top.Y.IsMoving && Math.Abs(top.Y.Value) < 0.05))
            {
                _linked = false;
            }
        }

        UpdateReference(snap: false);
        moving |= _reference.Step(dt);
        moving |= _scrimFade.Step(dt);

        bool removedAny = RemoveFinished(bumpState: true);
        ApplyImperativeStyles();

        return moving || (removedAny && IsAnyAnimationMoving());
    }

    private void SnapAll(bool bumpIfChanged)
    {
        StopLoop();
        for (int i = 0; i < _entries.Count; i++)
        {
            var entry = _entries[i];
            entry.Y.Jump(entry.Y.Target);
            entry.Height.Jump(entry.Height.Target);
            entry.Depth.Jump(entry.Depth.Target);
            entry.Fade.Jump(entry.Fade.Target);
        }
        _linked = false;
        UpdateReference(snap: true);
        _reference.Jump(_reference.Target);
        _scrimFade.Jump(_scrimFade.Target);
        RemoveFinished(bumpState: bumpIfChanged);
        ApplyImperativeStyles();
    }

    private void UpdateReference(bool snap)
    {
        var top = Top;
        if (top is null || (!top.Measured && top.Height.Value <= 0.5))
        {
            return;
        }
        double layerH = _hostSize.Height > 1f ? _hostSize.Height : DefaultFallbackHeight;
        double target = SheetStackLayout.LayoutTop(layerH, top.Height.Value, _dialog);
        if (!_referenceValid || snap)
        {
            _referenceValid = true;
            _reference.Jump(target);
            return;
        }
        _reference.To(target, SheetStackMotion.Depth);
    }

    private bool RemoveFinished(bool bumpState)
    {
        bool changed = false;
        for (int i = _entries.Count - 1; i >= 0; i--)
        {
            var entry = _entries[i];
            if (!entry.Exiting)
            {
                continue;
            }
            bool gone = (!entry.Fade.IsMoving && entry.Fade.Value <= 0.001)
                || (!entry.Y.IsMoving && !entry.Fade.IsMoving);
            if (gone)
            {
                _entries.RemoveAt(i);
                changed = true;
            }
        }

        bool nowIdle = _entries.Count == 0 && !_scrimFade.IsMoving && _scrimFade.Value <= 0.001;
        if (nowIdle)
        {
            _scrimOpacity = 0.0;
            changed = true;
        }

        if (changed && bumpState && IsMounted)
        {
            _mountRev.Value = _mountRev.Peek() + 1;
        }

        return changed;
    }

    private bool IsAnyAnimationMoving()
    {
        if (_scrimFade.IsMoving || _reference.IsMoving)
        {
            return true;
        }
        for (int i = 0; i < _entries.Count; i++)
        {
            var e = _entries[i];
            if (e.Y.IsMoving || e.Height.IsMoving || e.Depth.IsMoving || e.Fade.IsMoving || e.PendingEnter)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Imperatively applies every level's geometry, transform, opacity, dim, and scrim paint with zero DOM rebuilds.</summary>
    private void ApplyImperativeStyles()
    {
        var level = ResolveMotionLevel(subscribe: false);
        bool fullPose = level != ArcMotionLevel.Reduced;
        double layerW = _hostSize.Width > 1f ? _hostSize.Width : DefaultFallbackWidth;
        double layerH = _hostSize.Height > 1f ? _hostSize.Height : DefaultFallbackHeight;
        double panelW = SheetStackLayout.PanelWidth(_metrics, layerW, _dialog);
        double panelLeft = Math.Max(0.0, (layerW - panelW) * 0.5);

        var top = Top;
        double p = _linked && top is not null
            ? SheetStackLayout.DragProgress(top.Y.Value, top.Height.Value)
            : 0.0;

        string leftCss = FormattableString.Invariant($"{panelLeft:0.##}px");
        string widthCss = FormattableString.Invariant($"{panelW:0.##}px");

        for (int k = 0; k < _entries.Count; k++)
        {
            var entry = _entries[k];
            if (entry.WrapRef.Current is not { } wrapEl)
            {
                continue;
            }

            double avail = entry.Exiting
                ? Math.Max(entry.Height.Value, 0.0)
                : SheetStackLayout.AvailableHeight(_metrics, layerH, _dialog, entry.Index);
            double h = entry.Height.Value > 0.5 ? entry.Height.Value : Math.Min(avail, 320.0);
            double ownTop = SheetStackLayout.LayoutTop(layerH, h, _dialog);
            double refTop = _referenceValid ? _reference.Value : ownTop;
            double depth = entry.Depth.Value;
            if (_linked && !entry.Exiting && !ReferenceEquals(entry, top))
            {
                depth -= p;
            }

            var pose = SheetStackLayout.Pose(_metrics, _dialog, depth, refTop, ownTop, fullPose);
            double fade = Math.Clamp(entry.Fade.Value, 0.0, 1.0);
            double scale = pose.Scale;
            if (level == ArcMotionLevel.Full && _dialog)
            {
                scale *= SheetStackMotion.DialogEnterScale + (1.0 - SheetStackMotion.DialogEnterScale) * fade;
            }
            double ty = pose.TranslateY + entry.Y.Value;

            string topCss = FormattableString.Invariant($"{ownTop:0.##}px");
            string maxHCss = FormattableString.Invariant($"{avail:0.##}px");
            string? heightCss = entry.Height.IsMoving && entry.Height.Value > 1.0
                ? FormattableString.Invariant($"{entry.Height.Value:0.##}px")
                : null;
            string transformCss = FormattableString.Invariant($"translateY({ty:0.###}px) scale({scale:0.#####})");
            string opacityCss = FormattableString.Invariant($"{(entry.PendingEnter ? 0.0 : fade):0.####}");
            bool isTop = !entry.Exiting && ReferenceEquals(entry, top);
            string pointerCss = isTop ? "auto" : "none";
            string zIndexCss = (k + 1).ToString(CultureInfo.InvariantCulture);

            if (!string.Equals(entry.LastLeft, leftCss, StringComparison.Ordinal))
            {
                entry.LastLeft = leftCss;
                wrapEl.SetStyleOverride("left", leftCss);
            }
            if (!string.Equals(entry.LastTop, topCss, StringComparison.Ordinal))
            {
                entry.LastTop = topCss;
                wrapEl.SetStyleOverride("top", topCss);
            }
            if (!string.Equals(entry.LastWidth, widthCss, StringComparison.Ordinal))
            {
                entry.LastWidth = widthCss;
                wrapEl.SetStyleOverride("width", widthCss);
            }
            if (!string.Equals(entry.LastMaxHeight, maxHCss, StringComparison.Ordinal))
            {
                entry.LastMaxHeight = maxHCss;
                wrapEl.SetStyleOverride("max-height", maxHCss);
            }
            if (!string.Equals(entry.LastHeight, heightCss, StringComparison.Ordinal))
            {
                entry.LastHeight = heightCss;
                wrapEl.SetStyleOverride("height", heightCss);
            }
            if (!string.Equals(entry.LastTransform, transformCss, StringComparison.Ordinal))
            {
                entry.LastTransform = transformCss;
                wrapEl.SetStyleOverride("transform", transformCss);
            }
            if (!string.Equals(entry.LastOpacity, opacityCss, StringComparison.Ordinal))
            {
                entry.LastOpacity = opacityCss;
                wrapEl.SetStyleOverride("opacity", opacityCss);
            }
            if (!string.Equals(entry.LastPointerEvents, pointerCss, StringComparison.Ordinal))
            {
                entry.LastPointerEvents = pointerCss;
                wrapEl.SetStyleOverride("pointer-events", pointerCss);
            }
            if (!string.Equals(entry.LastZIndex, zIndexCss, StringComparison.Ordinal))
            {
                entry.LastZIndex = zIndexCss;
                wrapEl.SetStyleOverride("z-index", zIndexCss);
            }

            string dimCss = FormattableString.Invariant($"{pose.Dim:0.####}");
            if (entry.DimRef.Current is { } dimEl && !string.Equals(entry.LastDimOpacity, dimCss, StringComparison.Ordinal))
            {
                entry.LastDimOpacity = dimCss;
                dimEl.SetStyleOverride("opacity", dimCss);
            }
        }

        double scrim = Math.Clamp(_scrimFade.Value, 0.0, 1.0);
        if (_linked && top is not null && LiveCount == 1)
        {
            scrim *= 1.0 - p;
        }
        if (Math.Abs(scrim - _scrimOpacity) > 1e-4)
        {
            _scrimOpacity = scrim;
            (_scrimRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private void PaintScrim(in DrawingSurfacePaintContext ctx)
    {
        double opacity = Math.Clamp(_scrimOpacity, 0.0, 1.0);
        if (opacity <= 0.001)
        {
            return;
        }
        var tokens = ArcThemeManager.PeekTokens();
        double baseAlpha = tokens.IsDark ? 0.56 : 0.32;
        Color fill = Oklch.ToColor(0.0, 0.0, 0.0, baseAlpha * opacity);
        ctx.DrawingContext.FillRect(new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), fill);
    }

    #endregion

    #region Drag, Scrim, Declarative Triggers, Keyboard & Focus

    private void OnScrimPointerDown(PointerEvent e)
    {
        if (Top is null)
        {
            return;
        }
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left && (e.Buttons & PointerButtons.Left) == 0)
        {
            return;
        }
        e.PreventDefault();
        e.StopPropagation();
        PopTop(SheetStackChangeReason.ScrimPress);
    }

    private void OnDeclarativeTriggerClick(PointerEvent e)
    {
        if (e.DefaultPrevented || e.Target is null)
        {
            return;
        }
        for (Element? cur = e.Target; cur is not null; cur = cur.Parent)
        {
            string? targetSheet = cur.GetAttribute("data-open-sheet");
            if (!string.IsNullOrEmpty(targetSheet))
            {
                if (RequestPush(targetSheet, cur))
                {
                    e.PreventDefault();
                    e.StopPropagation();
                }
                return;
            }
            if (ReferenceEquals(cur, _rootRef.Current) || ReferenceEquals(cur, _layerRef.Current))
            {
                break;
            }
        }
    }

    private void OnStackKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented || LiveCount == 0 || _dragModel.IsDragging)
        {
            return;
        }

        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            e.PreventDefault();
            e.StopPropagation();
            PopTop(SheetStackChangeReason.Escape);
            return;
        }

        if (string.Equals(e.Key, "Tab", StringComparison.Ordinal) && Top?.WrapRef.Current is { } topSheet)
        {
            TrapTabInSheet(e, topSheet);
        }
    }

    private static void TrapTabInSheet(KeyEvent e, Element topSheet)
    {
        var focusables = new List<Element>();
        CollectFocusables(topSheet, focusables);
        if (focusables.Count == 0)
        {
            return;
        }
        var current = e.Target;
        int idx = -1;
        for (int i = 0; i < focusables.Count; i++)
        {
            if (ReferenceEquals(focusables[i], current))
            {
                idx = i;
                break;
            }
        }
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        if (idx < 0)
        {
            e.PreventDefault();
            (shift ? focusables[^1] : focusables[0]).Focus();
            return;
        }
        if (shift && idx == 0)
        {
            e.PreventDefault();
            focusables[^1].Focus();
        }
        else if (!shift && idx == focusables.Count - 1)
        {
            e.PreventDefault();
            focusables[0].Focus();
        }
    }

    private static void CollectFocusables(Element root, List<Element> result)
    {
        for (int i = 0; i < root.Children.Count; i++)
        {
            var child = root.Children[i];
            if (IsFocusableElement(child))
            {
                result.Add(child);
            }
            CollectFocusables(child, result);
        }
    }

    private static bool IsFocusableElement(Element el)
    {
        if (el.GetAttribute("disabled") is not null || string.Equals(el.GetAttribute("aria-disabled"), "true", StringComparison.Ordinal))
        {
            return false;
        }
        string tag = el.Tag;
        if (string.Equals(tag, "button", StringComparison.OrdinalIgnoreCase)
            || string.Equals(tag, "input", StringComparison.OrdinalIgnoreCase)
            || string.Equals(tag, "textarea", StringComparison.OrdinalIgnoreCase)
            || string.Equals(tag, "select", StringComparison.OrdinalIgnoreCase)
            || string.Equals(tag, "a", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        return el.GetAttribute("tabindex") is { Length: > 0 } tab && int.TryParse(tab, CultureInfo.InvariantCulture, out int tv) && tv >= 0;
    }

    private void MoveFocus(bool pushed, SheetEntry? lowestRemoved, SheetStackChangeReason reason)
    {
        _ = reason;
        var top = Top;
        if (pushed)
        {
            top?.WrapRef.Current?.Focus();
            return;
        }
        if (lowestRemoved is null)
        {
            return;
        }
        if (lowestRemoved.Opener is { } opener && (opener.Parent is not null || ReferenceEquals(opener, Root?.RootElement)) && IsReachable(opener))
        {
            opener.Focus();
            return;
        }
        top?.WrapRef.Current?.Focus();
    }

    private bool IsReachable(Element element)
    {
        var top = Top;
        for (int i = 0; i < _entries.Count; i++)
        {
            var entry = _entries[i];
            if (entry.WrapRef.Current is { } sheetEl && sheetEl.IsInclusiveAncestorOf(element))
            {
                return !entry.Exiting && ReferenceEquals(entry, top);
            }
        }
        return true;
    }

    private bool CanBeginDrag(PointerEvent e)
    {
        var top = Top;
        if (top is null || top.WrapRef.Current is not { } sheetEl || e.Target is null)
        {
            return false;
        }
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left && (e.Buttons & PointerButtons.Left) == 0)
        {
            return false;
        }
        if (!sheetEl.IsInclusiveAncestorOf(e.Target))
        {
            return false;
        }

        // Walk from target up to sheet: inputs, textareas, sliders, and data-sheet-drag-excluded opt out.
        for (Element? cur = e.Target; cur is not null && !ReferenceEquals(cur, sheetEl); cur = cur.Parent)
        {
            if (string.Equals(cur.Tag, "input", StringComparison.OrdinalIgnoreCase)
                || string.Equals(cur.Tag, "textarea", StringComparison.OrdinalIgnoreCase)
                || string.Equals(cur.Tag, "select", StringComparison.OrdinalIgnoreCase)
                || string.Equals(cur.GetAttribute("data-sheet-drag-excluded"), "true", StringComparison.Ordinal)
                || string.Equals(cur.GetAttribute("role"), "slider", StringComparison.Ordinal))
            {
                return false;
            }
            string? slot = cur.GetAttribute("data-slot");
            if (slot is not null && slot.StartsWith("arc-slider", StringComparison.Ordinal))
            {
                return false;
            }
        }

        _pressInBody = top.BodyRef.Current is { } bodyEl && bodyEl.IsInclusiveAncestorOf(e.Target);
        if (_pressInBody && top.ScrollController.OffsetY > 0.5)
        {
            return false;
        }

        return true;
    }

    private bool CanStartDrag(PointerType pointerType, double travel)
    {
        if (pointerType != PointerType.Touch || !_pressInBody || travel >= 0.0 || Top is not { } top)
        {
            return true;
        }
        return top.ScrollController.ContentSize.Height <= top.ScrollController.ViewportSize.Height + 0.5;
    }

    private double ResolveEventTimeSeconds(PointerEvent e)
    {
        if (e.Timestamp > TimeSpan.Zero)
        {
            return e.Timestamp.TotalSeconds;
        }
        return Root?.Clock?.Now.TotalSeconds ?? 0.0;
    }

    private void OnLayerPointerDownCapture(PointerEvent e)
    {
        if (_dragModel.IsDragging)
        {
            return;
        }
        if (_dragModel.IsPressed)
        {
            CancelActiveDrag(springBack: false);
        }
        if (!CanBeginDrag(e))
        {
            return;
        }
        _activePointerId = e.PointerId;
        _activePointerType = e.PointerType;
        _dragRejected = false;
        _dragModel.Press(e.Position.Y, ResolveEventTimeSeconds(e));
    }

    private void OnLayerPointerMoveCapture(PointerEvent e)
    {
        if (e.PointerId != _activePointerId || !_dragModel.IsPressed || _dragRejected)
        {
            return;
        }
        if (e.PointerType == PointerType.Mouse && (e.Buttons & PointerButtons.Left) == 0)
        {
            FinishDrag(e);
            return;
        }

        bool started = _dragModel.Move(e.Position.Y, ResolveEventTimeSeconds(e));
        if (started)
        {
            if (!CanStartDrag(_activePointerType, _dragModel.Travel))
            {
                _dragModel.Cancel();
                _dragRejected = true;
                _activePointerId = -1;
                return;
            }
            var top = Top;
            if (top is null)
            {
                _dragModel.Cancel();
                _activePointerId = -1;
                return;
            }
            _layerRef.Current?.SetPointerCapture(e.PointerId);
            _dragEntry = top;
            _linked = true;
            _dragBase = Math.Max(0.0, top.Y.Value);
            top.Y.Jump(top.Y.Value);
            top.WrapRef.Current?.SetAttributeOverride("data-dragging", "true");
        }

        if (_dragModel.IsDragging)
        {
            e.PreventDefault();
            e.StopPropagation();
            if (_dragEntry is { Exiting: false } top && ReferenceEquals(top, Top))
            {
                double h = top.Height.Value > 1.0 ? top.Height.Value : 300.0;
                top.Y.Jump(SheetStackDragModel.Display(_dragBase + _dragModel.RawOffset, h, top.Sheet.IsDismissible));
                ApplyImperativeStyles();
            }
        }
    }

    private void OnLayerPointerUpCapture(PointerEvent e)
    {
        if (e.PointerId != _activePointerId || !_dragModel.IsPressed)
        {
            return;
        }
        if (_dragModel.IsDragging)
        {
            e.PreventDefault();
            e.StopPropagation();
        }
        FinishDrag(e);
    }

    private void OnLayerPointerCancel(PointerEvent e)
    {
        if (e.PointerId != _activePointerId)
        {
            return;
        }
        CancelActiveDrag(springBack: true);
    }

    private void FinishDrag(PointerEvent e)
    {
        bool wasDragging = _dragModel.IsDragging;
        double now = ResolveEventTimeSeconds(e);
        if (wasDragging)
        {
            _dragModel.Move(e.Position.Y, now);
        }
        double velocity = _dragModel.Release(now);
        long pointerId = _activePointerId;
        _activePointerId = -1;
        if (pointerId >= 0)
        {
            _layerRef.Current?.ReleasePointerCapture(pointerId);
        }

        var top = _dragEntry;
        _dragEntry = null;
        if (!wasDragging || top is not { Exiting: false } || !ReferenceEquals(top, Top))
        {
            return;
        }

        top.WrapRef.Current?.SetAttributeOverride("data-dragging", "false");
        double h = top.Height.Value > 1.0 ? top.Height.Value : 300.0;
        var decision = SheetStackDragModel.Decide(top.Y.Value, velocity, h, top.Sheet.IsDismissible);
        top.Y.Velocity = velocity;
        if (decision == SheetStackRelease.Dismiss)
        {
            PopTop(SheetStackChangeReason.Drag);
            return;
        }
        SpringBack(top);
    }

    private void CancelActiveDrag(bool springBack)
    {
        bool wasDragging = _dragModel.IsDragging;
        _dragModel.Cancel();
        long pointerId = _activePointerId;
        _activePointerId = -1;
        if (pointerId >= 0)
        {
            _layerRef.Current?.ReleasePointerCapture(pointerId);
        }
        var top = _dragEntry;
        _dragEntry = null;
        if (wasDragging && top is { Exiting: false })
        {
            top.WrapRef.Current?.SetAttributeOverride("data-dragging", "false");
            if (springBack)
            {
                top.Y.Velocity = 0.0;
                SpringBack(top);
            }
        }
    }

    private void SpringBack(SheetEntry top)
    {
        var level = ResolveMotionLevel(subscribe: false);
        if (level == ArcMotionLevel.Full)
        {
            top.Y.To(0.0, SheetStackMotion.Rise);
        }
        else
        {
            top.Y.Jump(0.0);
            _linked = false;
        }
        ApplyImperativeStyles();
        EnsureLoop();
    }

    #endregion

    #region Helpers

    private SheetEntry? Top
    {
        get
        {
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                if (!_entries[i].Exiting)
                {
                    return _entries[i];
                }
            }
            return null;
        }
    }

    private int LiveCount
    {
        get
        {
            int n = 0;
            for (int i = 0; i < _entries.Count; i++)
            {
                if (!_entries[i].Exiting) n++;
            }
            return n;
        }
    }

    private SheetEntry? FindEntry(string id)
    {
        for (int i = 0; i < _entries.Count; i++)
        {
            if (string.Equals(_entries[i].Sheet.Id, id, StringComparison.Ordinal))
            {
                return _entries[i];
            }
        }
        return null;
    }

    private ArcMotionLevel ResolveMotionLevel(bool subscribe)
    {
        if (MotionLevel.HasValue)
        {
            return MotionLevel.Value;
        }
        return subscribe ? ArcThemeManager.MotionLevel : ArcThemeManager.PeekTokens().MotionLevel;
    }

    private bool ResolveInitialDialogMode()
    {
        if (Mode == SheetStackMode.Dialog) return true;
        if (Mode == SheetStackMode.Sheet) return false;
        return SheetStackLayout.IsDialog(Mode, _hostSize.Width, Breakpoint);
    }

    private static SheetStackSheet? FindSheet(IReadOnlyList<SheetStackSheet> sheets, string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < sheets.Count; i++)
        {
            if (string.Equals(sheets[i].Id, id, StringComparison.Ordinal))
            {
                return sheets[i];
            }
        }
        return null;
    }

    private static int IndexOf(string[] items, string id)
    {
        for (int i = 0; i < items.Length; i++)
        {
            if (string.Equals(items[i], id, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    private static bool ContainsId(List<string> items, string id)
    {
        for (int i = 0; i < items.Count; i++)
        {
            if (string.Equals(items[i], id, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private static string[] Take(string[] items, int count)
    {
        var result = new string[count];
        Array.Copy(items, result, count);
        return result;
    }

    private static string[] CopyArray(IReadOnlyList<string> source)
    {
        var arr = new string[source.Count];
        for (int i = 0; i < source.Count; i++)
        {
            arr[i] = source[i];
        }
        return arr;
    }

    private static bool SequenceEqual(IReadOnlyList<string>? a, IReadOnlyList<string>? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (!string.Equals(a[i], b[i], StringComparison.Ordinal)) return false;
        }
        return true;
    }

    #endregion
}
