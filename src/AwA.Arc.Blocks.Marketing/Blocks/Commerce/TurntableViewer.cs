using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Interactive 48-frame 360° product turntable card matching official Arc UI
/// (<c>uiarc.dev/components/blocks/turntable-viewer</c>):
/// features the Halden One hand-blown glass speaker on a machined aluminium base with micro-perforated grille,
/// pointer/touch/keyboard rotation with continuous fractional frame blending and ~340 ms exponential coasting,
/// live side &amp; angle readout crossfading in-place from the initial drag hint, Frosted / Clear / Smoked glass
/// finish switcher with ghost-layer crossfade at the exact same angle and self-drawn glass-pane swatches,
/// optional 2.4 s intro spin, 3-column specs row, and per-finish Add to bag feedback.
/// </summary>
public sealed partial class TurntableViewer : Component
{
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private static readonly SvgDocument s_chevronsLeftRightIcon = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"14\" height=\"14\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"m9 7-5 5 5 5\"/><path d=\"m15 7 5 5-5 5\"/></svg>");

    // Discrete UI state (never mutated inside Build -> zero AW1005)
    private readonly State<string?> _uncontrolledMaterial = new((string?)null);
    private readonly State<bool> _hasInteracted = new(false);
    private readonly State<string> _readoutText = new("0° · Front");
    private readonly State<int> _addedRevision = new(0);
    private readonly State<string> _announcement = new("");

    private readonly HashSet<string> _addedFinishes = new(StringComparer.Ordinal);
    private readonly string _hintId = BlockParts.NextId("arc-turntable-hint");

    // Direct DOM/surface refs for zero-rebuild 60 Hz animation
    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _canvasRef = new();
    private readonly Ref<Element> _handleRef = new();
    private readonly Ref<Element> _pillRef = new();
    private readonly List<Ref<Element>> _radioRefs = new();

    private readonly Action<DrawingSurfacePaintContext> _paintStageDelegate;
    private readonly Action _tickAction;

    // Continuous motion & physics state (plain fields, never State<T>)
    private double _currentView;
    private int _frameCount = TurntableViewerDefaults.DefaultFrameCount;
    private TurntableMaterial _activeMaterial = TurntableViewerDefaults.DefaultMaterials[0];
    private int _activeIndex;
    private int _materialCount = TurntableViewerDefaults.DefaultMaterials.Length;
    private string? _lastCommittedMaterialId;

    // Pointer / touch drag state
    private long _dragPointerId = -1;
    private bool _isDragging;
    private bool _pendingTouchSlop;
    private double _dragStartX;
    private double _dragStartY;
    private double _dragStartView;
    private double _lastDragX;
    private double _lastDragTimeSec;
    private double _dragVelocityViewsPerSec;

    // Exponential coasting state (~340 ms)
    private bool _coastActive;
    private double _coastStartView;
    private double _coastTargetView;
    private double _coastElapsed;
    private double _coastDuration = TurntableViewerMath.CoastDurationSeconds;

    // 2.4 s intro spin state
    private bool _introActive;
    private double _introElapsed;
    private double _introStartView;
    private bool _introPlayedOrCancelled;

    // Material ghost crossfade state (~220 ms)
    private TurntableMaterial? _ghostMaterial;
    private double _ghostView;
    private double _ghostElapsed;
    private float _ghostOpacity;

    // Finish highlight pill spring glide state (ArcMotionPresets.Morph for pointer, instant for keyboard)
    private bool _pillInitialized;
    private double _pillPos;
    private double _pillVel;
    private double _pillTarget;
    private bool _pendingInstantPillSnap;

    // Cached ARIA strings to skip redundant attribute overrides
    private string? _lastAriaValueNow;
    private string? _lastAriaValueText;
    private string? _lastPillTransform;

    private IDisposable? _animTimer;

    // ---- Internal diagnostics for tests ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal double CurrentView => _currentView;
    internal double CurrentAngleDegrees => TurntableViewerMath.ViewToDegrees(_currentView, _frameCount);
    internal string ActiveMaterialId => _activeMaterial.Id;
    internal bool IsAnimating => _animTimer is not null;
    internal bool IsCoasting => _coastActive;
    internal bool IsIntroActive => _introActive;
    internal float GhostOpacity => _ghostOpacity;

    /// <summary>Creates a new <see cref="TurntableViewer"/> with default Halden One product and glass finishes.</summary>
    public TurntableViewer()
    {
        _paintStageDelegate = PaintStage;
        _tickAction = OnAnimationTick;
    }

    /// <summary>
    /// Generates light and dark frame URL lists (<c>{basePath}/light-{id}-00.webp</c>..<c>-47.webp</c>
    /// and <c>{basePath}/dark-{id}-00.webp</c>..<c>-47.webp</c>).
    /// </summary>
    public static TurntableFrameSet TurntableFrames(string id, string basePath, int count = 48)
        => TurntableViewerDefaults.BuildFrameSet(id, basePath, count);

    /// <summary>Product title, price, description, and up to three specifications.</summary>
    public TurntableProduct Product { get; set; } = TurntableViewerDefaults.DefaultProduct;

    /// <summary>Selectable material finishes and their frame sequences.</summary>
    public IReadOnlyList<TurntableMaterial> Materials { get; set; } = TurntableViewerDefaults.DefaultMaterials;

    /// <summary>Controlled active finish ID.</summary>
    public string? Material { get; set; }

    /// <summary>Initial finish ID when uncontrolled (defaults to the first material).</summary>
    public string? DefaultMaterial { get; set; }

    /// <summary>Raised when the user selects a finish.</summary>
    public Action<string>? OnMaterialChange { get; set; }

    /// <summary>Plays one smooth 2.4 s intro revolution on first mount unless reduced motion is active or the user interacts.</summary>
    public bool Intro { get; set; } = true;

    /// <summary>Raised with the active material ID when Add to bag is clicked.</summary>
    public Action<string>? OnAddToBag { get; set; }

    /// <summary>Additional CSS classes merged onto the outer centering wrapper.</summary>
    public string? Class { get; set; }

    /// <summary>Additional unmatched attributes applied to the outer wrapper.</summary>
    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        base.OnMount();

        var motion = ArcThemeManager.Peek().MotionLevel;
        if (Intro && !_introPlayedOrCancelled && !_hasInteracted.Peek() && motion == ArcMotionLevel.Full && Root?.Clock is not null)
        {
            _introActive = true;
            _introElapsed = 0.0;
            _introStartView = _currentView;
            EnsureAnim();
        }
    }

    protected override void OnUnmount()
    {
        StopAnim();
        if (_dragPointerId >= 0)
        {
            _handleRef.Current?.ReleasePointerCapture(_dragPointerId);
            _dragPointerId = -1;
        }
        _isDragging = false;
        _pendingTouchSlop = false;
        base.OnUnmount();
    }

    protected override Node Build()
    {
        BuildCount++;

        // Subscribe to theme tokens & motion level for live Light/Dark & Reduced/Off updates
        var tokens = ArcThemeManager.Tokens;
        var motion = tokens.MotionLevel;
        bool fullMotion = motion == ArcMotionLevel.Full;
        bool isDark = tokens.IsDark;

        var product = Product ?? TurntableViewerDefaults.DefaultProduct;
        var materials = Materials is { Count: > 0 } ? Materials : TurntableViewerDefaults.DefaultMaterials;
        int activeIdx = ResolveActiveMaterialIndex(materials);
        var activeMat = materials[activeIdx];
        int frameCount = TurntableViewerDefaults.ResolveFrameCount(activeMat, isDark);

        bool interacted = _hasInteracted.Value;
        string readout = _readoutText.Value;
        _ = _addedRevision.Value;
        bool isAdded = _addedFinishes.Contains(activeMat.Id);

        // Keep plain render fields synchronized without mutating any State<T>
        var previousMat = _activeMaterial;
        string? previousId = _lastCommittedMaterialId;
        _activeMaterial = activeMat;
        _activeIndex = activeIdx;
        _materialCount = materials.Count;
        _frameCount = frameCount;
        _currentView = TurntableViewerMath.WrapView(_currentView, frameCount);

        if (!_pillInitialized)
        {
            _pillInitialized = true;
            _pillPos = activeIdx;
            _pillTarget = activeIdx;
            _pillVel = 0.0;
            _lastCommittedMaterialId = activeMat.Id;
        }

        // Sync controlled or external material changes and motion downgrades cleanly in UseEffect
        string activeIdCaptured = activeMat.Id;
        int activeIdxCaptured = activeIdx;
        UseEffect(() =>
        {
            if (previousId is not null && !string.Equals(previousId, activeIdCaptured, StringComparison.Ordinal))
            {
                _lastCommittedMaterialId = activeIdCaptured;
                if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
                {
                    StartGhostCrossfade(previousMat, _currentView);
                }
                else
                {
                    ClearGhostCrossfade();
                }

                MovePillTo(activeIdxCaptured, instant: _pendingInstantPillSnap || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full);
                _pendingInstantPillSnap = false;
                InvalidateStageCanvas();
            }
            else
            {
                _lastCommittedMaterialId = activeIdCaptured;
                if (Math.Abs(_pillTarget - activeIdxCaptured) > 0.001)
                {
                    MovePillTo(activeIdxCaptured, instant: _pendingInstantPillSnap || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full);
                    _pendingInstantPillSnap = false;
                }
            }
            return null;
        }, activeIdCaptured, activeIdxCaptured);

        UseEffect(() =>
        {
            if (motion != ArcMotionLevel.Full)
            {
                StopReducedMotionAnimations();
            }
            InvalidateStageCanvas();
            return null;
        }, motion, isDark);

        EnsureRadioRefs(materials.Count);

        double currentDeg = TurntableViewerMath.ViewToDegrees(_currentView, frameCount);
        string ariaNow = TurntableViewerMath.FormatDegrees(currentDeg);
        string ariaMax = TurntableViewerMath.FormatAriaValueMax(frameCount);
        string ariaValueText = TurntableViewerMath.FormatAriaValueText(_currentView, frameCount);
        string liveReadout = interacted ? readout : TurntableViewerMath.FormatReadout(_currentView, frameCount);

        // ---- 1. Portrait 4:5 Turntable Stage ----
        var canvas = new DrawingSurface(_paintStageDelegate)
        {
            Ref = _canvasRef,
            Width = 404f,
            Height = 505f,
            ClipToBounds = true,
            Class = "pointer-events-none absolute inset-0 h-full w-full block select-none",
        };
        canvas.Attributes["data-slot"] = "arc-turntable-canvas";
        canvas.Attributes["aria-hidden"] = "true";

        // Accessible product image description (preserves alt text for screen readers while canvas is aria-hidden)
        var posterA11y = new Span
        {
            Class = "sr-only",
            Children = [new UIText(activeMat.Alt)],
        };
        posterA11y.Attributes["data-slot"] = "arc-turntable-poster";
        posterA11y.Attributes["role"] = "img";
        posterA11y.Attributes["aria-label"] = activeMat.Alt;

        // Interactive slider overlay covering the stage
        var handle = new Div
        {
            Ref = _handleRef,
            TabIndex = 0,
            Class = "arc-turntable-handle absolute inset-0 z-[2] select-none",
            Style = "border-radius: inherit;",
            OnPointerDown = HandleStagePointerDown,
            OnPointerMove = HandleStagePointerMove,
            OnPointerUp = HandleStagePointerUp,
            OnPointerCancel = HandleStagePointerCancel,
            OnKeyDown = HandleStageKeyDown,
        };
        handle.Attributes["data-slot"] = "arc-turntable-handle";
        handle.Attributes["data-dragging"] = _isDragging ? "true" : "false";
        handle.Attributes["data-angle"] = ariaNow;
        handle.Attributes["data-view"] = TurntableViewerMath.NearestView(_currentView, frameCount).ToString(CultureInfo.InvariantCulture);
        handle.Attributes["role"] = "slider";
        handle.Attributes["aria-label"] = "Turn " + product.Name;
        handle.Attributes["aria-describedby"] = _hintId;
        handle.Attributes["aria-orientation"] = "horizontal";
        handle.Attributes["aria-valuemin"] = "0";
        handle.Attributes["aria-valuemax"] = ariaMax;
        handle.Attributes["aria-valuenow"] = ariaNow;
        handle.Attributes["aria-valuetext"] = ariaValueText;

        // Single shared grid cell footer: "Drag to rotate" crossfades cleanly into live side & angle readout (zero layout shift)
        var hintSpan = new Span
        {
            Id = _hintId,
            Class = "arc-turntable-hint inline-flex items-center justify-center gap-1 whitespace-nowrap text-xs leading-4 text-muted",
            Style = interacted ? "grid-area: 1 / 1; opacity: 0;" : "grid-area: 1 / 1; opacity: 1;",
            Children =
            [
                BlockParts.Glyph(s_chevronsLeftRightIcon, "size-3.5 shrink-0 pointer-events-none"),
                new UIText("Drag to rotate"),
            ],
        };
        hintSpan.Attributes["data-slot"] = "arc-turntable-hint";
        hintSpan.Attributes["data-hidden"] = interacted ? "true" : "false";

        var readoutSpan = new Span
        {
            Class = "arc-turntable-readout inline-flex items-center justify-center whitespace-nowrap text-xs leading-4 text-secondary tabular-nums",
            Style = interacted ? "grid-area: 1 / 1; opacity: 1;" : "grid-area: 1 / 1; opacity: 0;",
            Children = [new UIText(liveReadout)],
        };
        readoutSpan.Attributes["data-slot"] = "arc-turntable-readout";
        readoutSpan.Attributes["data-shown"] = interacted ? "true" : "false";
        readoutSpan.Attributes["aria-hidden"] = "true";

        var foot = new Div
        {
            Class = "pointer-events-none absolute inset-x-0 bottom-0 z-[1] flex justify-center px-4 pb-4",
            Children =
            [
                new Span
                {
                    Class = "grid justify-items-center",
                    Children = [hintSpan, readoutSpan],
                },
            ],
        };
        foot.Attributes["data-slot"] = "arc-turntable-foot";

        var stage = new Div
        {
            Ref = _stageRef,
            Class = "relative w-full overflow-hidden bg-surface select-none",
            Style = "aspect-ratio: 4 / 5; border-radius: calc(var(--arc-radius-surface) - 8px);",
            Children = [posterA11y, canvas, foot, handle],
        };
        stage.Attributes["data-slot"] = "arc-turntable-stage";
        stage.Attributes["data-material"] = activeMat.Id;

        // ---- 2. Product Intro (Name, Price, Description) ----
        var intro = new Div
        {
            Class = "flex flex-col gap-1",
            Children =
            [
                new Div
                {
                    Class = "flex items-baseline justify-between gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "text-lg font-medium tracking-[-0.01em] leading-[1.3] text-foreground truncate",
                            Children = [new UIText(product.Name)],
                        },
                        new Span
                        {
                            Class = "text-base font-normal text-foreground tabular-nums shrink-0",
                            Children = [new UIText(product.Price)],
                        },
                    ],
                },
                new Div
                {
                    Class = "text-sm text-secondary leading-relaxed",
                    Children = [new UIText(product.Description)],
                },
            ],
        };
        intro.Attributes["data-slot"] = "arc-turntable-intro";

        // ---- 3. 3-Column Specs Row ----
        var bodyChildren = new NodeList { intro };

        if (product.Specs is { Count: > 0 } specs)
        {
            int specCount = Math.Min(3, specs.Count);
            var specNodes = new NodeList(specCount);
            for (int i = 0; i < specCount; i++)
            {
                var spec = specs[i];
                var item = new Div
                {
                    Class = "flex flex-col gap-1 min-w-0",
                    Children =
                    [
                        new Span { Class = "text-xs leading-4 text-muted truncate", Children = [new UIText(spec.Label)] },
                        new Span { Class = "text-sm leading-5 font-medium text-foreground tabular-nums truncate", Children = [new UIText(spec.Value)] },
                    ],
                };
                item.Attributes["data-slot"] = "arc-turntable-spec";
                specNodes.Add(item);
            }

            var specsRow = new Div
            {
                Class = "grid grid-cols-3 gap-3 border-y border-border py-3",
                Children = specNodes,
            };
            specsRow.Attributes["data-slot"] = "arc-turntable-specs";
            bodyChildren.Add(specsRow);
        }

        // ---- 4. Material Finish Switcher (Roving-Focus RadioGroup + Gliding Morph Pill + Self-Drawn Glass Swatches) ----
        var finishGroupChildren = new NodeList(materials.Count + 1);

        // Gliding highlight pill positioned across equal columns
        string pillStyle = BuildPillStyle(_pillPos, materials.Count);
        var pill = new Div
        {
            Ref = _pillRef,
            Class = "pointer-events-none absolute top-[3px] bottom-[3px] left-[3px] z-0 bg-surface-muted",
            Style = pillStyle,
        };
        pill.Attributes["data-slot"] = "arc-turntable-finish-pill";
        pill.Attributes["aria-hidden"] = "true";
        finishGroupChildren.Add(pill);

        for (int i = 0; i < materials.Count; i++)
        {
            int idx = i;
            var mat = materials[i];
            bool selected = i == activeIdx;
            var capturedMat = mat;

            var swatchSurface = new DrawingSurface(ctx =>
            {
                TurntableViewerRenderer.PaintSwatch(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.PeekTokens(), capturedMat);
            })
            {
                Width = 20f,
                Height = 20f,
                PaintVersion = (isDark ? 100 : 0) + idx,
                ClipToBounds = true,
                Class = "relative z-[1] size-5 shrink-0 rounded-full pointer-events-none block",
            };
            swatchSurface.Attributes["data-slot"] = "arc-turntable-swatch";
            swatchSurface.Attributes["aria-hidden"] = "true";

            var radioBtn = new UIButton
            {
                Ref = _radioRefs[i],
                TabIndex = selected ? 0 : -1,
                Class = BlockParts.Cn(
                    "arc-turntable-finish relative z-[1] inline-flex h-9 min-w-0 items-center justify-center gap-1.5 px-2 text-sm font-medium cursor-pointer border-0 bg-transparent outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected ? "text-foreground" : "text-secondary hover:text-foreground"),
                Style = "border-radius: calc(var(--arc-radius-control) - 4px);",
                OnClick = _ => SelectMaterial(idx, fromKeyboard: false),
                OnKeyDown = e => HandleFinishKeyDown(e, idx),
                Children =
                [
                    swatchSurface,
                    new Span
                    {
                        Class = "relative z-[1] truncate",
                        Children = [new UIText(mat.Name)],
                    },
                ],
            };
            radioBtn.Attributes["type"] = "button";
            radioBtn.Attributes["role"] = "radio";
            radioBtn.Attributes["data-slot"] = "arc-turntable-finish";
            radioBtn.Attributes["data-id"] = mat.Id;
            radioBtn.Attributes["aria-checked"] = selected ? "true" : "false";

            finishGroupChildren.Add(radioBtn);
        }

        var finishesGroup = new Div
        {
            Class = "relative grid gap-1 rounded-control border border-border p-[3px]",
            Style = FormattableString.Invariant($"grid-template-columns: repeat({materials.Count}, minmax(0, 1fr));"),
            Children = finishGroupChildren,
        };
        finishesGroup.Attributes["data-slot"] = "arc-turntable-finishes";
        finishesGroup.Attributes["role"] = "radiogroup";
        finishesGroup.Attributes["aria-label"] = "Glass finish";
        bodyChildren.Add(finishesGroup);

        // ---- 5. Add to Bag CTA ----
        var ctaChildren = new NodeList();
        if (isAdded)
        {
            ctaChildren.Add(BlockParts.Glyph(ArcIcons.Check, "size-4 shrink-0 pointer-events-none"));
            ctaChildren.Add(new UIText("Added to bag"));
        }
        else
        {
            ctaChildren.Add(new UIText("Add to bag"));
        }

        var ctaAttrs = new AttributeDictionary
        {
            ["data-turntable-cta"] = "true",
            ["data-added"] = isAdded ? "true" : "false",
            ["data-material"] = activeMat.Id,
        };

        var cta = new Button
        {
            Variant = ButtonVariant.Primary,
            Size = ControlSize.Medium,
            IsPressScaleEnabled = fullMotion,
            Class = "w-full",
            Rest = ctaAttrs,
            OnClick = _ => HandleAddToBag(),
            Children = ctaChildren,
        };
        bodyChildren.Add(cta);

        var body = new Div
        {
            Class = "flex flex-col gap-4 px-2 pt-4 pb-2",
            Children = bodyChildren,
        };
        body.Attributes["data-slot"] = "arc-turntable-body";

        var card = new Div
        {
            Class = "flex w-full max-w-[420px] min-w-[280px] flex-col rounded-surface border border-border bg-surface p-2 text-foreground shadow-resting",
            Children = [stage, body, new BlockAnnouncer { Message = _announcement.Value }],
        };
        card.Attributes["data-slot"] = "arc-turntable-card";
        card.Attributes["data-material"] = activeMat.Id;

        var wrapper = new Div
        {
            Children = [card],
        };

        return BlockParts.Style(
            wrapper,
            "arc-block-turntable-viewer",
            "flex w-full justify-center",
            Class,
            Rest);
    }

    // ---- Rendering ----

    private void PaintStage(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var bounds = ctx.ContentBox;
        if (bounds.Width < 8f || bounds.Height < 8f) return;

        var tokens = ArcThemeManager.PeekTokens();
        TurntableViewerRenderer.PaintStage(
            ctx.DrawingContext,
            bounds,
            tokens,
            _activeMaterial,
            _currentView,
            _frameCount,
            _ghostMaterial,
            _ghostView,
            _ghostOpacity);
    }

    private void InvalidateStageCanvas()
    {
        (_canvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // ---- Stage Pointer / Touch Drag & Coasting ----

    private void HandleStagePointerDown(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left && (e.Buttons & PointerButtons.Left) == 0)
        {
            return;
        }

        // Any pointer contact stops the intro spin and active coasting immediately
        CancelIntro();
        _coastActive = false;

        _dragPointerId = e.PointerId;
        _dragStartX = e.Position.X;
        _dragStartY = e.Position.Y;
        _dragStartView = _currentView;
        _lastDragX = e.Position.X;
        _lastDragTimeSec = e.Timestamp.TotalSeconds;
        _dragVelocityViewsPerSec = 0.0;

        if (e.PointerType == PointerType.Touch)
        {
            // Defer pointer capture until horizontal intent wins over vertical scroll (touch-action: pan-y)
            _pendingTouchSlop = true;
            _isDragging = false;
        }
        else
        {
            _pendingTouchSlop = false;
            BeginActiveDrag(e.PointerId);
        }
    }

    private void HandleStagePointerMove(PointerEvent e)
    {
        if (_dragPointerId < 0 || e.PointerId != _dragPointerId) return;

        double dxFromStart = e.Position.X - _dragStartX;
        double dyFromStart = e.Position.Y - _dragStartY;

        if (_pendingTouchSlop)
        {
            double absX = Math.Abs(dxFromStart);
            double absY = Math.Abs(dyFromStart);
            if (absY > TurntableViewerMath.TouchSlopPx && absY > absX)
            {
                // Vertical scroll gesture: release gesture to page scrolling
                _dragPointerId = -1;
                _pendingTouchSlop = false;
                return;
            }
            if (absX < TurntableViewerMath.TouchSlopPx)
            {
                return;
            }

            _pendingTouchSlop = false;
            _dragStartX = e.Position.X;
            _dragStartView = _currentView;
            _lastDragX = e.Position.X;
            _lastDragTimeSec = e.Timestamp.TotalSeconds;
            BeginActiveDrag(e.PointerId);
            return;
        }

        if (!_isDragging) return;

        double stageW = GetStageWidth();
        double deltaPx = e.Position.X - _dragStartX;
        double nextView = TurntableViewerMath.WrapView(
            _dragStartView + TurntableViewerMath.DragDeltaToViews(deltaPx, stageW, _frameCount),
            _frameCount);

        double nowSec = e.Timestamp.TotalSeconds;
        double dt = nowSec - _lastDragTimeSec;
        if (dt <= 0.0005 || dt > 0.25) dt = 1.0 / 60.0;
        double stepViews = TurntableViewerMath.DragDeltaToViews(e.Position.X - _lastDragX, stageW, _frameCount);
        double instantVelocity = Math.Clamp(
            stepViews / dt,
            -TurntableViewerMath.MaxCoastVelocityViewsPerSec,
            TurntableViewerMath.MaxCoastVelocityViewsPerSec);

        // Exponentially smoothed velocity sample for responsive, flick-accurate coasting
        _dragVelocityViewsPerSec = _dragVelocityViewsPerSec * 0.45 + instantVelocity * 0.55;
        _lastDragX = e.Position.X;
        _lastDragTimeSec = nowSec;

        SetView(nextView, syncReadout: true);
    }

    private void HandleStagePointerUp(PointerEvent e)
    {
        if (_dragPointerId < 0 || e.PointerId != _dragPointerId) return;

        bool wasDragging = _isDragging;
        FinishDragGesture(e.PointerId);

        if (!wasDragging)
        {
            // A clean tap on the stage still reveals the live readout & focuses the slider
            MarkInteracted();
            _handleRef.Current?.Focus();
            return;
        }

        var motion = ArcThemeManager.Peek().MotionLevel;
        if (motion == ArcMotionLevel.Full)
        {
            StartCoastingOrSettle();
        }
        else
        {
            // Reduced / Off motion: no coasting, settle immediately onto nearest integer view
            int snapped = TurntableViewerMath.NearestView(_currentView, _frameCount);
            SetView(snapped, syncReadout: true);
        }
    }

    private void HandleStagePointerCancel(PointerEvent e)
    {
        if (_dragPointerId < 0 || e.PointerId != _dragPointerId) return;
        FinishDragGesture(e.PointerId);

        int snapped = TurntableViewerMath.NearestView(_currentView, _frameCount);
        SetView(snapped, syncReadout: true);
    }

    private void BeginActiveDrag(long pointerId)
    {
        _isDragging = true;
        MarkInteracted();
        if (_handleRef.Current is { } handleEl)
        {
            handleEl.SetPointerCapture(pointerId);
            handleEl.SetAttributeOverride("data-dragging", "true");
            handleEl.Focus();
        }
    }

    private void FinishDragGesture(long pointerId)
    {
        _dragPointerId = -1;
        _pendingTouchSlop = false;
        if (_isDragging)
        {
            _isDragging = false;
            if (_handleRef.Current is { } handleEl)
            {
                handleEl.ReleasePointerCapture(pointerId);
                handleEl.SetAttributeOverride("data-dragging", "false");
            }
        }
    }

    private void StartCoastingOrSettle()
    {
        double absVel = Math.Abs(_dragVelocityViewsPerSec);
        if (absVel >= TurntableViewerMath.MinCoastVelocityViewsPerSec)
        {
            _coastStartView = _currentView;
            _coastTargetView = TurntableViewerMath.ComputeCoastTargetView(_currentView, _dragVelocityViewsPerSec);
            _coastDuration = TurntableViewerMath.CoastDurationSeconds;
            _coastElapsed = 0.0;
            _coastActive = true;
            EnsureAnim();
            return;
        }

        double nearest = Math.Round(_currentView, MidpointRounding.AwayFromZero);
        if (Math.Abs(nearest - _currentView) > 0.002)
        {
            _coastStartView = _currentView;
            _coastTargetView = nearest;
            _coastDuration = 0.14;
            _coastElapsed = 0.0;
            _coastActive = true;
            EnsureAnim();
        }
        else
        {
            SetView(TurntableViewerMath.NearestView(_currentView, _frameCount), syncReadout: true);
        }
    }

    // ---- Stage Keyboard Navigation ----

    private void HandleStageKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented || e.Modifiers != KeyModifiers.None) return;

        int quarterTurn = Math.Max(1, _frameCount / 4);
        int halfTurn = Math.Max(1, _frameCount / 2);
        int currentDiscrete = TurntableViewerMath.NearestView(_currentView, _frameCount);
        int? targetView = e.Key switch
        {
            "ArrowRight" or "ArrowUp" => (currentDiscrete + 1) % _frameCount,
            "ArrowLeft" or "ArrowDown" => (currentDiscrete - 1 + _frameCount) % _frameCount,
            "PageUp" => (currentDiscrete + quarterTurn) % _frameCount,
            "PageDown" => (currentDiscrete - quarterTurn + _frameCount) % _frameCount,
            "Home" => 0,
            "End" => halfTurn % _frameCount,
            _ => null,
        };

        if (!targetView.HasValue) return;

        e.PreventDefault();
        CancelIntro();
        _coastActive = false;
        MarkInteracted();

        // Keyboard turns land on the exact integer view immediately
        SetView(targetView.Value, syncReadout: true);
    }

    // ---- Finish Switcher Interaction ----

    private void HandleFinishKeyDown(KeyEvent e, int currentIndex)
    {
        if (e.DefaultPrevented || e.Modifiers != KeyModifiers.None) return;
        int count = _materialCount;
        if (count <= 1) return;

        int? nextIdx = e.Key switch
        {
            "ArrowRight" or "ArrowDown" => (currentIndex + 1) % count,
            "ArrowLeft" or "ArrowUp" => (currentIndex - 1 + count) % count,
            "Home" => 0,
            "End" => count - 1,
            _ => null,
        };

        if (!nextIdx.HasValue) return;

        e.PreventDefault();
        SelectMaterial(nextIdx.Value, fromKeyboard: true);
        if (nextIdx.Value >= 0 && nextIdx.Value < _radioRefs.Count)
        {
            _radioRefs[nextIdx.Value].Current?.Focus();
        }
    }

    private void SelectMaterial(int index, bool fromKeyboard)
    {
        var materials = Materials is { Count: > 0 } ? Materials : TurntableViewerDefaults.DefaultMaterials;
        if (index < 0 || index >= materials.Count) return;

        var nextMat = materials[index];
        if (string.Equals(nextMat.Id, _activeMaterial.Id, StringComparison.Ordinal))
        {
            return;
        }

        // Preserve exact current angle across finish switch and freeze outgoing finish onto ghost layer
        var motion = ArcThemeManager.Peek().MotionLevel;
        if (motion == ArcMotionLevel.Full)
        {
            StartGhostCrossfade(_activeMaterial, _currentView);
        }
        else
        {
            ClearGhostCrossfade();
        }

        // Highlight glides on ArcMotionPresets.Morph for pointer picks, lands instantly for keyboard or reduced motion
        _pendingInstantPillSnap = fromKeyboard || motion != ArcMotionLevel.Full;
        MovePillTo(index, instant: _pendingInstantPillSnap);

        if (string.IsNullOrEmpty(Material))
        {
            _uncontrolledMaterial.Value = nextMat.Id;
        }

        _announcement.Value = "Finish changed to " + nextMat.Name + ".";
        OnMaterialChange?.Invoke(nextMat.Id);
    }

    private void HandleAddToBag()
    {
        string id = _activeMaterial.Id;
        _addedFinishes.Add(id);
        _addedRevision.Value = _addedRevision.Peek() + 1;
        _announcement.Value = (Product?.Name ?? TurntableViewerDefaults.DefaultProduct.Name) + " (" + _activeMaterial.Name + ") added to bag.";
        OnAddToBag?.Invoke(id);
    }

    // ---- Animation Loop (Intro, Coasting, Ghost Crossfade, Morph Pill Spring) ----

    private void StartGhostCrossfade(TurntableMaterial outgoing, double angleView)
    {
        _ghostMaterial = outgoing;
        _ghostView = angleView;
        _ghostElapsed = 0.0;
        _ghostOpacity = 1f;
        EnsureAnim();
    }

    private void ClearGhostCrossfade()
    {
        _ghostMaterial = null;
        _ghostOpacity = 0f;
        _ghostElapsed = TurntableViewerMath.CrossfadeDurationSeconds;
    }

    private void MovePillTo(int targetIndex, bool instant)
    {
        _pillTarget = targetIndex;
        if (instant || Root?.Clock is null)
        {
            _pillPos = targetIndex;
            _pillVel = 0.0;
            ApplyPillTransform();
            return;
        }

        EnsureAnim();
    }

    private void StopReducedMotionAnimations()
    {
        CancelIntro();
        if (_coastActive)
        {
            _coastActive = false;
            SetView(TurntableViewerMath.NearestView(_coastTargetView, _frameCount), syncReadout: _hasInteracted.Peek());
        }
        ClearGhostCrossfade();
        _pillPos = _pillTarget;
        _pillVel = 0.0;
        ApplyPillTransform();
        StopAnim();
    }

    private void CancelIntro()
    {
        _introActive = false;
        _introPlayedOrCancelled = true;
    }

    private void EnsureAnim()
    {
        if (!IsMounted) return;
        var motion = ArcThemeManager.Peek().MotionLevel;
        if (motion != ArcMotionLevel.Full || Root?.Clock is null)
        {
            StopReducedMotionAnimations();
            InvalidateStageCanvas();
            return;
        }

        if (_animTimer is not null) return;
        _animTimer = Root.Clock.Schedule(s_frameStep, _tickAction);
    }

    private void StopAnim()
    {
        _animTimer?.Dispose();
        _animTimer = null;
    }

    private void OnAnimationTick()
    {
        _animTimer = null;
        if (!IsMounted) return;

        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            StopReducedMotionAnimations();
            InvalidateStageCanvas();
            return;
        }

        const double dt = 1.0 / 60.0;
        bool needNext = false;
        bool stageDirty = false;

        // 1. Optional 2.4 s intro spin (one smooth revolution landing cleanly back at 0°)
        if (_introActive)
        {
            _introElapsed += dt;
            double p = TurntableViewerMath.EvaluateIntroProgress(_introElapsed);
            double introView = _introStartView + p * _frameCount;
            if (_introElapsed >= TurntableViewerMath.IntroDurationSeconds)
            {
                _introActive = false;
                _introPlayedOrCancelled = true;
                SetView(TurntableViewerMath.NearestView(_introStartView, _frameCount), syncReadout: false);
            }
            else
            {
                SetView(TurntableViewerMath.WrapView(introView, _frameCount), syncReadout: false);
                needNext = true;
            }
            stageDirty = true;
        }

        // 2. Exponential coasting (~340 ms) settling cleanly onto nearest integer view
        if (_coastActive)
        {
            _coastElapsed += dt;
            double ease = TurntableViewerMath.EvaluateExponentialEaseOut(_coastElapsed, _coastDuration);
            double rawView = _coastStartView + (_coastTargetView - _coastStartView) * ease;
            if (_coastElapsed >= _coastDuration)
            {
                _coastActive = false;
                int finalView = TurntableViewerMath.NearestView(_coastTargetView, _frameCount);
                SetView(finalView, syncReadout: true);
            }
            else
            {
                SetView(TurntableViewerMath.WrapView(rawView, _frameCount), syncReadout: true);
                needNext = true;
            }
            stageDirty = true;
        }

        // 3. Material switch ghost-layer crossfade (~220 ms)
        if (_ghostMaterial is not null)
        {
            _ghostElapsed += dt;
            double fade = TurntableViewerMath.EvaluateCrossfadeProgress(_ghostElapsed);
            if (_ghostElapsed >= TurntableViewerMath.CrossfadeDurationSeconds || fade >= 0.998)
            {
                ClearGhostCrossfade();
            }
            else
            {
                _ghostOpacity = (float)Math.Clamp(1.0 - fade, 0.0, 1.0);
                needNext = true;
            }
            stageDirty = true;
        }

        // 4. Finish highlight pill glide on ArcMotionPresets.Morph
        if (Math.Abs(_pillPos - _pillTarget) > 0.0015 || Math.Abs(_pillVel) > 0.005)
        {
            double dx = _pillPos - _pillTarget;
            var (nextDx, nextV) = SpringSolver.Evaluate(ArcMotionPresets.Morph, dx, _pillVel, dt);
            _pillPos = _pillTarget + nextDx;
            _pillVel = nextV;
            if (Math.Abs(nextDx) <= 0.0015 && Math.Abs(nextV) <= 0.005)
            {
                _pillPos = _pillTarget;
                _pillVel = 0.0;
            }
            else
            {
                needNext = true;
            }
            ApplyPillTransform();
        }

        if (stageDirty)
        {
            InvalidateStageCanvas();
        }

        if (needNext)
        {
            EnsureAnim();
        }
    }

    // ---- Helpers ----

    private void SetView(double wrappedView, bool syncReadout)
    {
        _currentView = TurntableViewerMath.WrapView(wrappedView, _frameCount);
        InvalidateStageCanvas();
        SyncSliderAriaAndReadout(syncReadout);
    }

    private void MarkInteracted()
    {
        if (!_hasInteracted.Peek())
        {
            _hasInteracted.Value = true;
        }
        SyncSliderAriaAndReadout(syncReadout: true);
    }

    private void SyncSliderAriaAndReadout(bool syncReadout)
    {
        double deg = TurntableViewerMath.ViewToDegrees(_currentView, _frameCount);
        string ariaNow = TurntableViewerMath.FormatDegrees(deg);
        string ariaText = TurntableViewerMath.FormatAriaValueText(_currentView, _frameCount);

        if (_handleRef.Current is { } handleEl)
        {
            if (!string.Equals(_lastAriaValueNow, ariaNow, StringComparison.Ordinal))
            {
                _lastAriaValueNow = ariaNow;
                handleEl.SetAttributeOverride("aria-valuenow", ariaNow);
                handleEl.SetAttributeOverride("data-angle", ariaNow);
                handleEl.SetAttributeOverride("data-view", TurntableViewerMath.NearestView(_currentView, _frameCount).ToString(CultureInfo.InvariantCulture));
            }
            if (!string.Equals(_lastAriaValueText, ariaText, StringComparison.Ordinal))
            {
                _lastAriaValueText = ariaText;
                handleEl.SetAttributeOverride("aria-valuetext", ariaText);
            }
        }

        if (syncReadout)
        {
            string formatted = TurntableViewerMath.FormatReadout(_currentView, _frameCount);
            if (!string.Equals(_readoutText.Peek(), formatted, StringComparison.Ordinal))
            {
                _readoutText.Value = formatted;
            }
        }
    }

    private void ApplyPillTransform()
    {
        if (_pillRef.Current is not { } pillEl) return;
        string transform = FormatPillTransform(_pillPos);
        if (!string.Equals(_lastPillTransform, transform, StringComparison.Ordinal))
        {
            _lastPillTransform = transform;
            pillEl.SetStyleOverride("transform", transform);
        }
    }

    private static string FormatPillTransform(double slotIndex)
        => FormattableString.Invariant($"translateX(calc({slotIndex:0.####} * (100% + 4px)))");

    private static string BuildPillStyle(double slotIndex, int count)
    {
        int n = Math.Max(1, count);
        int gapTotalPx = (n - 1) * 4;
        string transform = FormatPillTransform(slotIndex);
        return FormattableString.Invariant(
            $"width: calc((100% - {6 + gapTotalPx}px) / {n}); border-radius: calc(var(--arc-radius-control) - 4px); transform: {transform};");
    }

    private double GetStageWidth()
    {
        if (_stageRef.Current is { } el)
        {
            var rect = el.BoundingRect;
            if (!rect.IsFinite || rect.Width <= 1f) rect = el.GetBoundingClientRect();
            if (rect.IsFinite && rect.Width > 1f) return rect.Width;
        }
        return 404.0;
    }

    private int ResolveActiveMaterialIndex(IReadOnlyList<TurntableMaterial> materials)
    {
        string? desired = !string.IsNullOrEmpty(Material)
            ? Material
            : (!string.IsNullOrEmpty(_uncontrolledMaterial.Value) ? _uncontrolledMaterial.Value : DefaultMaterial);

        if (!string.IsNullOrEmpty(desired))
        {
            for (int i = 0; i < materials.Count; i++)
            {
                if (string.Equals(materials[i].Id, desired, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
        }
        return 0;
    }

    private void EnsureRadioRefs(int count)
    {
        while (_radioRefs.Count < count)
        {
            _radioRefs.Add(new Ref<Element>());
        }
    }
}
