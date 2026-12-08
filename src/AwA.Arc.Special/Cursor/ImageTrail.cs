using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Text;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>One stylized artwork card dropped along an <see cref="ImageTrail"/>.</summary>
public sealed record ImageTrailCard(string Title, Color StartColor, Color EndColor, string Tag = "");

/// <summary>
/// A surface that leaves a trail of pictures behind the pointer: every <see cref="Spacing"/> px of
/// movement a picture pops in where the pointer is with an overshoot spring curve, tilted slightly
/// toward the horizontal direction of travel, rests for <see cref="Lifetime"/>, and sinks smoothly
/// away, cycling through <see cref="Sources"/> (1:1 port of <c>TKCode.Arc.ImageTrail</c>).
/// </summary>
/// <remarks>
/// <see cref="Children"/> / <see cref="Content"/> sit underneath the trail (such as a headline);
/// the trail layer is non-hit-testable and never steals pointer input from content. With keyboard
/// focus, arrow keys walk a virtual cursor across the surface (Shift triples the step), Enter/Space
/// drops a picture, and Escape clears the trail. Under <see cref="ArcMotionLevel.Reduced"/> pictures
/// only fade in and out with zero pop, tilt, or sink; under <see cref="ArcMotionLevel.Off"/> there
/// is no trail. Animates with ZERO per-frame DOM rebuilds via <see cref="DrawingSurface"/> and
/// <see cref="DrawingSurfaceElement.InvalidatePaint"/>.
/// </remarks>
public sealed partial class ImageTrail : Component
{
    /// <summary>Minimum surface height token matching <c>ImageTrailToken.SurfaceMinHeight</c>.</summary>
    public const float DefaultMinHeight = 240f;

    private const double KeyStep = 24.0;
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly Stroke s_outlineStroke = new(1f);
    private static readonly Stroke s_focusStroke = new(2f);

    // Exact ArcDesignTokens.ShadowRaised definitions (from TKCode.Arc.Core/Theme/ArcDesignToken.cs)
    private static readonly BoxShadow s_shadowRaisedDark = new(0f, 8f, 22f, 0f, Color.FromRgba(0, 0, 0, 0x38));
    private static readonly BoxShadow s_shadowRaisedLight1 = new(0f, 6f, 18f, 0f, Color.FromRgba(0, 0, 0, 0x11));
    private static readonly BoxShadow s_shadowRaisedLight2 = new(0f, 1f, 3f, 0f, Color.FromRgba(0, 0, 0, 0x09));

    private readonly ImageTrailModel _model = new();
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();

    private float _width = 440f;
    private float _height = 250f;
    private bool _hasExplicitWidth;
    private bool _hasExplicitHeight;

    private IReadOnlyList<ImageTrailPicture>? _lastSourcesRef;
    private IReadOnlyList<ImageTrailCard>? _lastCardsRef;
    private bool _hasLastSourceRefs;

    private Point _keyCursor;
    private bool _keyCursorPlaced;
    private bool _keyboardFocused;

    private TimeSpan _lastTickClock;
    private bool _hasLastTickClock;
    private IDisposable? _timer;

    /// <summary>
    /// Optional fixed width in logical pixels (defaults to 440 in standalone mode when no
    /// <see cref="Children"/>, <see cref="MaxWidth"/>, or width class is supplied).
    /// </summary>
    public float Width
    {
        get => _width;
        set
        {
            _width = value;
            _hasExplicitWidth = true;
        }
    }

    /// <summary>
    /// Optional fixed height in logical pixels (defaults to 250 in standalone mode, or sizes via
    /// <see cref="MinHeight"/> when <see cref="Children"/> are provided without an explicit height).
    /// </summary>
    public float Height
    {
        get => _height;
        set
        {
            _height = value;
            _hasExplicitHeight = true;
        }
    }

    /// <summary>Minimum height in logical pixels (default 240, matching <c>ImageTrailToken.SurfaceMinHeight</c>).</summary>
    public float? MinHeight { get; set; } = DefaultMinHeight;

    /// <summary>Optional maximum width in logical pixels.</summary>
    public float? MaxWidth { get; set; }

    /// <summary>
    /// Pictures the trail cycles through in order (1:1 with <c>TKCode.Arc.ImageTrail.Sources</c>).
    /// When null and <see cref="Cards"/> is null, defaults to the twelve curated editorial landscapes
    /// from official ArcGallery (<see cref="ImageTrailArt.DefaultPhotos"/>). Pass an empty list
    /// (<c>[]</c>) to suppress dropping any pictures.
    /// </summary>
    public IReadOnlyList<ImageTrailPicture>? Sources { get; set; }

