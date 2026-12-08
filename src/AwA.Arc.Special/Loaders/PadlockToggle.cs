using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Tactile animated padlock toggle: clicking lifts and swivels the U-shackle open on an underdamped spring
/// or slams it shut with a subtle body jolt, supporting controlled/uncontrolled state and keyboard operation.
/// </summary>
public sealed partial class PadlockToggle : Component
{
    private readonly Ref<Element> _surfaceRef = new();
    private readonly State<bool> _locked = new(true);
    private IDisposable? _timer;
    private double _openAmount;
    private double _openVel;
    private double _jolt;
    private double _joltVel;
    private bool _initialized;

    public bool? IsLocked { get; set; }
    public bool DefaultLocked { get; set; } = true;
    public bool IsReadOnly { get; set; }
    public string LockedLabel { get; set; } = "Locked";
    public string UnlockedLabel { get; set; } = "Unlocked";
    public string LockedDescription { get; set; } = "Protected against changes";
    public string UnlockedDescription { get; set; } = "Ready to edit";
    public bool ShowLabel { get; set; } = true;
    public float Size { get; set; } = 56f;
    public Color? AccentColor { get; set; }
    public Action<bool>? OnLockedChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        bool initial = IsLocked ?? DefaultLocked;
        _locked.Value = initial;
        _openAmount = initial ? 0.0 : 1.0;
        _initialized = true;
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void ScheduleTick()
    {
        _timer?.Dispose();
        _timer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(25), OnTick);
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted) return;

        bool locked = IsLocked ?? _locked.Peek();
        double targetOpen = locked ? 0.0 : 1.0;
        bool moving = ArcSpecialParts.StepSpring(ref _openAmount, ref _openVel, targetOpen, 0.025, ArcMotionPresets.Snappy);
        moving |= ArcSpecialParts.StepSpring(ref _jolt, ref _joltVel, 0.0, 0.025, ArcMotionPresets.Responsive);

        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (moving) ScheduleTick();
    }

    private void Toggle()
    {
        if (IsReadOnly) return;
        bool current = IsLocked ?? _locked.Peek();
        bool next = !current;
        if (!IsLocked.HasValue)
        {
            _locked.Value = next;
        }
        OnLockedChanged?.Invoke(next);

        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _openAmount = next ? 0.0 : 1.0;
            _jolt = 0.0;
            (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            return;
        }

        _joltVel = next ? 16.0 : -10.0;
        ScheduleTick();
    }

    protected override Node Build()
    {
        bool locked = IsLocked ?? (_initialized ? _locked.Value : DefaultLocked);
        float size = Math.Clamp(Size, 32f, 120f);

        UseEffect(() =>
        {
            if (IsLocked.HasValue)
            {
                if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
                {
                    _openAmount = IsLocked.Value ? 0.0 : 1.0;
                }
                else
                {
                    ScheduleTick();
                }
            }
            return null;
        }, IsLocked);

        var surface = new DrawingSurface(ctx =>
        {
            var curTokens = ArcThemeManager.Tokens;
            bool curLocked = IsLocked ?? (_initialized ? _locked.Peek() : DefaultLocked);
            DrawPadlock(ctx.DrawingContext, ctx.ContentBox, curTokens, (float)Math.Clamp(_openAmount, -0.15, 1.25), (float)_jolt, curLocked, AccentColor ?? curTokens.Accent);
        })
        {
            Ref = _surfaceRef,
            Width = size,
            Height = size,
            Style = FormattableString.Invariant($"width: {size:0.#}px; height: {size:0.#}px;"),
            Class = "block shrink-0 pointer-events-none",
        };

        var children = new NodeList(2) { surface };
        if (ShowLabel)
        {
            children.Add(new Div
            {
                Class = "flex flex-col text-left min-w-0",
                Children =
                [
                    new UIText(locked ? LockedLabel : UnlockedLabel) { Class = "text-sm font-semibold text-foreground" },
                    new UIText(locked ? LockedDescription : UnlockedDescription) { Class = "text-xs text-secondary" },
                ],
            });
        }

        var btn = new UIButton
        {
            Role = Role.Switch,
            Disabled = IsReadOnly,
            Class = ArcSpecialParts.Cn(
                "inline-flex items-center gap-3 rounded-panel border px-3.5 py-2.5 cursor-pointer transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-60",
                locked
                    ? "border-border bg-surface hover:bg-surface-muted/60"
                    : "border-accent/45 bg-accent-subtle/40 hover:bg-accent-subtle/60"),
            OnClick = _ => Toggle(),
            Children = children,
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-checked"] = locked ? "true" : "false";
        btn.Attributes["data-slot"] = "arc-padlock-toggle-button";
        btn.Attributes["data-state"] = locked ? "locked" : "unlocked";

        return ArcSpecialParts.Style(btn, "arc-padlock-toggle", null, Class, Rest);
    }

    private static void DrawPadlock(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        float open,
        float jolt,
        bool locked,
        Color accent)
    {
        float side = MathF.Min(bounds.Width, bounds.Height);
        float cx = bounds.Center.X;
        float cy = bounds.Center.Y + jolt * 1.4f;

        float bodyW = side * 0.58f;
        float bodyH = side * 0.44f;
        float bodyTop = cy + side * 0.02f;
        float shackleR = bodyW * 0.30f;
        float lift = open * side * 0.14f;
        float swivelX = open * shackleR * 0.95f;

        // U-shaped steel shackle lifting and swiveling open around right leg
        Color shackleCol = locked ? tokens.Foreground : accent;
        var shackle = new PathBuilder();
        float leftLegX = cx - shackleR + swivelX;
        float rightLegX = cx + shackleR;
        float archY = bodyTop - side * 0.12f - lift;
        shackle.MoveTo(leftLegX, bodyTop + 2f - lift * 0.9f);
        shackle.LineTo(leftLegX, archY);
        shackle.CubicTo(
            new Point(leftLegX, archY - shackleR * 1.35f),
            new Point(rightLegX, archY - shackleR * 1.35f),
            new Point(rightLegX, archY));
        shackle.LineTo(rightLegX, bodyTop + 4f);
        dc.StrokePath(shackle.ToPath(), shackleCol, new Stroke(MathF.Max(2.6f, side * 0.085f), StrokeCap.Round, StrokeJoin.Round));

        // Lock body with rounded silhouette
        var bodyRect = new Rect(cx - bodyW * 0.5f, bodyTop, bodyW, bodyH);
        Color bodyFill = locked ? tokens.Foreground : accent;
        dc.FillRoundRect(new RoundRect(bodyRect, side * 0.12f), bodyFill);

        // Keyhole icon inside lock body
        float keyY = bodyTop + bodyH * 0.44f;
        ArcSpecialParts.DrawCircle(dc, cx, keyY, MathF.Max(2.2f, side * 0.065f), tokens.Background);
        dc.DrawLine(
            new Point(cx, keyY + side * 0.04f),
            new Point(cx, keyY + side * 0.15f),
            tokens.Background,
            new Stroke(MathF.Max(2f, side * 0.055f), StrokeCap.Round));
    }
}
