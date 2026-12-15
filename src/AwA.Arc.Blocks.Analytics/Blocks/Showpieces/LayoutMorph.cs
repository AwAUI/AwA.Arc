using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Morphable card item displayed across the six spatial layouts in <see cref="LayoutMorph"/>.</summary>
public sealed record MorphCardItem(string Id, string Title, string Category, string Metric, string Detail, int ColorIndex);

/// <summary>
/// Spatial multi-layout gallery (1:1 port of official <c>uiarc.dev/components/blocks/layout-morph</c>):
/// <para>
/// Renders a curated 24-card gallery on a retained <see cref="DrawingSurface"/> where every card smoothly flies
/// along staggered 60Hz spring trajectories between Grid, Masonry, List, Fan, Carousel, and 3D Helix views—complete
/// with procedural cover artwork, drag-to-spin / scrub physics in spatial modes, an expandable open-card detail view
/// with bookmarking, and zero per-frame DOM rebuilds or idle timers.
/// </para>
/// </summary>
public sealed partial class LayoutMorph : Component
{
    private static readonly SegmentedOption[] LayoutOptions =
    [
        new("grid", "Grid"),
        new("masonry", "Masonry"),
        new("list", "List"),
        new("fan", "Fan"),
        new("carousel", "Carousel"),
        new("helix", "3D Helix"),
    ];

    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private struct CardSpring
    {
        public float X, Y, W, H, RotDeg, ZOrder, Alpha;
        public float Vx, Vy, Vw, Vh, Vrot;
        public float Tx, Ty, Tw, Th, TRotDeg, TZOrder, TAlpha;
        public bool Initialized;
    }

    private readonly State<string> _mode = new("grid");
    private readonly State<string> _activeId = new("m1");
    private readonly State<bool> _detailOpen = new(false);
    private readonly State<int> _savedMask = new(0);
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _surfaceRef = new();
    private readonly ShowpieceCanvasText _text = new();

    private CardSpring[] _cards = Array.Empty<CardSpring>();
    private int[] _drawOrder = Array.Empty<int>();
    private IReadOnlyList<MorphCardItem> _lastItems = Array.Empty<MorphCardItem>();
    private Rect _stageBounds = new(0, 0, 760, 412);

    // Interactive spatial orbit/scrub state for Fan / Carousel / 3D Helix (0 DOM rebuilds!)
    private float _phase;
    private float _phaseVel;
    private bool _dragging;
    private bool _dragMoved;
    private Point _downPos;
    private Point _lastPos;
    private int _hoveredIndex = -1;

    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private IDisposable? _frameSchedule;
    private Action? _tickAction;
    private int _paintVersion;
    private bool _readyFired;

    // ---- Diagnostics ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;

    public string Title { get; set; } = "Multi-layout gallery morph";
    public string Subtitle { get; set; } = "24 cards flying on springs between Grid, Masonry, List, Fan, Carousel, and a 3D Helix.";
    public IReadOnlyList<MorphCardItem> Items { get; set; } = DefaultItems;
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<LayoutMorph>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public string ActiveMode => _mode.Peek();
    public string ActiveCardId => _activeId.Peek();

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    /// <summary>Switches the gallery layout and flies every card to its new position on staggered springs.</summary>
    public void SetMode(string mode)
    {
        string normalized = NormalizeMode(mode);
        _mode.Value = normalized;
        _detailOpen.Value = false;
        _announcement.Value = "Morphed gallery layout to " + normalized + " view.";
        RecomputeTargets(animate: EffectiveMotionLevel == ArcMotionLevel.Full);
    }

    /// <summary>Selects a card by ID and optionally opens its detail view.</summary>
    public void SelectCardById(string id, bool openDetail = false)
    {
        var items = Items ?? Array.Empty<MorphCardItem>();
        for (int i = 0; i < items.Count; i++)
        {
            if (string.Equals(items[i].Id, id, StringComparison.Ordinal))
            {
                _activeId.Value = id;
                if (openDetail) _detailOpen.Value = true;
                _announcement.Value = "Selected " + items[i].Title + " (" + items[i].Metric + ").";
                RecomputeTargets(animate: EffectiveMotionLevel == ArcMotionLevel.Full);
                return;
            }
        }
    }

    protected override void OnUnmount()
    {
        StopAnimationLoop();
    }