    /// <summary>Backwards-compatible stylized gradient artwork cards (used when <see cref="Sources"/> is null).</summary>
    public IReadOnlyList<ImageTrailCard>? Cards { get; set; }

    /// <summary>The longer side of each picture on the trail in logical pixels (default 140).</summary>
    public float ImageSize { get; set; } = 140f;

    /// <summary>Pointer travel distance in logical pixels between consecutive pictures (default 72).</summary>
    public double Spacing { get; set; } = 72.0;

    /// <summary>How long a picture rests on the trail before sinking away (default 900ms).</summary>
    public TimeSpan Lifetime { get; set; } = TimeSpan.FromMilliseconds(900);

    /// <summary>Maximum simultaneous pictures on the trail; oldest gives way first (default 14).</summary>
    public int MaxImages { get; set; } = 14;

    /// <summary>Corner radius of every picture in logical pixels (default 12, matching <c>RadiusStep12</c>).</summary>
    public float ImageCornerRadius { get; set; } = 12f;

    /// <summary>Accessible name of the image trail group (default <c>"Image trail"</c>).</summary>
    public string Label { get; set; } = "Image trail";

    /// <summary>Centered prompt text visible behind the trail in standalone mode when no children are supplied.</summary>
    public string Hint { get; set; } = "Glide cursor across the canvas";

    /// <summary>Optional foreground children rendered underneath the trail (never blocked by the trail layer).</summary>
    public NodeList? Children { get; set; }

    /// <summary>Optional single foreground child rendered when <see cref="Children"/> is empty.</summary>
    public Node? Child { get; set; }

