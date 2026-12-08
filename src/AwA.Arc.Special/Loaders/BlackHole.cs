using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Direction of a <see cref="BlackHole"/> gravitational transition.</summary>
public enum BlackHoleDirection
{
    Swallow,
    Release,
}

/// <summary>Selectable list item that can be swallowed by <see cref="BlackHole"/>.</summary>
public sealed record BlackHoleItem(string Id, string Title, string Subtitle, string Meta);

/// <summary>
/// Gravitational delete transition inspired by Arc BlackHole: features a point-mass gravitational lensing
/// spacetime grid (<c>β = θ − θE²/θ</c>), multi-color relativistic accretion disk &amp; photon ring,
/// obsidian event horizon core with <c>EaseOutBack</c> growth and collapse shockwave, and logarithmic-spiral
/// (<c>θ = θ0 − k·ln(r / r0)</c>) ingestion and Undo release of selected items.
/// </summary>
public sealed partial class BlackHole : Component
{
    private const double ReferenceDurationMs = 1300.0;
    private const double OpenStartMs = 15.0;
    private const double OpenLengthMs = 190.0;
    private const double GrowStartMs = 240.0;
    private const double GrowEndMs = 1080.0;
    private const double CollapseStartMs = 1110.0;
    private const double CollapseLengthMs = 95.0;
    private const double CollapsePower = 2.5;
    private const double ShockStartMs = 1140.0;
    private const double ShockLengthMs = 160.0;
    private const double FallDelayMs = 110.0;
    private const double FallLengthMs = 610.0;
    private const double SpiralPitch = 0.88;
    private const double BackOvershoot = 1.70158;
    private const float CoreGrowth = 0.42f;
    private const float EinsteinRatio = 3.2f;

    private static readonly IReadOnlyList<BlackHoleItem> DefaultItems =
    [
        new("m1", "Lena Hart", "Draft for the launch notes", "10:05"),
        new("m2", "Owen Price", "Monthly storage summary", "9:47"),
        new("m3", "Priya Nair", "Sync shifted to Friday", "9:02"),
        new("m4", "Tomas Berg", "Receipt 4471 is available", "Yesterday"),
        new("m5", "Mei Tanaka", "Roadmap review outline", "Yesterday"),
    ];

    private static readonly float[] StarSeeds =
    [
        0.07f, 0.14f, 0.18f, 0.78f, 0.25f, 0.29f, 0.34f, 0.86f,
        0.41f, 0.12f, 0.56f, 0.18f, 0.68f, 0.24f, 0.77f, 0.82f,
        0.85f, 0.34f, 0.91f, 0.71f, 0.13f, 0.52f, 0.88f, 0.16f,
        0.62f, 0.89f, 0.29f, 0.64f, 0.74f, 0.49f, 0.46f, 0.84f,
        0.19f, 0.38f, 0.81f, 0.58f, 0.33f, 0.11f, 0.52f, 0.76f,
    ];

    private readonly Ref<Element> _canvasRef = new();
    private readonly State<HashSet<string>> _selectedIds = new(() => new HashSet<string>(StringComparer.Ordinal) { "m2", "m4" });
    private readonly State<HashSet<string>> _removedIds = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<bool> _animating = new(false);
    private readonly State<BlackHoleDirection> _direction = new(BlackHoleDirection.Swallow);

    private IDisposable? _timer;
    private double _ambientPhase;
    private double _transProgress;
    private List<string> _batchIds = new();
    private List<int> _batchIndices = new();