    protected override Node Build()
    {
        BuildCount++;
        var items = Items ?? Array.Empty<MorphCardItem>();
        if (items.Count == 0)
        {
            return BlockParts.Shell("arc-block-layout-morph", Class, Rest, [BlockParts.HeaderBar(Title, Subtitle)]);
        }

        string mode = NormalizeMode(_mode.Value);
        string activeId = _activeId.Value;
        bool detailOpen = _detailOpen.Value;
        int savedMask = _savedMask.Value;

        int activeIdx = 0;
        for (int i = 0; i < items.Count; i++)
        {
            if (string.Equals(items[i].Id, activeId, StringComparison.Ordinal)) { activeIdx = i; break; }
        }
        var active = items[activeIdx];

        _lastItems = items;
        if (_cards.Length != items.Count)
        {
            _cards = new CardSpring[items.Count];
            _drawOrder = new int[items.Count];
            for (int i = 0; i < items.Count; i++) _drawOrder[i] = i;
        }
        RecomputeTargets(animate: EffectiveMotionLevel == ArcMotionLevel.Full && IsMounted, triggerLoop: false);

        UseEffect(() =>
        {
            if (!_readyFired)
            {
                _readyFired = true;
                OnReady?.Invoke(this);
            }
            if (NeedsAnimation()) EnsureAnimationLoop();
            return StopAnimationLoop;
        });

        var trailing = new SegmentedControl
        {
            Options = LayoutOptions,
            Value = mode,
            Size = ControlSize.Small,
            OnValueChange = SetMode,
        };

        _paintDelegate ??= PaintSurface;
        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Width = 760f,
            Height = 412f,
            PaintVersion = _paintVersion,
            ClipToBounds = true,
            OnContentBoxChanged = (box, _) =>
            {
                if (box.Width > 8f && box.Height > 8f)
                {
                    _stageBounds = box;
                    RecomputeTargets(animate: false, triggerLoop: false);
                    InvalidateSurface();
                }
            },
            Style = "width: 100%; height: 412px;",
            Class = "block select-none",
        };
        surface.Attributes["data-slot"] = "arc-layout-morph-surface";

        bool isInteractiveSpin = mode is "carousel" or "helix" or "fan";
        var stageChildren = new NodeList
        {
            surface,
            new Div
            {
                Class = "flex items-center justify-between gap-2 flex-wrap border-t border-border-subtle bg-surface px-4 py-2.5",
                Children =
                [
                    new UIText(isInteractiveSpin
                        ? "Drag horizontally to spin · Click any card to inspect"
                        : string.Format(CultureInfo.InvariantCulture, "{0} cards · Switch layout to watch every card fly into place", items.Count))
                    {
                        Class = "text-[11px] text-muted",
                    },
                    new Div
                    {
                        Class = "flex items-center gap-1.5",
                        Children =
                        [
                            BlockParts.PillButton("← Prev", false, () => StepActive(items, -1)),
                            BlockParts.PillButton("Next →", false, () => StepActive(items, 1)),
                            BlockParts.PillButton(detailOpen ? "Close detail" : "Open card", detailOpen, () => _detailOpen.Value = !detailOpen),
                        ],
                    },
                ],
            },
        };

        var stage = new Div
        {
            Class = BlockParts.Cn(
                "relative w-full overflow-hidden rounded-panel border border-border bg-surface-raised select-none",
                isInteractiveSpin ? "cursor-grab active:cursor-grabbing" : "cursor-pointer"),
            OnPointerDown = OnStagePointerDown,
            OnPointerMove = OnStagePointerMove,
            OnPointerUp = OnStagePointerUp,
            Children = stageChildren,
        };
        stage.Attributes["data-slot"] = "arc-layout-morph-stage";

        Color activeColor = BlockParts.SeriesColor(active.ColorIndex);
        bool isSaved = (savedMask & (1 << (activeIdx % 30))) != 0;

        var bodyChildren = new NodeList { stage };