    /// <summary>Alias for <see cref="Child"/> matching Avalonia <c>ContentControl.Content</c>.</summary>
    public Node? Content { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to the active theme's <see cref="ArcMotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>
    /// Controls visibility of the standalone bottom-right <c>Demo sweep</c> button (<c>arc-image-trail-burst</c>).
    /// Defaults to <c>true</c> when no <see cref="Children"/>/<see cref="Child"/>/<see cref="Content"/> are supplied,
    /// and <c>false</c> in rich content mode.
    /// </summary>
    public bool? ShowDemoSweep { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Additional inline CSS styles appended to the root container.</summary>
    public string? Style { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>The number of pictures currently visible on the trail.</summary>
    public int VisibleImages => _model.LiveCount;

    /// <summary>The total number of pictures dropped since the trail began.</summary>
    public int DroppedCount => _model.Dropped;

    internal ImageTrailModel Model => _model;

    /// <summary>Whether pictures pop, tilt, and sink (full motion) or only fade (reduced).</summary>
    internal bool MovesImages => EffectiveMotionLevel() == ArcMotionLevel.Full;

    /// <summary>Drops a single picture at <paramref name="point"/> (in local surface coordinates).</summary>
    public void DropAt(Point point)
    {
        SyncModelSettings();
        if (!CanTrail())
        {
            return;
        }
        _model.Drop(point.X, point.Y, 0.0, 0.0);
        Wake();
    }

    /// <summary>Removes every picture from the trail at once.</summary>
    public void Clear()
    {
        _model.Clear();
        StopTimer();
        InvalidateSurface();
    }

    /// <summary>Sweeps a smooth natural arc across the surface, leaving a velocity-tilted trail.</summary>
    public void SweepDemo()
    {
        SyncModelSettings();
        if (!CanTrail())
        {
            return;
        }
        var size = ResolveSurfaceSize();
        float w = size.Width;
        float h = size.Height;
        _model.Lift();
        const int steps = 16;
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float x = w * (0.16f + t * 0.68f);
            float y = h * (0.60f - 0.26f * MathF.Sin(t * MathF.PI));
            _model.MoveTo(x, y);
        }
        _model.Lift();
        Wake();
    }

    protected override void OnUnmount()
    {
        StopTimer();
        _keyboardFocused = false;
        _keyCursorPlaced = false;
    }

    protected override Node Build()
    {
        SyncModelSettings();

        var motion = EffectiveMotionLevel();
        if (motion == ArcMotionLevel.Off && _model.LiveCount > 0)
        {
            _model.Clear();
            StopTimer();
        }

        NodeList? contentNodes = ResolveContentNodes();
        bool hasContent = contentNodes is { Count: > 0 };
        bool showSweep = ShowDemoSweep ?? !hasContent;

        var surface = new DrawingSurface(ctx => PaintTrail(ctx.DrawingContext, ctx.ContentBox))
        {
            Ref = _surfaceRef,
            AlwaysRepaint = false,
            ClipToBounds = false,
            Class = "pointer-events-none absolute block select-none",
            Style = "left: 0px; top: 0px; right: 0px; bottom: 0px; z-index: 20;",
        };
        surface.Attributes["data-slot"] = "arc-image-trail-canvas";
        surface.Attributes["aria-hidden"] = "true";

        var rootChildren = new NodeList();
        if (hasContent)
        {
            var contentHost = new Div
            {
                Class = "relative z-10 flex w-full flex-1 flex-col items-center justify-center",
                Children = contentNodes!,
            };
            contentHost.Attributes["data-slot"] = "arc-image-trail-content";
            rootChildren.Add(contentHost);
        }
        else
        {
            var hintHost = new Div
            {
                Class = "pointer-events-none relative z-10 flex w-full flex-1 flex-col items-center justify-center gap-1 px-6 text-center",
                Children =
                [
                    new UIText(Hint) { Class = "text-sm font-medium text-muted select-none" },
                ],
            };
            hintHost.Attributes["data-slot"] = "arc-image-trail-content";
            rootChildren.Add(hintHost);
        }

        rootChildren.Add(surface);

        if (showSweep)
        {
            var burstBtn = new UIButton
            {
                Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border bg-surface-raised/90 px-2.5 text-[11px] font-medium text-foreground shadow-resting hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => SweepDemo(),
                Children =
                [
                    ArcSpecialParts.Glyph(ArcIcons.Sparkles, "size-3 text-accent pointer-events-none"),
                    new UIText("Demo sweep"),
                ],
            };
            burstBtn.Attributes["type"] = "button";
            burstBtn.Attributes["data-slot"] = "arc-image-trail-burst";

            rootChildren.Add(new Div
            {
                Class = "absolute bottom-2.5 right-2.5",
                Style = "z-index: 30;",
                Children = [burstBtn],
            });
        }

        string rootStyle = BuildRootStyle(hasContent);

        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Group,
            TabIndex = 0,
            AriaLabel = string.IsNullOrWhiteSpace(Label) ? "Image trail" : Label,
            Style = rootStyle.Length > 0 ? rootStyle : null,
            OnPointerMoveCapture = HandlePointerMove,
            OnPointerUpCapture = HandlePointerUp,
            OnPointerLeave = _ => _model.Lift(),
            OnPointerCancel = _ => _model.Lift(),
            OnFocus = HandleFocus,
            OnBlur = HandleBlur,
            OnKeyDown = HandleKeyDown,
            Children = rootChildren,
        };
        root.Attributes["aria-roledescription"] = "image trail";
        root.Attributes["data-motion"] = motion.ToString().ToLowerInvariant();

        return ArcSpecialParts.Style(
            root,
            "arc-image-trail",
            "relative flex flex-col items-center justify-center rounded-surface border border-border bg-surface text-foreground cursor-crosshair select-none outline-none",
            Class,
            Rest);
    }

    private NodeList? ResolveContentNodes()
    {
        if (Children is { Count: > 0 })
        {
            return Children;
        }
        Node? single = Child ?? Content;
        return single is not null ? [single] : null;
    }

    private string BuildRootStyle(bool hasContent)
    {
        var sb = new StringBuilder();
        bool hasWidthClass = !string.IsNullOrEmpty(Class)
            && (Class.Contains("w-full", StringComparison.Ordinal)
                || Class.Contains("w-[", StringComparison.Ordinal)
                || Class.Contains("w-screen", StringComparison.Ordinal));

        if (_hasExplicitWidth && float.IsFinite(_width) && _width > 0f)
        {
            sb.Append(FormattableString.Invariant($"width: {_width:0.##}px; "));
        }
        else if (!hasWidthClass && !hasContent && MaxWidth is null
            && (string.IsNullOrEmpty(Style) || !Style.Contains("width", StringComparison.OrdinalIgnoreCase)))
        {
            sb.Append(FormattableString.Invariant($"width: {MathF.Max(180f, _width):0.##}px; "));
        }

        if (MaxWidth is { } mw && float.IsFinite(mw) && mw > 0f)
        {
            sb.Append(FormattableString.Invariant($"max-width: {mw:0.##}px; "));
        }

        if (_hasExplicitHeight && float.IsFinite(_height) && _height > 0f)
        {
            sb.Append(FormattableString.Invariant($"height: {_height:0.##}px; "));
        }
        else if (!hasContent && (string.IsNullOrEmpty(Style) || !Style.Contains("height", StringComparison.OrdinalIgnoreCase)))
        {
            sb.Append(FormattableString.Invariant($"height: {MathF.Max(140f, _height):0.##}px; "));
        }

        if (MinHeight is { } mh && float.IsFinite(mh) && mh > 0f)
        {
            sb.Append(FormattableString.Invariant($"min-height: {mh:0.##}px; "));
        }

        if (!string.IsNullOrWhiteSpace(Style))
        {
            sb.Append(Style);
        }

        return sb.ToString().Trim();
    }

    private void SyncModelSettings()
    {
        if (_hasLastSourceRefs && (!ReferenceEquals(Sources, _lastSourcesRef) || !ReferenceEquals(Cards, _lastCardsRef)))
        {
            _model.Clear();
        }
        _lastSourcesRef = Sources;
        _lastCardsRef = Cards;
        _hasLastSourceRefs = true;

        _model.Pictures = ResolvePictureCount();
        _model.Spacing = double.IsFinite(Spacing) ? Math.Max(4.0, Spacing) : 72.0;
        _model.Lifetime = Math.Max(0.0, Lifetime.TotalSeconds);
        int cap = Math.Max(1, MaxImages);
        if (_model.Capacity != cap)
        {
            _model.Resize(cap);
        }
    }

    private int ResolvePictureCount()
    {
        if (Sources is not null)
        {
            return Sources.Count;
        }
        if (Cards is { Count: > 0 } cards)
        {
            return cards.Count;
        }
        return ImageTrailArt.DefaultPhotos.Count;
    }

    private ArcMotionLevel EffectiveMotionLevel()
        => MotionLevelOverride ?? ArcThemeManager.MotionLevel;

    private bool CanTrail()
        => ResolvePictureCount() > 0 && EffectiveMotionLevel() != ArcMotionLevel.Off;

    private void HandlePointerMove(PointerEvent e)
    {
        // A finger leaves a trail only while pressed, so touch page scrolls remain smooth scrolls.
        if (e.PointerType != PointerType.Mouse && !e.Buttons.HasFlag(PointerButtons.Left))
        {
            return;
        }
        TrailTo(ToLocalPoint(e));
    }

    private void HandlePointerUp(PointerEvent e)
    {
        if (e.PointerType != PointerType.Mouse)
        {
            _model.Lift();
        }
    }

    private void HandleFocus(FocusEvent e)
    {
        if (e.Target == _rootRef.Current)
        {
            _keyboardFocused = true;
            InvalidateSurface();
        }
    }

    private void HandleBlur(FocusEvent e)
    {
        if (e.Target == _rootRef.Current)
        {
            _keyboardFocused = false;
            _keyCursorPlaced = false;
            InvalidateSurface();
        }
    }

    private void HandleKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented || e.Target != _rootRef.Current)
        {
            return;
        }
        SyncModelSettings();

