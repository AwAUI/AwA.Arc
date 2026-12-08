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

/// <summary>Direction of a <see cref="BlackHole"/> gravitational transition.</summary>
public enum BlackHoleDirection
{
    Swallow,
    Release,
}

/// <summary>Selectable list item that can be swallowed by <see cref="BlackHole"/>.</summary>
public sealed record BlackHoleItem(string Id, string Title, string Subtitle, string Meta);

/// <summary>
/// Gravitational delete transition with a live particle accretion disk: selected items spiral into a collapsing
/// event horizon with gravitational lensing rings and shockwave feedback, and can be released back with Undo.
/// </summary>
public sealed partial class BlackHole : Component
{
    private static readonly IReadOnlyList<BlackHoleItem> DefaultItems =
    [
        new("m1", "Lena Hart", "Draft for the launch notes", "10:05"),
        new("m2", "Owen Price", "Monthly storage summary", "9:47"),
        new("m3", "Priya Nair", "Sync shifted to Friday", "9:02"),
        new("m4", "Tomas Berg", "Receipt 4471 is available", "Yesterday"),
        new("m5", "Mei Tanaka", "Roadmap review outline", "Yesterday"),
    ];

    private readonly State<int> _tick = new(0);
    private readonly State<HashSet<string>> _selectedIds = new(() => new HashSet<string>(StringComparer.Ordinal) { "m2", "m4" });
    private readonly State<HashSet<string>> _removedIds = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<bool> _animating = new(false);
    private readonly State<BlackHoleDirection> _direction = new(BlackHoleDirection.Swallow);
    private IDisposable? _timer;
    private double _ambientPhase;
    private double _transProgress;
    private List<string> _batchIds = new();