        // Optional expanded card detail drawer (official Arc open-card view with Save toggle)
        if (detailOpen)
        {
            bodyChildren.Add(new Div
            {
                Class = "flex flex-col sm:flex-row items-start sm:items-center justify-between gap-4 rounded-panel border border-accent/45 bg-accent-subtle/20 p-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-3.5 min-w-0 flex-1",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex size-12 shrink-0 items-center justify-center rounded-control text-sm font-bold text-white shadow-resting",
                                Style = "background-color: " + Oklch.ToCssHex(activeColor) + ";",
                                Children = [new UIText("#" + (activeIdx + 1).ToString(CultureInfo.InvariantCulture))],
                            },
                            new Div
                            {
                                Class = "flex flex-col gap-1 min-w-0",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex items-center gap-2 flex-wrap",
                                        Children =
                                        [
                                            new UIText(active.Title) { Class = "text-sm font-semibold text-foreground" },
                                            new Badge { Variant = BadgeVariant.Outline, Children = [new UIText(active.Category)] },
                                            new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(active.Metric)] },
                                        ],
                                    },
                                    new UIText(active.Detail) { Class = "text-xs text-secondary leading-relaxed" },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2 shrink-0",
                        Children =
                        [
                            BlockParts.PillButton(isSaved ? "Saved" : "Save", isSaved, () =>
                            {
                                int bit = 1 << (activeIdx % 30);
                                _savedMask.Value = _savedMask.Peek() ^ bit;
                            }),
                            BlockParts.PillButton("Close", false, () => _detailOpen.Value = false),
                        ],
                    },
                ],
            });
        }
        else
        {
            // Compact active card inspector bar
            bodyChildren.Add(new Div
            {
                Class = "flex flex-col sm:flex-row sm:items-center justify-between gap-3 rounded-panel border border-border bg-surface-raised px-4 py-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-3 min-w-0 flex-1",
                        Children =
                        [
                            new Div { Class = "size-2.5 rounded-pill shrink-0", Style = "background-color: " + Oklch.ToCssHex(activeColor) + ";" },
                            new Div
                            {
                                Class = "flex flex-col gap-0.5 min-w-0",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex items-center gap-2 flex-wrap",
                                        Children =
                                        [
                                            new UIText(active.Title) { Class = "text-xs font-semibold text-foreground" },
                                            new Badge { Variant = BadgeVariant.Outline, Children = [new UIText(active.Category)] },
                                        ],
                                    },
                                    new UIText(active.Detail) { Class = "text-[11px] text-secondary truncate" },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2 shrink-0",
                        Children =
                        [
                            new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(active.Metric)] },
                            new UIText(string.Format(CultureInfo.InvariantCulture, "{0} / {1}", activeIdx + 1, items.Count)) { Class = "text-[11px] text-muted tabular-nums" },
                        ],
                    },
                ],
            });
        }

        return BlockParts.Shell(
            "arc-block-layout-morph",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, trailing, ArcIcons.LayoutTemplate),
                new Div
                {
                    Class = "flex flex-col gap-3.5 p-5",
                    Children = bodyChildren,
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private void StepActive(IReadOnlyList<MorphCardItem> items, int delta)
    {
        if (items.Count == 0) return;
        int cur = 0;
        for (int i = 0; i < items.Count; i++)
        {
            if (string.Equals(items[i].Id, _activeId.Peek(), StringComparison.Ordinal)) { cur = i; break; }
        }
        int next = ((cur + delta) % items.Count + items.Count) % items.Count;
        _phase += delta * (MathF.Tau / MathF.Max(6, items.Count));
        SelectCardById(items[next].Id, openDetail: _detailOpen.Peek());
    }

    private static string NormalizeMode(string mode) => mode switch
    {
        "stack" => "fan",
        "ring" => "carousel",
        "compact" => "masonry",
        "grid" or "masonry" or "list" or "fan" or "carousel" or "helix" => mode,
        _ => "grid",
    };

    // ---- Retained 60Hz Spring Layout Engine (0 DOM rebuilds during flight!) ----

    private Point ToLocal(PointerEvent e)
    {
        if (_surfaceRef.Current is { } el)
        {
            var r = el.GetBoundingClientRect();
            return new Point(e.Position.X - r.Left, e.Position.Y - r.Top);
        }
        return e.Position;
    }

    private int HitTestCard(Point pt)
    {
        // Test front-to-back according to Z-order
        for (int k = _drawOrder.Length - 1; k >= 0; k--)
        {
            int idx = _drawOrder[k];
            if ((uint)idx >= (uint)_cards.Length) continue;
            ref var c = ref _cards[idx];
            if (c.Alpha < 0.15f) continue;

            float dx = pt.X - c.X;
            float dy = pt.Y - c.Y;
            if (MathF.Abs(c.RotDeg) > 0.5f)
            {
                float rad = -c.RotDeg * (MathF.PI / 180f);
                float cos = MathF.Cos(rad), sin = MathF.Sin(rad);
                float rx = dx * cos - dy * sin;
                float ry = dx * sin + dy * cos;
                dx = rx;
                dy = ry;
            }
            if (MathF.Abs(dx) <= c.W * 0.5f && MathF.Abs(dy) <= c.H * 0.5f)
            {
                return idx;
            }
        }
        return -1;
    }

    private void OnStagePointerDown(PointerEvent e)
    {
        var pt = ToLocal(e);
        _dragging = true;
        _dragMoved = false;
        _downPos = pt;
        _lastPos = pt;
    }

    private void OnStagePointerMove(PointerEvent e)
    {
        var pt = ToLocal(e);
        string mode = NormalizeMode(_mode.Peek());
        if (_dragging)
        {
            if (!_dragMoved && (MathF.Abs(pt.X - _downPos.X) > 4f || MathF.Abs(pt.Y - _downPos.Y) > 4f))
            {
                _dragMoved = true;
            }
            if (_dragMoved && mode is "carousel" or "helix" or "fan")
            {
                float dx = pt.X - _lastPos.X;
                _phase += dx * 0.0085f;
                _phaseVel = dx * 0.16f;
                RecomputeTargets(animate: false, triggerLoop: false);
                InvalidateSurface();
            }
            _lastPos = pt;
            return;
        }

        int hit = HitTestCard(pt);
        if (hit != _hoveredIndex)
        {
            _hoveredIndex = hit;
            InvalidateSurface();
        }
    }

    private void OnStagePointerUp(PointerEvent e)
    {
        if (!_dragging) return;
        _dragging = false;

        if (!_dragMoved)
        {
            int hit = HitTestCard(ToLocal(e));
            if (hit >= 0 && hit < _lastItems.Count)
            {
                var item = _lastItems[hit];
                bool alreadyActive = string.Equals(item.Id, _activeId.Peek(), StringComparison.Ordinal);
                SelectCardById(item.Id, openDetail: alreadyActive && !_detailOpen.Peek());
            }
        }
        else if (EffectiveMotionLevel == ArcMotionLevel.Full && MathF.Abs(_phaseVel) > 0.05f)
        {
            EnsureAnimationLoop();
        }
    }

    private void RecomputeTargets(bool animate, bool triggerLoop = true)
    {
        var bounds = _stageBounds;
        int n = _cards.Length;
        if (n == 0 || bounds.Width <= 16f || bounds.Height <= 16f) return;

        string mode = NormalizeMode(_mode.Peek());
        string activeId = _activeId.Peek();
        float pad = 16f;
        float availW = bounds.Width - pad * 2f;
        float availH = bounds.Height - pad * 2f;

        if (mode == "grid")
        {
            int cols = availW >= 620f ? 6 : (availW >= 420f ? 4 : 3);
            int rows = (n + cols - 1) / cols;
            float gap = 10f;
            float cw = (availW - gap * (cols - 1)) / cols;
            float ch = MathF.Min(92f, (availH - gap * Math.Max(0, rows - 1)) / Math.Max(1, rows));
            float totalH = rows * ch + Math.Max(0, rows - 1) * gap;
            float startY = bounds.Top + pad + MathF.Max(0f, (availH - totalH) * 0.5f);

            for (int i = 0; i < n; i++)
            {
                int col = i % cols;
                int row = i / cols;
                SetTarget(i,
                    bounds.Left + pad + col * (cw + gap) + cw * 0.5f,
                    startY + row * (ch + gap) + ch * 0.5f,
                    cw, ch, 0f, i, 1f, animate);
            }
        }
        else if (mode == "masonry")
        {
            int cols = availW >= 600f ? 6 : (availW >= 400f ? 4 : 3);
            float gap = 10f;
            float cw = (availW - gap * (cols - 1)) / cols;
            static float MasonryHeight(int i) => ((i * 7 + 3) % 3) switch
            {
                0 => 112f,
                1 => 92f,
                _ => 78f,
            };

            // Pass 1: shortest-column packing at natural heights to find the tallest column
            Span<float> colY = stackalloc float[cols];
            Span<int> colOf = n <= 128 ? stackalloc int[n] : new int[n];
            for (int i = 0; i < n; i++)
            {
                int bestCol = 0;
                for (int c = 1; c < cols; c++)
                {
                    if (colY[c] < colY[bestCol]) bestCol = c;
                }
                colOf[i] = bestCol;
                colY[bestCol] += MasonryHeight(i) + gap;
            }
            float tallest = 0f;
            for (int c = 0; c < cols; c++) tallest = MathF.Max(tallest, colY[c] - gap);

            // Pass 2: scale every card uniformly so the whole masonry fits the stage without clipping
            float fit = tallest > 0f ? MathF.Min(1f, (availH - gap * 0.5f) / tallest) : 1f;
            colY.Clear();
            for (int i = 0; i < n; i++)
            {
                int col = colOf[i];
                float ch = MasonryHeight(i) * fit;
                float cx = bounds.Left + pad + col * (cw + gap) + cw * 0.5f;
                float cy = bounds.Top + pad + colY[col] + ch * 0.5f;
                colY[col] += ch + gap;
                SetTarget(i, cx, cy, cw, ch, 0f, i, 1f, animate);
            }
        }
        else if (mode == "list")
        {
            int cols = availW >= 540f ? 2 : 1;
            int rows = Math.Min(8, (n + cols - 1) / cols);
            float gapX = 12f;
            float gapY = 7f;
            float cw = (availW - gapX * (cols - 1)) / cols;
            float ch = MathF.Min(42f, (availH - gapY * Math.Max(0, rows - 1)) / Math.Max(1, rows));
            float startY = bounds.Top + pad;

            for (int i = 0; i < n; i++)
            {
                int col = i % cols;
                int row = i / cols;
                float cx = bounds.Left + pad + col * (cw + gapX) + cw * 0.5f;
                float cy = startY + row * (ch + gapY) + ch * 0.5f;
                bool inBounds = cy + ch * 0.5f <= bounds.Bottom - 6f;
                SetTarget(i, cx, cy, cw, ch, 0f, i, inBounds ? 1f : 0f, animate);
            }
        }
        else if (mode == "fan")
        {
            float cx = bounds.Left + bounds.Width * 0.5f;
            float cy = bounds.Top + bounds.Height * 0.55f;
            int showCount = Math.Min(n, 13);
            float spreadW = MathF.Min(availW * 0.86f, 760f);
            float cardW = MathF.Min(150f, availW * 0.26f);
            float cardH = MathF.Min(cardW * 1.28f, availH * 0.56f);

            for (int i = 0; i < n; i++)
            {
                bool isSel = i < _lastItems.Count && string.Equals(_lastItems[i].Id, activeId, StringComparison.Ordinal);
                float t = ((i - (showCount - 1) * 0.5f) / MathF.Max(1f, showCount * 0.5f)) + MathF.Sin(_phase) * 0.18f;
                float clamped = Math.Clamp(t, -1.35f, 1.35f);
                float x = cx + clamped * spreadW * 0.44f;
                float y = cy + clamped * clamped * 56f - (isSel ? 28f : 0f);
                float rot = clamped * 26f;
                float alpha = i < showCount ? 1f : 0f;
                SetTarget(i, x, y, cardW, cardH, rot, isSel ? 100f : i, alpha, animate);
            }
        }
        else if (mode == "carousel")
        {
            float cx = bounds.Left + bounds.Width * 0.5f;
            float cy = bounds.Top + bounds.Height * 0.51f;
            float rx = availW * 0.41f;
            float ry = availH * 0.14f;
            float baseW = MathF.Min(138f, availW * 0.24f);
            float baseH = baseW * 1.18f;

            for (int i = 0; i < n; i++)
            {
                float ang = (i / (float)n) * MathF.Tau + _phase;
                float depth = MathF.Cos(ang); // +1 front, -1 back
                float sinA = MathF.Sin(ang);
                float scale = 0.54f + (depth + 1f) * 0.26f;
                float x = cx + sinA * rx;
                float y = cy + depth * ry - (depth > 0.75f ? 10f : 0f);
                float rot = sinA * 10f * depth;
                float alpha = 0.22f + (depth + 1f) * 0.39f;
                SetTarget(i, x, y, baseW * scale, baseH * scale, rot, (depth + 1f) * 50f, alpha, animate);
            }
        }
        else // 3D Helix
        {
            float cx = bounds.Left + bounds.Width * 0.5f;
            float rx = availW * 0.36f;
            float baseW = MathF.Min(104f, availW * 0.18f);
            float baseH = baseW * 0.88f;
            // Keep the largest (front) card fully inside the stage at both ends of the helix
            float edge = baseH * 1.06f * 0.5f + 12f;
            float topY = bounds.Top + edge;
            float spanY = MathF.Max(120f, bounds.Height - edge * 2f);

            for (int i = 0; i < n; i++)
            {
                float frac = n <= 1 ? 0.5f : i / (float)(n - 1);
                float ang = frac * MathF.Tau * 2.15f + _phase;
                float depth = MathF.Cos(ang);
                float sinA = MathF.Sin(ang);
                float scale = 0.58f + (depth + 1f) * 0.24f;
                float x = cx + sinA * rx;
                float y = topY + frac * spanY;
                float rot = sinA * 4f;
                float alpha = 0.28f + (depth + 1f) * 0.36f;
                SetTarget(i, x, y, baseW * scale, baseH * scale, rot, (depth + 1f) * 50f + frac, alpha, animate);
            }
        }

        SortDrawOrder();

        if (triggerLoop && animate && NeedsAnimation())
        {
            EnsureAnimationLoop();
        }
        else if (!animate)
        {
            InvalidateSurface();
        }
    }

    private void SetTarget(int i, float x, float y, float w, float h, float rot, float z, float alpha, bool animate)
    {
        ref var c = ref _cards[i];
        c.Tx = x;
        c.Ty = y;
        c.Tw = MathF.Max(24f, w);
        c.Th = MathF.Max(20f, h);
        c.TRotDeg = rot;
        c.TZOrder = z;
        c.TAlpha = alpha;
        if (!c.Initialized || !animate)
        {
            c.X = c.Tx;
            c.Y = c.Ty;
            c.W = c.Tw;
            c.H = c.Th;
            c.RotDeg = c.TRotDeg;
            c.ZOrder = c.TZOrder;
            c.Alpha = c.TAlpha;
            c.Vx = c.Vy = c.Vw = c.Vh = c.Vrot = 0f;
            c.Initialized = true;
        }
    }

    private void SortDrawOrder()
    {
        int n = _drawOrder.Length;
        for (int i = 0; i < n; i++) _drawOrder[i] = i;
        Array.Sort(_drawOrder, (a, b) => _cards[a].ZOrder.CompareTo(_cards[b].ZOrder));
    }

    private bool NeedsAnimation()
    {
        if (MathF.Abs(_phaseVel) > 0.02f) return true;
        for (int i = 0; i < _cards.Length; i++)
        {
            ref var c = ref _cards[i];
            if (MathF.Abs(c.X - c.Tx) > 0.35f || MathF.Abs(c.Y - c.Ty) > 0.35f
                || MathF.Abs(c.W - c.Tw) > 0.35f || MathF.Abs(c.H - c.Th) > 0.35f
                || MathF.Abs(c.RotDeg - c.TRotDeg) > 0.15f
                || MathF.Abs(c.Alpha - c.TAlpha) > 0.015f
                || MathF.Abs(c.Vx) > 0.6f || MathF.Abs(c.Vy) > 0.6f)
            {
                return true;
            }
        }
        return false;
    }

    private void EnsureAnimationLoop()
    {
        if (_frameSchedule is not null || !IsMounted) return;
        var clock = Root?.Clock;
        if (clock is null) return;
        _tickAction ??= OnFrameTick;
        _frameSchedule = clock.Schedule(s_frameStep, _tickAction);
    }

    private void StopAnimationLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
    }

    private void OnFrameTick()
    {
        _frameSchedule = null;
        if (!IsMounted) return;

        FrameTickCount++;
        const float dt = 1f / 60f;
        bool moving = false;

        if (!_dragging && MathF.Abs(_phaseVel) > 0.02f)
        {
            _phase += _phaseVel * dt;
            _phaseVel *= MathF.Pow(0.06f, dt);
            if (MathF.Abs(_phaseVel) <= 0.02f) _phaseVel = 0f;
            else moving = true;
            RecomputeTargets(animate: true, triggerLoop: false);
        }

        for (int i = 0; i < _cards.Length; i++)
        {
            ref var c = ref _cards[i];
            // Staggered spring natural frequency so cards ripple outward organically!
            float omega = 13.5f + (i % 6) * 0.7f;
            const float zeta = 0.86f;

            moving |= StepSpring(ref c.X, c.Tx, ref c.Vx, omega, zeta, dt, 0.3f, 0.5f);
            moving |= StepSpring(ref c.Y, c.Ty, ref c.Vy, omega, zeta, dt, 0.3f, 0.5f);
            moving |= StepSpring(ref c.W, c.Tw, ref c.Vw, omega, zeta, dt, 0.3f, 0.5f);
            moving |= StepSpring(ref c.H, c.Th, ref c.Vh, omega, zeta, dt, 0.3f, 0.5f);
            moving |= StepSpring(ref c.RotDeg, c.TRotDeg, ref c.Vrot, omega, zeta, dt, 0.12f, 0.3f);

            c.ZOrder += (c.TZOrder - c.ZOrder) * MathF.Min(1f, dt * 14f);
            float da = c.TAlpha - c.Alpha;
            if (MathF.Abs(da) > 0.012f)
            {
                c.Alpha += da * MathF.Min(1f, dt * 14f);
                moving = true;
            }
            else c.Alpha = c.TAlpha;
        }

        SortDrawOrder();
        InvalidateSurface();
        if (moving) EnsureAnimationLoop();
    }

    private static bool StepSpring(ref float v, float t, ref float vel, float omega, float zeta, float dt, float epsV, float epsVel)
    {
        float d = v - t;
        if (MathF.Abs(d) <= epsV && MathF.Abs(vel) <= epsVel)
        {
            v = t;
            vel = 0f;
            return false;
        }
        float acc = -(omega * omega) * d - (2f * zeta * omega) * vel;
        vel += acc * dt;
        v += vel * dt;
        if (MathF.Abs(v - t) <= epsV && MathF.Abs(vel) <= epsVel)
        {
            v = t;
            vel = 0f;
            return false;
        }
        return true;
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 8f || bounds.Height <= 8f) return;
        _stageBounds = bounds;

        var dc = ctx.DrawingContext;
        var te = ctx.TextEngine;
        var tokens = ArcThemeManager.PeekTokens();
        string mode = NormalizeMode(_mode.Peek());
        string activeId = _activeId.Peek();

        dc.FillRect(bounds, ArcColor.WithOpacity(tokens.SurfaceMuted, 0.45));

        // Subtle orbital guide in Carousel / Helix modes
        if (mode == "carousel")
        {
            float cx = bounds.Left + bounds.Width * 0.5f;
            float cy = bounds.Top + bounds.Height * 0.56f;
            var pb = new PathBuilder();
            pb.AddEllipse(new Rect(cx - bounds.Width * 0.39f, cy - bounds.Height * 0.12f, bounds.Width * 0.78f, bounds.Height * 0.24f));
            dc.StrokePath(pb.ToPath(), ArcColor.WithOpacity(tokens.BorderStrong, 0.35), new Stroke(1f));
        }
        else if (mode == "helix")
        {
            float cx = bounds.Left + bounds.Width * 0.5f;
            dc.DrawLine(new Point(cx, bounds.Top + 20f), new Point(cx, bounds.Bottom - 20f), ArcColor.WithOpacity(tokens.BorderStrong, 0.32), new Stroke(1f));
        }

        for (int k = 0; k < _drawOrder.Length; k++)
        {
            int idx = _drawOrder[k];
            if ((uint)idx >= (uint)_cards.Length || idx >= _lastItems.Count) continue;
            ref var c = ref _cards[idx];
            if (c.Alpha <= 0.03f) continue;

            var item = _lastItems[idx];
            bool isSel = string.Equals(item.Id, activeId, StringComparison.Ordinal);
            bool isHov = idx == _hoveredIndex;
            Color accent = BlockParts.SeriesColor(item.ColorIndex);

            dc.Save();
            float liftY = isHov && !isSel ? -4f : 0f;
            dc.Translate(c.X, c.Y + liftY);
            if (MathF.Abs(c.RotDeg) > 0.05f)
            {
                dc.Transform(Matrix3x2.CreateRotation(c.RotDeg * (MathF.PI / 180f)));
            }

            var rect = new Rect(-c.W * 0.5f, -c.H * 0.5f, c.W, c.H);
            float corner = MathF.Min(11f, MathF.Min(c.W, c.H) * 0.16f);

            // Soft elevation shadow
            var shadowRect = new Rect(rect.Left, rect.Top + 3f, rect.Width, rect.Height);
            dc.FillRoundRect(new RoundRect(shadowRect, corner), Color.FromRgba(0, 0, 0, (byte)(c.Alpha * (isSel ? 36 : 18))));

            // Card surface & border
            dc.FillRoundRect(new RoundRect(rect, corner), ArcColor.WithOpacity(tokens.Surface, c.Alpha * 0.98));
            dc.StrokeRoundRect(
                new RoundRect(rect, corner),
                ArcColor.WithOpacity(isSel ? tokens.Accent : (isHov ? tokens.BorderStrong : tokens.Border), c.Alpha),
                new Stroke(isSel ? 1.8f : 1f));

            bool isListShape = mode == "list" || c.W > c.H * 3.2f;
            if (isListShape)
            {
                // Horizontal List row layout: leading artwork swatch + title/category + metric on right
                float artSize = MathF.Max(18f, c.H - 12f);
                var artRect = new Rect(rect.Left + 6f, rect.Top + 6f, artSize, artSize);
                DrawCardArtwork(dc, artRect, idx, accent, c.Alpha, tokens);

                float tx = artRect.Right + 10f;
                float maxW = MathF.Max(40f, rect.Right - tx - 72f);
                _text.Draw(dc, te, item.Title, new Point(tx, rect.Top + c.H * 0.26f), ArcColor.WithOpacity(tokens.Foreground, c.Alpha), 11f, FontWeight.SemiBold, maxWidth: maxW);
                if (c.H >= 32f)
                {
                    _text.Draw(dc, te, item.Category + " · " + item.Detail, new Point(tx, rect.Top + c.H * 0.57f), ArcColor.WithOpacity(tokens.TextMuted, c.Alpha), 9.5f, FontWeight.Normal, maxWidth: maxW);
                }
                _text.Draw(dc, te, item.Metric, new Point(rect.Right - 10f, rect.Top + c.H * 0.5f), ArcColor.WithOpacity(tokens.Foreground, c.Alpha), 11f, FontWeight.SemiBold, tabular: true, alignX: 1f, alignY: 0.5f);
            }
            else
            {
                // Vertical gallery card layout: procedural cover artwork on top + crisp metadata footer
                float pad = MathF.Max(4f, MathF.Min(7f, c.W * 0.06f));
                float footerH = MathF.Min(34f, c.H * 0.42f);
                float artH = MathF.Max(14f, c.H - footerH - pad * 2f);
                var artRect = new Rect(rect.Left + pad, rect.Top + pad, MathF.Max(12f, c.W - pad * 2f), artH);
                DrawCardArtwork(dc, artRect, idx, accent, c.Alpha, tokens);

                float textTop = artRect.Bottom + 4f;
                float textW = MathF.Max(20f, c.W - pad * 2f);
                float titleSize = Math.Clamp(c.W * 0.095f, 8.5f, 11.5f);
                _text.Draw(dc, te, item.Title, new Point(rect.Left + pad, textTop), ArcColor.WithOpacity(tokens.Foreground, c.Alpha), titleSize, FontWeight.SemiBold, maxWidth: textW);
                if (footerH >= 24f)
                {
                    float subSize = Math.Clamp(c.W * 0.08f, 8f, 10f);
                    _text.Draw(dc, te, item.Category, new Point(rect.Left + pad, textTop + titleSize + 2f), ArcColor.WithOpacity(tokens.TextMuted, c.Alpha), subSize, FontWeight.Normal, maxWidth: textW * 0.58f);
                    _text.Draw(dc, te, item.Metric, new Point(rect.Right - pad, textTop + titleSize + 2f), ArcColor.WithOpacity(accent, c.Alpha), subSize, FontWeight.SemiBold, tabular: true, alignX: 1f);
                }
            }

            dc.Restore();
        }
    }

    private static void DrawCardArtwork(DrawingContext dc, Rect artRect, int idx, Color accent, float alpha, ArcDesignTokens tokens)
    {
        float r = MathF.Min(7f, MathF.Min(artRect.Width, artRect.Height) * 0.18f);
        Color baseTint = Oklch.MixOklab(tokens.SurfaceMuted, accent, 0.24);
        Color deepTint = Oklch.MixOklab(accent, tokens.Foreground, 0.18);
        dc.FillRoundRect(new RoundRect(artRect, r), ArcColor.WithOpacity(baseTint, alpha));

        dc.Save();
        dc.ClipRoundRect(new RoundRect(artRect, r));

        float cx = artRect.Left + artRect.Width * 0.5f;
        float cy = artRect.Top + artRect.Height * 0.5f;
        float minD = MathF.Min(artRect.Width, artRect.Height);

        // Bespoke deterministic vector motif per card (5 distinct visual styles)
        switch (idx % 5)
        {
            case 0: // Concentric orbital rings
                dc.FillCircle(new Point(artRect.Left + artRect.Width * 0.72f, artRect.Top + artRect.Height * 0.34f), minD * 0.44f, ArcColor.WithOpacity(accent, alpha * 0.38));
                ShowpieceCanvasText.StrokeCircle(dc, new Point(cx, cy), minD * 0.32f, ArcColor.WithOpacity(deepTint, alpha * 0.65), 1.3f);
                dc.FillCircle(new Point(artRect.Left + artRect.Width * 0.3f, artRect.Top + artRect.Height * 0.65f), minD * 0.18f, ArcColor.WithOpacity(accent, alpha * 0.75));
                break;
            case 1: // Layered architectural columns
                for (int b = 0; b < 4; b++)
                {
                    float bw = artRect.Width * 0.14f;
                    float bh = artRect.Height * (0.34f + ((idx + b * 3) % 4) * 0.16f);
                    float bx = artRect.Left + artRect.Width * (0.14f + b * 0.2f);
                    dc.FillRoundRect(new RoundRect(new Rect(bx, artRect.Bottom - bh - 4f, bw, bh), 3f), ArcColor.WithOpacity(b == 2 ? accent : deepTint, alpha * (0.32 + b * 0.14)));
                }
                break;
            case 2: // Diagonal light ribbon & sphere
                ShowpieceCanvasText.FillQuad(
                    dc,
                    new Point(artRect.Left - 4f, artRect.Bottom),
                    new Point(artRect.Right * 0.6f + artRect.Left * 0.4f, artRect.Top),
                    new Point(artRect.Right + 4f, artRect.Top),
                    new Point(artRect.Right * 0.4f + artRect.Left * 0.6f, artRect.Bottom),
                    ArcColor.WithOpacity(accent, alpha * 0.28));
                dc.FillCircle(new Point(cx, cy), minD * 0.24f, ArcColor.WithOpacity(accent, alpha * 0.85));
                break;
            case 3: // Minimal grid tiles
                float tw = artRect.Width * 0.24f;
                float th = artRect.Height * 0.30f;
                for (int r0 = 0; r0 < 2; r0++)
                {
                    for (int c0 = 0; c0 < 3; c0++)
                    {
                        var tr = new Rect(artRect.Left + artRect.Width * 0.1f + c0 * (tw + 4f), artRect.Top + artRect.Height * 0.16f + r0 * (th + 4f), tw, th);
                        dc.FillRoundRect(new RoundRect(tr, 3f), ArcColor.WithOpacity((r0 + c0) % 2 == 0 ? accent : deepTint, alpha * 0.38));
                    }
                }
                break;
            default: // Horizon wave silhouette
                var pb = new PathBuilder();
                pb.MoveTo(new Point(artRect.Left, artRect.Bottom));
                pb.LineTo(new Point(artRect.Left, cy + minD * 0.08f));
                pb.CubicTo(
                    new Point(artRect.Left + artRect.Width * 0.33f, artRect.Top + artRect.Height * 0.14f),
                    new Point(artRect.Left + artRect.Width * 0.66f, artRect.Bottom - artRect.Height * 0.12f),
                    new Point(artRect.Right, cy - minD * 0.12f));
                pb.LineTo(new Point(artRect.Right, artRect.Bottom));
                pb.Close();
                dc.FillPath(pb.ToPath(), ArcColor.WithOpacity(accent, alpha * 0.48));
                dc.FillCircle(new Point(artRect.Left + artRect.Width * 0.78f, artRect.Top + artRect.Height * 0.26f), minD * 0.14f, ArcColor.WithOpacity(deepTint, alpha * 0.72));
                break;
        }

        dc.Restore();
    }

    private void InvalidateSurface()
    {
        _paintVersion++;
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private static readonly MorphCardItem[] DefaultItems =
    [
        new("m1", "Checkout Flow", "Commerce", "99.4%", "Stripe & Apple Pay conversion across web and mobile.", 0),
        new("m2", "Realtime Sync", "Core", "38 ms", "Median CRDT delta propagation across 14 edge PoPs.", 1),
        new("m3", "Search Engine", "Discovery", "1.4M/d", "Semantic + lexical queries served with zero timeouts.", 2),
        new("m4", "Billing Ledger", "Finance", "$418K", "Automated metered invoicing with real-time dunning.", 3),
        new("m5", "Webhook Bus", "Developer", "99.98%", "Signed event delivery with exponential backoff queues.", 4),
        new("m6", "AI Copilot", "Assistant", "4.8/5", "Inline workflow suggestions rated by active builders.", 5),
        new("m7", "Audit Trail", "Security", "SOC2 II", "Immutable append-only activity stream with exports.", 0),
        new("m8", "Asset CDN", "Media", "94% hit", "AVIF/WebP image transforms cached at the edge.", 1),
        new("m9", "Design Tokens", "System", "142 vars", "OKLCH semantic palettes synced across light and dark.", 2),
        new("m10", "Spring Physics", "Motion", "120 fps", "Interruptible velocity-preserving UI springs.", 3),
        new("m11", "Edge Auth", "Identity", "12 ms", "Passkey and OIDC verification in 28 regions.", 4),
        new("m12", "Live Presence", "Collab", "8.2K", "Concurrent cursors and selection highlights.", 5),
        new("m13", "Query Studio", "Analytics", "210 ms", "Columnar rollups with instant chart drilldowns.", 0),
        new("m14", "Feature Flags", "Release", "100%", "Deterministic cohort bucketing with instant rollback.", 1),
        new("m15", "Email Flows", "Growth", "44.2%", "Transactional digests and lifecycle onboarding.", 2),
        new("m16", "Mobile Shell", "iOS", "44 px", "Touch-first sheets, haptics and wheel pickers.", 3),
        new("m17", "Vector Icons", "Craft", "1,400+", "Pixel-aligned Lucide stroke paths rendered natively.", 4),
        new("m18", "AOT Compiler", "Runtime", "0 IL2026", "Zero-reflection native binaries with instant cold start.", 5),
        new("m19", "Alert Router", "Ops", "< 4 s", "On-call escalation and incident timeline sync.", 0),
        new("m20", "Docs Search", "Content", "98% CSAT", "Instant command palette and AI markdown endpoints.", 1),
        new("m21", "Rate Limiter", "Edge", "4.2M/s", "Distributed token buckets with burst protection.", 2),
        new("m22", "Usage Meter", "Billing", "Real-time", "Sub-second aggregation for seat and API tiers.", 3),
        new("m23", "Theme Studio", "Brand", "6 presets", "Live accent hue, radius, and surface elevation tuning.", 4),
        new("m24", "Canvas Engine", "Graphics", "Metal/DX", "Retained display lists with GPU scissor fast-paths.", 5),
    ];
}