        double step = e.Modifiers.HasFlag(KeyModifiers.Shift) ? KeyStep * 3.0 : KeyStep;
        float dx = 0f;
        float dy = 0f;
        bool isArrow = false;

        if (e.Key == "ArrowLeft" || e.PhysicalKey == PhysicalKey.ArrowLeft) { dx = (float)-step; isArrow = true; }
        else if (e.Key == "ArrowRight" || e.PhysicalKey == PhysicalKey.ArrowRight) { dx = (float)step; isArrow = true; }
        else if (e.Key == "ArrowUp" || e.PhysicalKey == PhysicalKey.ArrowUp) { dy = (float)-step; isArrow = true; }
        else if (e.Key == "ArrowDown" || e.PhysicalKey == PhysicalKey.ArrowDown) { dy = (float)step; isArrow = true; }

        if (isArrow)
        {
            e.PreventDefault();
            _keyboardFocused = true;
            if (!_keyCursorPlaced)
            {
                PlaceKeyCursor();
            }
            var size = ResolveSurfaceSize();
            _keyCursor = new Point(
                Math.Clamp(_keyCursor.X + dx, 0f, size.Width),
                Math.Clamp(_keyCursor.Y + dy, 0f, size.Height));
            TrailTo(_keyCursor);
            InvalidateSurface();
            return;
        }