    public string Title { get; set; } = "Mailbox";
    public IReadOnlyList<BlackHoleItem>? Items { get; set; }
    public int DurationMs { get; set; } = 1300;
    public float HoleRadius { get; set; } = 26f;
    public bool AutoPlay { get; set; } = true;
    public Action<IReadOnlyList<BlackHoleItem>>? OnSwallowed { get; set; }
    public Action<IReadOnlyList<BlackHoleItem>>? OnRestored { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        if (AutoPlay && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
        {
            ScheduleTick();
        }
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private IReadOnlyList<BlackHoleItem> GetItems() => Items is { Count: > 0 } custom ? custom : DefaultItems;

    private void ScheduleTick()
    {
        if (_timer is not null || Root?.Clock is null) return;
        _timer = Root.Clock.Schedule(TimeSpan.FromMilliseconds(24), OnTick);
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted) return;

        bool running = _animating.Peek();
        _ambientPhase += 0.024 * (running ? 2.4 : 1.15);
        if (running)
        {
            double dur = Math.Max(0.35, DurationMs / 1000.0);
            double speedFactor = _direction.Peek() == BlackHoleDirection.Release ? 1.0 / 0.92 : 1.0;
            _transProgress = Math.Min(1.0, _transProgress + (0.024 / dur) * speedFactor);
            if (_transProgress >= 1.0)
            {
                FinishTransition();
                running = false;
            }
        }

        (_canvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

        bool keepRunning = running || (AutoPlay && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full);
        if (keepRunning)
        {
            ScheduleTick();
        }
    }

    private void FinishTransition()
    {
        var all = GetItems();
        var affected = new List<BlackHoleItem>();
        for (int i = 0; i < all.Count; i++)
        {
            if (_batchIds.Contains(all[i].Id)) affected.Add(all[i]);
        }

        if (_direction.Peek() == BlackHoleDirection.Swallow)
        {
            var nextRemoved = new HashSet<string>(_removedIds.Peek(), StringComparer.Ordinal);
            var nextSelected = new HashSet<string>(_selectedIds.Peek(), StringComparer.Ordinal);
            for (int i = 0; i < _batchIds.Count; i++)
            {
                nextRemoved.Add(_batchIds[i]);
                nextSelected.Remove(_batchIds[i]);
            }
            _removedIds.Value = nextRemoved;
            _selectedIds.Value = nextSelected;
            _animating.Value = false;
            OnSwallowed?.Invoke(affected);
        }
        else
        {
            var nextRemoved = new HashSet<string>(_removedIds.Peek(), StringComparer.Ordinal);
            for (int i = 0; i < _batchIds.Count; i++) nextRemoved.Remove(_batchIds[i]);
            _removedIds.Value = nextRemoved;
            _animating.Value = false;
            OnRestored?.Invoke(affected);
        }
    }

    private void ToggleSelect(string id)
    {
        if (_animating.Peek()) return;
        var next = new HashSet<string>(_selectedIds.Peek(), StringComparer.Ordinal);
        if (!next.Add(id)) next.Remove(id);
        _selectedIds.Value = next;
        (_canvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void StartSwallow()
    {
        var sel = _selectedIds.Peek();
        if (_animating.Peek() || sel.Count == 0) return;
        var all = GetItems();
        _batchIds = new List<string>(sel);
        _batchIndices = new List<int>(sel.Count);
        for (int i = 0; i < all.Count; i++)
        {
            if (sel.Contains(all[i].Id)) _batchIndices.Add(i);
        }
        _direction.Value = BlackHoleDirection.Swallow;
        _transProgress = 0.0;
        _animating.Value = true;
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            FinishTransition();
            return;
        }
        ScheduleTick();
    }

    private void StartRelease()
    {
        var rem = _removedIds.Peek();
        if (_animating.Peek() || rem.Count == 0) return;
        var all = GetItems();
        _batchIds = new List<string>(rem);
        _batchIndices = new List<int>(rem.Count);
        for (int i = 0; i < all.Count; i++)
        {
            if (rem.Contains(all[i].Id)) _batchIndices.Add(i);
        }
        _direction.Value = BlackHoleDirection.Release;
        _transProgress = 0.0;
        _animating.Value = true;
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            FinishTransition();
            return;
        }
        ScheduleTick();
    }

    protected override Node Build()
    {
        var all = GetItems();
        var selected = _selectedIds.Value;
        var removed = _removedIds.Value;
        bool running = _animating.Value;
        var dir = _direction.Value;
        float holeR = Math.Clamp(HoleRadius, 16f, 44f);

        var vortexSurface = new DrawingSurface(ctx =>
            DrawBlackHoleScene(
                ctx.DrawingContext,
                ctx.ContentBox,
                ArcThemeManager.Tokens,
                (float)_ambientPhase,
                holeR,
                _animating.Peek(),
                _direction.Peek(),
                _animating.Peek() ? (float)_transProgress : 0f,
                _batchIndices,
                _selectedIds.Peek().Count))
        {
            Ref = _canvasRef,
            Width = 440f,
            Height = 236f,
            Style = "width: 100%; height: 236px;",
            Class = "block",
        };
        vortexSurface.Attributes["data-slot"] = "arc-black-hole-stage";

        var rows = new NodeList(all.Count);
        for (int i = 0; i < all.Count; i++)
        {
            var item = all[i];
            if (removed.Contains(item.Id)) continue;
            bool isSel = selected.Contains(item.Id);
            bool inFlight = running && dir == BlackHoleDirection.Swallow && _batchIds.Contains(item.Id);
            string id = item.Id;
            var row = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "flex w-full items-center justify-between gap-3 rounded-control border px-3 py-2 text-left cursor-pointer transition-all",
                    inFlight
                        ? "border-accent/40 bg-accent-subtle/40 opacity-25 scale-95"
                        : isSel
                            ? "border-accent bg-accent-subtle/60 text-foreground"
                            : "border-border-subtle bg-surface-raised text-foreground hover:bg-surface-muted/60"),
                OnClick = _ => ToggleSelect(id),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2.5 min-w-0",
                        Children =
                        [
                            new Div
                            {
                                Class = ArcSpecialParts.Cn(
                                    "size-4 rounded border flex items-center justify-center shrink-0",
                                    isSel ? "border-accent bg-accent text-accent-foreground" : "border-border-strong bg-surface"),
                                Children = isSel ? [ArcSpecialParts.Glyph(ArcIcons.Check, "size-3")] : [],
                            },
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new UIText(item.Title) { Class = "text-xs font-semibold truncate" },
                                    new UIText(item.Subtitle) { Class = "text-[11px] text-secondary truncate" },
                                ],
                            },
                        ],
                    },
                    new Span(item.Meta) { Class = "text-[11px] text-muted shrink-0" },
                ],
            };
            row.Attributes["type"] = "button";
            row.Attributes["data-slot"] = "arc-black-hole-item";
            rows.Add(row);
        }

        var deleteBtn = new UIButton
        {
            Disabled = running || selected.Count == 0,
            Class = "inline-flex items-center gap-1.5 rounded-pill border border-danger/40 bg-danger-subtle px-3 py-1 text-xs font-semibold text-danger cursor-pointer disabled:opacity-45",
            OnClick = _ => StartSwallow(),
            Children =
            [
                ArcSpecialParts.Glyph(ArcIcons.Trash2, "size-3.5"),
                new UIText(selected.Count > 0 ? FormattableString.Invariant($"Swallow {selected.Count}") : "Select items"),
            ],
        };
        deleteBtn.Attributes["type"] = "button";
        deleteBtn.Attributes["data-slot"] = "arc-black-hole-swallow";

        var undoBtn = new UIButton
        {
            Disabled = running || removed.Count == 0,
            Class = "inline-flex items-center gap-1.5 rounded-pill border border-border bg-surface-raised px-3 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer disabled:opacity-40",
            OnClick = _ => StartRelease(),
            Children =
            [
                ArcSpecialParts.Glyph(ArcIcons.RotateCcw, "size-3.5"),
                new UIText(removed.Count > 0 ? FormattableString.Invariant($"Release ({removed.Count})") : "Release"),
            ],
        };
        undoBtn.Attributes["type"] = "button";
        undoBtn.Attributes["data-slot"] = "arc-black-hole-release";

        var root = new Div
        {
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                                new Span(running
                                    ? (dir == BlackHoleDirection.Swallow ? "Event horizon open" : "Releasing mass")
                                    : FormattableString.Invariant($"{all.Count - removed.Count} items"))
                                {
                                    Class = "rounded-pill bg-surface-muted px-2 py-0.5 text-[11px] font-medium text-secondary",
                                },
                            ],
                        },
                        new Div { Class = "flex items-center gap-1.5", Children = [deleteBtn, undoBtn] },
                    ],
                },
                new Div
                {
                    Class = "rounded-panel border border-border overflow-hidden shadow-inner",
                    Children = [vortexSurface],
                },
                new Div { Class = "flex flex-col gap-1.5", Children = rows },
            ],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-black-hole",
            "flex flex-col gap-3 rounded-surface border border-border bg-surface p-4 shadow-resting w-full max-w-[480px]",
            Class,
            Rest);
    }

    private static double EaseOutBack(double p)
    {
        p = Math.Clamp(p, 0.0, 1.0);
        double q = p - 1.0;
        return 1.0 + (BackOvershoot + 1.0) * q * q * q + BackOvershoot * q * q;
    }

    private static double EaseOutCubic(double p)
    {
        p = Math.Clamp(p, 0.0, 1.0);
        double q = 1.0 - p;
        return 1.0 - q * q * q;
    }

    private static void EvaluateHoleState(double tMs, float baseR, out float coreR, out float shockR, out float shockAlpha)
    {
        double core;
        if (tMs <= OpenStartMs) core = baseR * 0.48;
        else if (tMs < OpenStartMs + OpenLengthMs) core = baseR * (0.48 + 0.52 * EaseOutBack((tMs - OpenStartMs) / OpenLengthMs));
        else if (tMs < GrowStartMs) core = baseR;
        else if (tMs < GrowEndMs) core = baseR * (1.0 + CoreGrowth * (tMs - GrowStartMs) / (GrowEndMs - GrowStartMs));
        else if (tMs < CollapseStartMs) core = baseR * (1.0 + CoreGrowth);
        else if (tMs < CollapseStartMs + CollapseLengthMs)
        {
            double p = (tMs - CollapseStartMs) / CollapseLengthMs;
            core = baseR * (1.0 + CoreGrowth) * Math.Max(0.18, 1.0 - Math.Pow(p, CollapsePower));
        }
        else core = baseR * 0.48;

        coreR = (float)core;
        shockR = 0f;
        shockAlpha = 0f;
        if (tMs > ShockStartMs && tMs < ShockStartMs + ShockLengthMs)
        {
            double p = (tMs - ShockStartMs) / ShockLengthMs;
            shockR = (float)(baseR * 0.8 + 112.0 * EaseOutCubic(p));
            shockAlpha = (float)(0.85 * (1.0 - p) * (1.0 - p));
        }
    }

    /// <summary>
    /// Forward point-mass lens deflection derived from <c>BlackHoleMath.LensSource</c>:
    /// curves spacetime grid vertices around the Einstein ring of radius <paramref name="einstein"/>.
    /// </summary>
    private static Point DeflectByGravity(float x, float y, float cx, float cy, float einstein, float coreR)
    {
        float dx = x - cx;
        float dy = y - cy;
        float r2 = dx * dx + dy * dy;
        float minR = MathF.Max(coreR * 0.9f, 8f);
        if (r2 < 1e-4f) return new Point(cx, cy);
        float r = MathF.Sqrt(r2);
        // Point-mass Einstein deflection pushes background rays tangentially outward around the horizon
        float e2 = einstein * einstein;
        float shift = (e2 / (r + einstein * 0.65f)) * 0.42f;
        float newR = MathF.Max(minR, r + shift);
        float scale = newR / r;
        return new Point(cx + dx * scale, cy + dy * scale);
    }

    private static void DrawBlackHoleScene(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        float phase,
        float baseR,
        bool running,
        BlackHoleDirection dir,
        float progress,
        List<int> batchIndices,
        int selectedCount)
    {
        if (bounds.Width <= 4f || bounds.Height <= 4f) return;

        float cx = bounds.Center.X;
        float cy = bounds.Center.Y;

        double swallowTimeMs = running
            ? (dir == BlackHoleDirection.Swallow ? progress * ReferenceDurationMs : (1.0 - progress) * ReferenceDurationMs)
            : 460.0;

        float coreR;
        float shockR;
        float shockAlpha;
        if (running)
        {
            EvaluateHoleState(swallowTimeMs, baseR, out coreR, out shockR, out shockAlpha);
        }
        else
        {
            float breathe = 1f + 0.045f * MathF.Sin(phase * 1.4f);
            coreR = baseR * 0.92f * breathe;
            shockR = 0f;
            shockAlpha = 0f;
        }

        float einstein = coreR * EinsteinRatio;
        float intensity = running ? MathF.Sin(Math.Clamp(progress, 0f, 1f) * MathF.PI) : 0.35f;

        dc.Save();
        dc.ClipRect(bounds);

        // 1. Deep space backdrop with subtle violet-indigo radial depth
        Color spaceCenter = tokens.IsDark ? new Color(0.055f, 0.058f, 0.105f, 1f) : new Color(0.065f, 0.072f, 0.135f, 1f);
        Color spaceEdge = new Color(0.018f, 0.020f, 0.036f, 1f);
        var spaceBg = new RadialGradientBrush(
            new Point(cx, cy),
            MathF.Max(bounds.Width, bounds.Height) * 0.72f,
            [
                new GradientStop(0f, spaceCenter),
                new GradientStop(0.55f, new Color(0.032f, 0.036f, 0.068f, 1f)),
                new GradientStop(1f, spaceEdge),
            ]);
        dc.FillRect(bounds, new Paint(spaceBg));

        // 2. Gravitationally lensed spacetime coordinate grid
        Color gridCol = ArcSpecialParts.LerpColor(new Color(0.42f, 0.56f, 0.96f, 1f), tokens.Accent, 0.35f);
        float gridAlpha = 0.18f + intensity * 0.14f;
        const float step = 22f;
        const int subdiv = 22;

        // Horizontal warped field lines
        for (float y = bounds.Top + 12f; y < bounds.Bottom; y += step)
        {
            var pb = new PathBuilder();
            for (int s = 0; s <= subdiv; s++)
            {
                float x = bounds.Left + (bounds.Width * s) / subdiv;
                var p = DeflectByGravity(x, y, cx, cy, einstein, coreR);
                if (s == 0) pb.MoveTo(p);
                else pb.LineTo(p);
            }
            float distNorm = MathF.Abs(y - cy) / (bounds.Height * 0.55f);
            float lineA = Math.Clamp(gridAlpha * (1.15f - distNorm * 0.65f), 0.04f, 0.34f);
            dc.StrokePath(pb.ToPath(), ArcSpecialParts.WithAlpha(gridCol, lineA), new Stroke(0.9f));
        }

        // Vertical warped field lines
        for (float x = bounds.Left + 14f; x < bounds.Right; x += step)
        {
            var pb = new PathBuilder();
            for (int s = 0; s <= subdiv; s++)
            {
                float y = bounds.Top + (bounds.Height * s) / subdiv;
                var p = DeflectByGravity(x, y, cx, cy, einstein, coreR);
                if (s == 0) pb.MoveTo(p);
                else pb.LineTo(p);
            }
            float distNorm = MathF.Abs(x - cx) / (bounds.Width * 0.55f);
            float lineA = Math.Clamp(gridAlpha * (1.15f - distNorm * 0.65f), 0.04f, 0.34f);
            dc.StrokePath(pb.ToPath(), ArcSpecialParts.WithAlpha(gridCol, lineA), new Stroke(0.9f));
        }

        // Lensed background stars
        for (int i = 0; i < StarSeeds.Length; i += 2)
        {
            float sx = bounds.Left + StarSeeds[i] * bounds.Width;
            float sy = bounds.Top + StarSeeds[i + 1] * bounds.Height;
            var lp = DeflectByGravity(sx, sy, cx, cy, einstein * 1.05f, coreR);
            float tw = 0.45f + 0.55f * MathF.Sin(phase * 2.1f + i * 1.3f);
            float sr = (i % 4 == 0) ? 1.5f : 1.0f;
            ArcSpecialParts.DrawCircle(dc, lp.X, lp.Y, sr, new Color(0.86f, 0.92f, 1f, 0.25f + 0.45f * tw));
        }

        // 3. Einstein ring & gravitational aura glow (back layer)
        var outerGlow = new RadialGradientBrush(
            new Point(cx, cy),
            einstein * 1.25f,
            [
                new GradientStop(0f, new Color(0.0f, 0.0f, 0.0f, 0.85f)),
                new GradientStop(0.28f, new Color(0.98f, 0.55f, 0.22f, 0.36f + intensity * 0.25f)),
                new GradientStop(0.52f, ArcSpecialParts.WithAlpha(tokens.Accent, 0.22f + intensity * 0.18f)),
                new GradientStop(0.78f, new Color(0.32f, 0.45f, 0.98f, 0.08f)),
                new GradientStop(1f, new Color(0f, 0f, 0f, 0f)),
            ]);
        ArcSpecialParts.DrawCircle(dc, cx, cy, einstein * 1.25f, new Paint(outerGlow, BlendMode.Plus));

        // 4. Relativistic tilted accretion disk (back-half photon arc bent over top of shadow)
        float diskRx = coreR * 3.15f;
        float diskRy = coreR * 0.82f;
        var warmCore = new Color(1.00f, 0.88f, 0.62f, 1f);
        var amber = new Color(0.99f, 0.54f, 0.18f, 1f);
        var violet = new Color(0.56f, 0.36f, 0.98f, 1f);
        var cyan = new Color(0.26f, 0.84f, 0.98f, 1f);

        // Gravitationally lensed upper halo arch (light from behind the black hole bent upward)
        for (int arch = 0; arch < 3; arch++)
        {
            float ar = coreR * (1.28f + arch * 0.24f);
            float aa = (0.58f - arch * 0.16f) * (0.75f + 0.35f * intensity);
            var upperArch = ArcSpecialParts.BuildArcPath(cx, cy - coreR * 0.06f, ar, Math.PI * 1.06, Math.PI * 0.88, 36);
            Color archCol = arch == 0 ? warmCore : arch == 1 ? amber : violet;
            dc.StrokePath(upperArch, new Paint(ArcSpecialParts.WithAlpha(archCol, aa), BlendMode.Plus), new Stroke(3.2f - arch * 0.7f, StrokeCap.Round));

            // Lower gravitationally lensed counter-image
            var lowerArch = ArcSpecialParts.BuildArcPath(cx, cy + coreR * 0.08f, ar * 0.92f, Math.PI * 0.12, Math.PI * 0.76, 30);
            dc.StrokePath(lowerArch, new Paint(ArcSpecialParts.WithAlpha(arch == 0 ? amber : cyan, aa * 0.65f), BlendMode.Plus), new Stroke(2.2f - arch * 0.45f, StrokeCap.Round));
        }

        // Swirling relativistic accretion disk rings (tilted slightly at -11°)
        dc.Save();
        dc.Transform(Matrix3x2.CreateRotation(-0.19f, new Vector2(cx, cy)));

        for (int band = 4; band >= 0; band--)
        {
            float frac = band / 4f;
            float rx = coreR * 1.32f + frac * (diskRx - coreR * 1.32f);
            float ry = coreR * 0.42f + frac * (diskRy - coreR * 0.42f);
            var ringRect = new Rect(cx - rx, cy - ry, rx * 2f, ry * 2f);
            var conic = new ConicGradientBrush(
                new Point(cx, cy),
                phase * (1.25f + (1f - frac) * 1.1f) + band * 0.6f,
                [
                    new GradientStop(0.00f, ArcSpecialParts.WithAlpha(warmCore, 0.82f - frac * 0.38f)),
                    new GradientStop(0.22f, ArcSpecialParts.WithAlpha(amber, 0.72f - frac * 0.34f)),
                    new GradientStop(0.48f, ArcSpecialParts.WithAlpha(violet, 0.48f - frac * 0.22f)),
                    new GradientStop(0.72f, ArcSpecialParts.WithAlpha(cyan, 0.56f - frac * 0.26f)),
                    new GradientStop(1.00f, ArcSpecialParts.WithAlpha(warmCore, 0.82f - frac * 0.38f)),
                ]);
            dc.StrokePath(
                VectorPath.FromEllipse(ringRect),
                new Paint(conic, BlendMode.Plus),
                new Stroke(4.2f - frac * 2.0f));
        }

        // Orbiting luminous accretion filaments & sparks
        const int particleCount = 34;
        for (int i = 0; i < particleCount; i++)
        {
            float seed = i / (float)particleCount;
            float radialNorm = ((seed * 1.73f + phase * (0.14f + 0.08f * (i % 3))) % 1f);
            float rScale = 1f - radialNorm;
            float prx = coreR * 1.18f + rScale * (diskRx * 1.15f - coreR * 1.18f);
            float pry = coreR * 0.36f + rScale * (diskRy * 1.15f - coreR * 0.36f);
            float ang = seed * MathF.PI * 2f + phase * (1.35f + radialNorm * 2.6f);
            float px = cx + MathF.Cos(ang) * prx;
            float py = cy + MathF.Sin(ang) * pry;
            // Doppler brightening on approaching left limb
            float doppler = 0.65f + 0.35f * (-MathF.Cos(ang));
            Color pc = (i % 4) switch
            {
                0 => warmCore,
                1 => amber,
                2 => cyan,
                _ => violet,
            };
            float pa = Math.Clamp((0.28f + 0.68f * radialNorm) * doppler, 0.1f, 0.95f);
            float pr = 1.1f + (1f - radialNorm) * 1.9f;
            ArcSpecialParts.DrawCircle(dc, px, py, pr, new Paint(ArcSpecialParts.WithAlpha(pc, pa), BlendMode.Plus));
        }

        dc.Restore();

        // 5. Logarithmic spiral infall of swallowed item strips (BlackHoleMath.Spiral)
        int activeCards = running && batchIndices.Count > 0 ? batchIndices.Count : Math.Min(3, selectedCount);
        if (activeCards > 0)
        {
            for (int c = 0; c < activeCards; c++)
            {
                int itemIdx = (running && c < batchIndices.Count) ? batchIndices[c] : c;
                double baseTheta = -Math.PI * 0.85 + c * (Math.PI * 2.0 / Math.Max(1, activeCards)) + (running ? 0.0 : phase * 0.32);
                double r0 = Math.Min(bounds.Width * 0.44, bounds.Height * 0.44);
                double fallStart = FallDelayMs + c * 95.0;

                double factor;
                if (running)
                {
                    double p = (swallowTimeMs - fallStart) / FallLengthMs;
                    factor = p <= 0.0 ? 1.0 : p >= 1.0 ? 0.0 : Math.Cos(p * Math.PI * 0.5);
                }
                else
                {
                    // Gentle preview orbit showing ready-to-swallow cards outside the photon sphere
                    factor = 0.82 + 0.06 * Math.Sin(phase * 1.6 + c * 2.1);
                }

                if (factor <= 0.02) continue;

                // Draw stretched spaghettification tail along the logarithmic spiral
                Color cardAccent = ArcSpecialParts.SeriesColor(tokens, itemIdx);
                for (int seg = 4; seg >= 0; seg--)
                {
                    double fSeg = Math.Clamp(factor + seg * (running ? 0.055 : 0.02), 0.02, 1.0);
                    double rSeg = r0 * fSeg;
                    double thSeg = baseTheta - SpiralPitch * Math.Log(fSeg);
                    float sx = cx + (float)(rSeg * Math.Cos(thSeg));
                    float sy = cy + (float)(rSeg * Math.Sin(thSeg) * 0.68);
                    float segAlpha = (float)(factor * (1.0 - seg * 0.18) * (running ? 0.85 : 0.5));
                    float cw = (float)(34.0 * (0.35 + 0.65 * factor) * (1.0 - seg * 0.12));
                    float ch = (float)(12.0 * (0.28 + 0.72 * factor) * (1.0 - seg * 0.14));

                    dc.Save();
                    dc.Transform(Matrix3x2.CreateRotation((float)(thSeg + Math.PI * 0.5), new Vector2(sx, sy)));
                    var chipRect = new Rect(sx - cw * 0.5f, sy - ch * 0.5f, cw, ch);
                    if (seg == 0)
                    {
                        dc.FillRoundRect(new RoundRect(chipRect, 4f), ArcSpecialParts.WithAlpha(new Color(0.95f, 0.97f, 1f, 1f), segAlpha * 0.92f));
                        dc.FillRoundRect(new RoundRect(new Rect(chipRect.Left + 3f, chipRect.Top + 3f, MathF.Max(2f, cw * 0.28f), MathF.Max(2f, ch - 6f)), 2f), ArcSpecialParts.WithAlpha(cardAccent, segAlpha));
                    }
                    else
                    {
                        dc.FillRoundRect(new RoundRect(chipRect, 4f), new Paint(ArcSpecialParts.WithAlpha(cardAccent, segAlpha * 0.42f), BlendMode.Plus));
                    }
                    dc.Restore();
                }
            }
        }

        // 6. Dark gravitational halo + Pitch-black Event Horizon Core + Multi-color Photon Ring
        var darkHalo = new RadialGradientBrush(
            new Point(cx, cy),
            coreR * 1.65f,
            [
                new GradientStop(0.00f, new Color(0f, 0f, 0f, 1f)),
                new GradientStop(0.62f, new Color(0f, 0f, 0f, 0.98f)),
                new GradientStop(0.76f, new Color(0.02f, 0.01f, 0.04f, 0.55f)),
                new GradientStop(1.00f, new Color(0f, 0f, 0f, 0f)),
            ]);
        ArcSpecialParts.DrawCircle(dc, cx, cy, coreR * 1.65f, new Paint(darkHalo));

        // Event horizon black sphere
        ArcSpecialParts.DrawCircle(dc, cx, cy, coreR, new Color(0.01f, 0.01f, 0.015f, 1f));

        // Crisp multi-layer photon ring hugging the event horizon
        var photonBrush = new ConicGradientBrush(
            new Point(cx, cy),
            -phase * 1.8f,
            [
                new GradientStop(0.00f, new Color(1.00f, 0.96f, 0.85f, 0.95f)),
                new GradientStop(0.28f, new Color(1.00f, 0.62f, 0.24f, 0.88f)),
                new GradientStop(0.55f, new Color(0.68f, 0.46f, 1.00f, 0.72f)),
                new GradientStop(0.78f, new Color(0.35f, 0.88f, 1.00f, 0.85f)),
                new GradientStop(1.00f, new Color(1.00f, 0.96f, 0.85f, 0.95f)),
            ]);
        dc.StrokePath(
            VectorPath.FromEllipse(new Rect(cx - coreR - 1.2f, cy - coreR - 1.2f, (coreR + 1.2f) * 2f, (coreR + 1.2f) * 2f)),
            new Paint(photonBrush, BlendMode.Plus),
            new Stroke(2.4f));
        ArcSpecialParts.StrokeCircle(dc, cx, cy, coreR + 0.4f, new Color(1f, 0.97f, 0.9f, 0.65f), new Stroke(0.9f));

        // Front foreground flare crossing the lower edge of the black sphere
        dc.Save();
        dc.Transform(Matrix3x2.CreateRotation(-0.19f, new Vector2(cx, cy)));
        var frontArc = ArcSpecialParts.BuildArcPath(cx, cy, coreR * 1.48f, Math.PI * 0.06, Math.PI * 0.88, 32);
        dc.StrokePath(
            frontArc,
            new Paint(new LinearGradientBrush(
                new Point(cx - coreR * 1.5f, cy),
                new Point(cx + coreR * 1.5f, cy),
                [
                    new GradientStop(0f, new Color(1f, 0.88f, 0.64f, 0.0f)),
                    new GradientStop(0.3f, new Color(1f, 0.92f, 0.74f, 0.85f)),
                    new GradientStop(0.65f, new Color(1f, 0.56f, 0.22f, 0.75f)),
                    new GradientStop(1f, new Color(0.45f, 0.82f, 1f, 0.0f)),
                ]), BlendMode.Plus),
            new Stroke(2.8f, StrokeCap.Round));
        dc.Restore();

        // 7. Post-collapse shockwave ring (EaseOutCubic radius, (1-p)² opacity)
        if (shockAlpha > 0.01f && shockR > 1f)
        {
            var shockGrad = new RadialGradientBrush(
                new Point(cx, cy),
                shockR + 8f,
                [
                    new GradientStop(Math.Clamp((shockR - 8f) / (shockR + 8f), 0f, 0.95f), new Color(1f, 1f, 1f, 0f)),
                    new GradientStop(Math.Clamp(shockR / (shockR + 8f), 0.05f, 0.98f), new Color(0.85f, 0.92f, 1f, shockAlpha)),
                    new GradientStop(1f, new Color(0.45f, 0.72f, 1f, 0f)),
                ]);
            ArcSpecialParts.DrawCircle(dc, cx, cy, shockR + 8f, new Paint(shockGrad, BlendMode.Plus));
            ArcSpecialParts.StrokeCircle(dc, cx, cy, shockR, new Color(1f, 0.96f, 0.88f, shockAlpha * 0.9f), new Stroke(2.0f));
        }

        dc.Restore();
    }
}