    public string Title { get; set; } = "Mailbox";
    public IReadOnlyList<BlackHoleItem>? Items { get; set; }
    public int DurationMs { get; set; } = 850;
    public float HoleRadius { get; set; } = 24f;
    public Action<IReadOnlyList<BlackHoleItem>>? OnSwallowed { get; set; }
    public Action<IReadOnlyList<BlackHoleItem>>? OnRestored { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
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
        _timer?.Dispose();
        _timer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(33), OnTick);
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted) return;

        _ambientPhase += 0.033 * 1.4;
        if (_animating.Peek())
        {
            double dur = Math.Max(0.25, DurationMs / 1000.0);
            _transProgress = Math.Min(1.0, _transProgress + 0.033 / dur);
            if (_transProgress >= 1.0)
            {
                FinishTransition();
            }
        }

        _tick.Value = _tick.Peek() + 1;
        if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full || _animating.Peek())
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
    }

    private void StartSwallow()
    {
        var sel = _selectedIds.Peek();
        if (_animating.Peek() || sel.Count == 0) return;
        _batchIds = new List<string>(sel);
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
        _batchIds = new List<string>(rem);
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
        _ = _tick.Value;
        var tokens = ArcThemeManager.Tokens;
        var all = GetItems();
        var selected = _selectedIds.Value;
        var removed = _removedIds.Value;
        bool running = _animating.Value;
        var dir = _direction.Value;
        float progress = running ? (float)_transProgress : 0f;
        float phase = (float)_ambientPhase;
        float holeR = Math.Clamp(HoleRadius, 14f, 40f);
        int swallowingCount = running ? _batchIds.Count : selected.Count;

        var vortexSurface = new PaintSurface((dc, bounds) =>
            DrawAccretionDisk(dc, bounds, tokens, phase, holeR, running, dir, progress, swallowingCount))
        {
            Width = 360f,
            Height = 128f,
            Style = "width: 100%; height: 128px;",
            Class = "block",
        };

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
                        ? "border-accent/40 bg-accent-subtle/40 opacity-35 scale-95"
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
                ArcSpecialParts.Glyph(ArcIcons.Zap, "size-3.5"),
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
                        new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                        new Div { Class = "flex items-center gap-1.5", Children = [deleteBtn, undoBtn] },
                    ],
                },
                new Div
                {
                    Class = "rounded-panel border border-border-subtle bg-surface-muted/40 overflow-hidden",
                    Children = [vortexSurface],
                },
                new Div { Class = "flex flex-col gap-1.5", Children = rows },
            ],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-black-hole",
            "flex flex-col gap-3 rounded-surface border border-border bg-surface p-4 shadow-resting max-w-md",
            Class,
            Rest);
    }

    private static void DrawAccretionDisk(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        float phase,
        float baseR,
        bool running,
        BlackHoleDirection dir,
        float progress,
        int itemCount)
    {
        float cx = bounds.Center.X;
        float cy = bounds.Center.Y;
        float intensity = running ? MathF.Sin(progress * MathF.PI) : 0.25f;
        float r = baseR * (0.85f + 0.35f * intensity);

        // Gravitational lensing outer rings
        for (int ring = 3; ring >= 1; ring--)
        {
            float rr = r + ring * (12f + intensity * 6f);
            float alpha = (0.08f + intensity * 0.14f) / ring;
            ArcSpecialParts.StrokeCircle(dc, cx, cy, rr, ArcSpecialParts.WithAlpha(tokens.Accent, alpha), new Stroke(1.4f));
        }

        // Spiral accretion particles orbiting into event horizon
        const int particleCount = 26;
        for (int i = 0; i < particleCount; i++)
        {
            float seed = i / (float)particleCount;
            float orbit = ((seed + phase * (0.28f + 0.18f * (i % 3))) % 1f);
            float pull = running
                ? (dir == BlackHoleDirection.Swallow ? 1f - progress * 0.72f : 0.28f + progress * 0.72f)
                : 1f;
            float dist = (r + 6f + (1f - orbit) * 44f) * pull;
            float ang = seed * MathF.PI * 2f + phase * (1.8f + (1f - orbit) * 2.4f);
            float px = cx + MathF.Cos(ang) * dist;
            float py = cy + MathF.Sin(ang) * dist * 0.62f;
            Color pc = (i % 3) == 0 ? tokens.Accent : (i % 3) == 1 ? tokens.Series2 : tokens.Series3;
            ArcSpecialParts.DrawCircle(dc, px, py, 1.8f + (1f - orbit) * 1.8f, ArcSpecialParts.WithAlpha(pc, 0.35f + 0.55f * orbit));
        }

        // Swallowing item shards spiraling inward
        if (running && itemCount > 0)
        {
            int shards = Math.Min(6, itemCount * 2);
            float u = dir == BlackHoleDirection.Swallow ? progress : 1f - progress;
            for (int s = 0; s < shards; s++)
            {
                float a = s * (MathF.PI * 2f / shards) + u * MathF.PI * 3.5f;
                float dist = (1f - u) * MathF.Min(bounds.Width * 0.42f, 110f);
                float sx = cx + MathF.Cos(a) * dist;
                float sy = cy + MathF.Sin(a) * dist * 0.55f;
                float sz = MathF.Max(2f, (1f - u) * 7f);
                ArcSpecialParts.DrawCircle(dc, sx, sy, sz, ArcSpecialParts.WithAlpha(tokens.Danger, 0.85f * (1f - u * 0.5f)));
            }
        }

        // Event horizon core + luminous photon ring
        ArcSpecialParts.DrawCircle(dc, cx, cy, r + 4f, ArcSpecialParts.WithAlpha(tokens.Accent, 0.28f + intensity * 0.3f));
        ArcSpecialParts.DrawCircle(dc, cx, cy, r, tokens.Foreground);
        ArcSpecialParts.StrokeCircle(dc, cx, cy, r + 1.5f, ArcSpecialParts.LerpColor(tokens.Accent, tokens.Series2, intensity), new Stroke(2.2f));

        // Collapse shockwave near end of swallow
        if (running && progress > 0.72f)
        {
            float sw = (progress - 0.72f) / 0.28f;
            float waveR = r + sw * 56f;
            ArcSpecialParts.StrokeCircle(dc, cx, cy, waveR, ArcSpecialParts.WithAlpha(tokens.Accent, (1f - sw) * 0.75f), new Stroke(2.4f * (1f - sw) + 0.5f));
        }
    }
}