        if (e.Key is " " or "Space" or "Enter" || e.PhysicalKey is PhysicalKey.Space or PhysicalKey.Enter)
        {
            e.PreventDefault();
            _keyboardFocused = true;
            if (!_keyCursorPlaced)
            {
                PlaceKeyCursor();
            }
            DropAt(_keyCursor);
            return;
        }

        if ((e.Key == "Escape" || e.PhysicalKey == PhysicalKey.Escape) && _model.LiveCount > 0)
        {
            e.PreventDefault();
            Clear();
        }
    }

    private void PlaceKeyCursor()
    {
        var size = ResolveSurfaceSize();
        _keyCursor = new Point(size.Width * 0.5f, size.Height * 0.5f);
        _keyCursorPlaced = true;
        _model.Lift();
        TrailTo(_keyCursor);
    }

    private void TrailTo(Point point)
    {
        SyncModelSettings();
        if (!CanTrail())
        {
            return;
        }
        if (_model.MoveTo(point.X, point.Y) > 0)
        {
            Wake();
        }
    }

    private void Wake()
    {
        EnsureTimer();
        InvalidateSurface();
    }

    private void EnsureTimer()
    {
        if (_timer is not null || Root?.Clock is null)
        {
            return;
        }
        _lastTickClock = Root.Clock.Now;
        _hasLastTickClock = true;
        _timer = Root.Clock.Schedule(s_frameInterval, StepFrame);
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
        _hasLastTickClock = false;
    }

    private void StepFrame()
    {
        _timer = null;
        if (!IsMounted)
        {
            return;
        }
        if (EffectiveMotionLevel() == ArcMotionLevel.Off)
        {
            _model.Clear();
            InvalidateSurface();
            return;
        }

        double dt = s_frameInterval.TotalSeconds;
        if (Root?.Clock is { } clock)
        {
            var now = clock.Now;
            if (_hasLastTickClock)
            {
                double elapsed = (now - _lastTickClock).TotalSeconds;
                if (elapsed > 0.0)
                {
                    dt = Math.Clamp(elapsed, 0.001, 0.1);
                }
            }
            _lastTickClock = now;
            _hasLastTickClock = true;
        }

        bool any = _model.Step(dt);
        InvalidateSurface();
        if (any)
        {
            EnsureTimer();
        }
    }

    private void InvalidateSurface()
    {
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void PaintTrail(DrawingContext dc, Rect rect)
    {
        if (rect.Width <= 0.5f || rect.Height <= 0.5f)
        {
            return;
        }

        var tokens = ArcThemeManager.PeekTokens();
        float surfaceRadius = MathF.Min((float)tokens.RadiusSurface, MathF.Min(rect.Width, rect.Height) * 0.5f);

        // Clip pictures strictly to the surface's rounded corners (matching ImageTrailTheme Border ClipToBounds="True")
        dc.Save();
        dc.ClipRoundRect(new RoundRect(rect, surfaceRadius));

        if (EffectiveMotionLevel() != ArcMotionLevel.Off && _model.LiveCount > 0)
        {
            PaintLiveSlots(dc, rect, tokens);
        }

        dc.Restore();

        // Keyboard focus ring sits 4px outside the surface (matching ImageTrailToken.FocusRingMargin = -4)
        if (_keyboardFocused)
        {
            var focusRect = rect.Inflate(4f);
            float focusRadius = surfaceRadius > 0f ? surfaceRadius + 4f : 4f;
            dc.StrokeRoundRect(new RoundRect(focusRect, focusRadius), tokens.FocusRing, s_focusStroke);
        }
    }

    private void PaintLiveSlots(DrawingContext dc, Rect rect, ArcDesignTokens tokens)
    {
        IReadOnlyList<ImageTrailPicture>? pictures = Sources;
        IReadOnlyList<ImageTrailCard>? legacyCards = pictures is null && Cards is { Count: > 0 } c ? c : null;
        if (pictures is null && legacyCards is null)
        {
            pictures = ImageTrailArt.DefaultPhotos;
        }

        int count = pictures?.Count ?? legacyCards?.Count ?? 0;
        if (count <= 0)
        {
            return;
        }

        bool moves = MovesImages;
        float size = MathF.Max(8f, float.IsFinite(ImageSize) ? ImageSize : 140f);
        float requestedRadius = float.IsFinite(ImageCornerRadius) ? MathF.Max(0f, ImageCornerRadius) : 12f;
        int capacity = _model.Capacity;
        int oldest = _model.Oldest;

        for (int n = 0; n < capacity; n++)
        {
            int slot = (oldest + n) % capacity;
            if (!_model.IsLive(slot))
            {
                continue;
            }

            _model.Pose(slot, moves, out double opacity, out double scale, out double sink);
            if (opacity <= 0.01)
            {
                continue;
            }

            int picIndex = _model.Picture(slot) % count;
            ImageTrailPicture? picture = pictures is not null ? pictures[picIndex] : null;
            ImageTrailCard? card = legacyCards is not null ? legacyCards[picIndex] : null;

            float aspect = picture is not null ? picture.EffectiveAspectRatio : 1f;
            float width = aspect >= 1f ? size : size * aspect;
            float height = aspect >= 1f ? size / aspect : size;

            var box = new Rect(-width * 0.5f, -height * 0.5f, width, height);
            float cornerRadius = MathF.Min(requestedRadius, MathF.Min(width, height) * 0.5f);
            var rounded = new RoundRect(box, cornerRadius);

            float tiltRad = moves ? (float)(_model.Tilt(slot) * (Math.PI / 180.0)) : 0f;
            float fScale = (float)scale;

            dc.Save();
            dc.Translate(rect.Left + (float)_model.X(slot), rect.Top + (float)(_model.Y(slot) + sink));
            if (MathF.Abs(tiltRad) > 1e-5f)
            {
                dc.Transform(Matrix3x2.CreateRotation(tiltRad));
            }
            if (MathF.Abs(fScale - 1f) > 1e-5f)
            {
                dc.Transform(Matrix3x2.CreateScale(fScale));
            }

            bool pushedOpacity = opacity < 0.999;
            if (pushedOpacity)
            {
                dc.PushLayer(new LayerOptions((float)opacity, BlendMode.SrcOver, box.Inflate(36f)));
            }

            // 1. Raised drop shadow matching ArcDesignTokens.ShadowRaised
            if (tokens.IsDark)
            {
                dc.DrawBoxShadow(rounded, s_shadowRaisedDark);
            }
            else
            {
                dc.DrawBoxShadow(rounded, s_shadowRaisedLight1);
                dc.DrawBoxShadow(rounded, s_shadowRaisedLight2);
            }

            // 2. Muted placeholder fill behind image (exact match to ImageTrailTheme Placeholder = SurfaceMuted)
            dc.FillRoundRect(rounded, tokens.SurfaceMuted);

            // 3. Picture or legacy card clipped cleanly to the rounded frame
            dc.Save();
            dc.ClipRoundRect(rounded);
            if (picture is not null)
            {
                ImageTrailArt.PaintPicture(dc, box, picture);
            }
            else if (card is not null)
            {
                ImageTrailArt.PaintLegacyCard(dc, box, card);
            }
            dc.Restore();

            // 4. Crisp 1px hairline outline (exact match to ImageTrailTheme Outline = BorderSubtle)
            dc.StrokeRoundRect(rounded, tokens.BorderSubtle, s_outlineStroke);

            if (pushedOpacity)
            {
                dc.PopLayer();
            }

            dc.Restore();
        }
    }

    private Size ResolveSurfaceSize()
    {
        var el = _surfaceRef.Current ?? _rootRef.Current;
        if (el is not null)
        {
            var b = el.BoundingRect;
            if (!b.IsFinite || b.Width <= 0f || b.Height <= 0f)
            {
                b = el.GetBoundingClientRect();
            }
            if (b.IsFinite && b.Width > 0f && b.Height > 0f)
            {
                return new Size(b.Width, b.Height);
            }
        }
        return new Size(MathF.Max(180f, _width), MathF.Max(140f, _height));
    }

    private Point ToLocalPoint(PointerEvent e)
    {
        var el = _surfaceRef.Current ?? _rootRef.Current ?? e.CurrentTarget;
        if (el is null)
        {
            return e.Position;
        }
        var b = el.BoundingRect;
        if (!b.IsFinite || b.Width <= 0f)
        {
            b = el.GetBoundingClientRect();
        }
        return new Point(
            Math.Clamp(e.Position.X - b.Left, 0f, MathF.Max(0f, b.Width)),
            Math.Clamp(e.Position.Y - b.Top, 0f, MathF.Max(0f, b.Height)));
    }
}
