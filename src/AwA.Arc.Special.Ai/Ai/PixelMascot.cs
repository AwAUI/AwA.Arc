using System;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Animation state of <see cref="PixelMascot"/>.</summary>
public enum PixelMascotStatus
{
    Idle = 0,
    Thinking = 1,
    Typing = 2,
    Done = 3,
    Error = 4,
}

/// <summary>
/// Crisp 24x24 pixel-art AI robot mascot rendered on a whole-pixel grid with frame-stepped animations
/// for Idle, Thinking (thought bubble), Typing (sliding keyboard + arm strokes), Done (jump + sparkles),
/// and Error (shake + crossed eyes).
/// </summary>
public sealed partial class PixelMascot : Component
{
    private const int GridSize = 24;

    private static readonly PixelMascotStatus[] s_cycle =
    [
        PixelMascotStatus.Idle,
        PixelMascotStatus.Thinking,
        PixelMascotStatus.Typing,
        PixelMascotStatus.Done,
        PixelMascotStatus.Error,
    ];

    private static readonly string[] s_bubble =
    [
        ".ooooooo.",
        "ossssssso",
        "ossssssso",
        "ossssssso",
        ".ooooooo.",
    ];

    private static readonly string[] s_keyboard =
    [
        ".oooooooooooooo.",
        "oshshshshshshsho",
        "ohshshshshshshso",
        ".oooooooooooooo.",
    ];

    private static readonly (int X, int Y)[][] s_arms =
    [
        [(6, 17), (5, 18), (5, 19), (4, 20), (5, 20)],
        [(6, 17), (5, 18), (5, 19), (6, 20), (7, 20)],
        [(6, 17), (5, 16), (4, 15), (3, 14), (3, 13), (2, 12), (3, 12)],
    ];

    private readonly State<int> _tick = new(0);
    private readonly State<PixelMascotStatus> _showcaseStatus = new(PixelMascotStatus.Idle);

    private IDisposable? _timer;
    private int _frame;
    private int _showcaseIdx;

    /// <summary>Explicit status. Leave null to cycle through all states automatically.</summary>
    public PixelMascotStatus? Status { get; set; }

    /// <summary>Logical pixel size of each sprite pixel (1 to 8; 4 = 96x96px).</summary>
    public int Scale { get; set; } = 4;

    /// <summary>Optional accent override for the antenna light, chest bar, and sparkles.</summary>
    public Color? AccentColor { get; set; }

    /// <summary>Shows a status pill caption beneath the sprite.</summary>
    public bool ShowStatusLabel { get; set; } = true;

    /// <summary>Pauses sprite animation.</summary>
    public bool IsPaused { get; set; }

    /// <summary>Assistant name for accessibility labels.</summary>
    public string AssistantName { get; set; } = "Assistant";

    /// <summary>Invoked when the displayed status changes.</summary>
    public Action<PixelMascotStatus>? OnStatusChanged { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount() => EnsureLoop();

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void EnsureLoop()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;

        void ScheduleNext() => _timer = clock.Schedule(TimeSpan.FromMilliseconds(140), OnTick);

        void OnTick()
        {
            _timer = null;
            if (!IsMounted) return;
            if (!IsPaused && ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Off)
            {
                _frame++;
                if (Status is null && _frame % 18 == 0)
                {
                    _showcaseIdx = (_showcaseIdx + 1) % s_cycle.Length;
                    var next = s_cycle[_showcaseIdx];
                    _showcaseStatus.Value = next;
                    OnStatusChanged?.Invoke(next);
                }
                _tick.Value = _frame;
            }
            ScheduleNext();
        }

        ScheduleNext();
    }

    private static void Set(byte[] g, int x, int y, byte c)
    {
        if ((uint)x < GridSize && (uint)y < GridSize) g[y * GridSize + x] = c;
    }

    private static void Fill(byte[] g, int x, int y, int w, int h, byte c)
    {
        for (int dy = 0; dy < h; dy++)
        {
            for (int dx = 0; dx < w; dx++) Set(g, x + dx, y + dy, c);
        }
    }

    private static void Box(byte[] g, int x, int y, int w, int h)
    {
        Fill(g, x + 1, y, w - 2, 1, 1);
        Fill(g, x + 1, y + h - 1, w - 2, 1, 1);
        Fill(g, x, y + 1, 1, h - 2, 1);
        Fill(g, x + w - 1, y + 1, 1, h - 2, 1);
        Fill(g, x + 1, y + 1, w - 2, h - 2, 2);
    }

    private static void DrawRows(byte[] g, string[] rows, int ox, int oy)
    {
        for (int r = 0; r < rows.Length; r++)
        {
            string row = rows[r];
            for (int c = 0; c < row.Length; c++)
            {
                byte code = row[c] switch
                {
                    'o' => 1,
                    's' => 2,
                    'h' => 3,
                    _ => 0,
                };
                if (code != 0) Set(g, ox + c, oy + r, code);
            }
        }
    }

    private static void ComposeSprite(byte[] g, PixelMascotStatus status, int frame)
    {
        Array.Clear(g);
        int ox = status == PixelMascotStatus.Error ? ((frame % 4) switch { 0 => -1, 2 => 1, _ => 0 }) : 0;
        int oy = status == PixelMascotStatus.Done ? ((frame % 6) < 2 ? -2 : 0) : (status == PixelMascotStatus.Idle && (frame % 8) >= 4 ? -1 : 0);

        // Floor shadow
        int lift = Math.Min(2, Math.Max(0, -oy));
        Fill(g, 7 + lift, 23, 10 - 2 * lift, 1, 7);

        // Feet & neck
        Fill(g, 9 + ox, 22 + oy, 2, 1, 1);
        Fill(g, 13 + ox, 22 + oy, 2, 1, 1);
        Fill(g, 10 + ox, 15 + oy, 4, 1, 1);

        // Body
        Box(g, 7 + ox, 16 + oy, 10, 6);
        Fill(g, 8 + ox, 20 + oy, 8, 1, 3);
        if (status == PixelMascotStatus.Typing)
        {
            Fill(g, 8 + ox, 18 + oy, 8, 1, 3);
            Fill(g, 8 + ox, 18 + oy, (frame % 8) + 1, 1, 6);
        }
        else
        {
            Fill(g, 11 + ox, 18 + oy, 2, 1, status == PixelMascotStatus.Error ? (byte)8 : (byte)6);
        }

        // Antenna
        Fill(g, 11 + ox, 4 + oy, 2, 1, 1);
        bool lightOn = status != PixelMascotStatus.Idle || (frame % 6) < 4;
        byte antColor = !lightOn ? (byte)3 : (status == PixelMascotStatus.Error ? (byte)8 : (byte)6);
        Fill(g, 11 + ox, 2 + oy, 2, 2, antColor);

        // Head & screen
        Box(g, 5 + ox, 5 + oy, 14, 10);
        Fill(g, 6 + ox, 13 + oy, 12, 1, 3);
        Fill(g, 4 + ox, 9 + oy, 1, 2, 1);
        Fill(g, 19 + ox, 9 + oy, 1, 2, 1);
        Fill(g, 7 + ox, 7 + oy, 10, 6, 4);
        Set(g, 7 + ox, 7 + oy, 2);
        Set(g, 16 + ox, 7 + oy, 2);
        Set(g, 7 + ox, 12 + oy, 2);
        Set(g, 16 + ox, 12 + oy, 2);

        // Eyes
        if (status == PixelMascotStatus.Done)
        {
            Set(g, 9 + ox, 9 + oy, 5);
            Set(g, 8 + ox, 10 + oy, 5);
            Set(g, 10 + ox, 10 + oy, 5);
            Set(g, 14 + ox, 9 + oy, 5);
            Set(g, 13 + ox, 10 + oy, 5);
            Set(g, 15 + ox, 10 + oy, 5);
        }
        else if (status == PixelMascotStatus.Error)
        {
            for (int e = 0; e < 2; e++)
            {
                int ex = (e == 0 ? 8 : 13) + ox;
                Set(g, ex, 8 + oy, 8);
                Set(g, ex + 2, 8 + oy, 8);
                Set(g, ex + 1, 9 + oy, 8);
                Set(g, ex, 10 + oy, 8);
                Set(g, ex + 2, 10 + oy, 8);
            }
        }
        else
        {
            bool blink = status == PixelMascotStatus.Idle && (frame % 14 == 13);
            int gaze = status == PixelMascotStatus.Thinking ? 1 : (status == PixelMascotStatus.Idle && (frame % 12) >= 6 ? -1 : 0);
            int ey = status == PixelMascotStatus.Typing ? 10 : 9;
            if (blink)
            {
                Fill(g, 9 + gaze + ox, ey + 1 + oy, 2, 1, 5);
                Fill(g, 13 + gaze + ox, ey + 1 + oy, 2, 1, 5);
            }
            else
            {
                Fill(g, 9 + gaze + ox, ey + oy, 2, 2, 5);
                Fill(g, 13 + gaze + ox, ey + oy, 2, 2, 5);
            }
        }

        // Thought bubble
        if (status == PixelMascotStatus.Thinking)
        {
            Set(g, 20 + ox, 6 + oy, 1);
            DrawRows(g, s_bubble, 15 + ox, 0 + oy);
            int dots = (frame % 4);
            for (int i = 0; i < 3; i++)
            {
                Set(g, 17 + 2 * i + ox, 2 + oy, i < dots ? (byte)6 : (byte)3);
            }
        }

        // Keyboard
        if (status == PixelMascotStatus.Typing)
        {
            DrawRows(g, s_keyboard, 4, 19);
        }

        // Arms
        int armIdx = status switch
        {
            PixelMascotStatus.Typing => 1,
            PixelMascotStatus.Done => 2,
            _ => 0,
        };
        bool tapLeft = status == PixelMascotStatus.Typing && (frame % 2 == 0);
        bool tapRight = status == PixelMascotStatus.Typing && (frame % 2 == 1);
        var armPts = s_arms[armIdx];
        for (int i = 0; i < armPts.Length; i++)
        {
            var (ax, ay) = armPts[i];
            int ly = ay + (tapLeft && i >= armPts.Length - 2 ? 1 : 0);
            int ry = ay + (tapRight && i >= armPts.Length - 2 ? 1 : 0);
            Set(g, ax + ox, ly + oy, 1);
            Set(g, (GridSize - 1 - ax) + ox, ry + oy, 1);
        }

        // Done sparkles
        if (status == PixelMascotStatus.Done)
        {
            bool big = (frame % 4) < 2;
            DrawSparkle(g, 3, 3, big);
            DrawSparkle(g, 20, 2, !big);
        }
    }

    private static void DrawSparkle(byte[] g, int cx, int cy, bool big)
    {
        Set(g, cx, cy, 6);
        if (big)
        {
            Set(g, cx - 1, cy, 6);
            Set(g, cx + 1, cy, 6);
            Set(g, cx, cy - 1, 6);
            Set(g, cx, cy + 1, 6);
        }
    }

    protected override Node Build()
    {
        EnsureLoop();
        var tokens = ArcThemeManager.Tokens;
        int frame = _tick.Value;
        var status = Status ?? _showcaseStatus.Value;
        int scale = Math.Clamp(Scale, 1, 8);
        float pxSize = GridSize * scale;

        byte[] grid = new byte[GridSize * GridSize];
        ComposeSprite(grid, status, frame);

        Color accent = AccentColor ?? tokens.Accent;
        Color[] palette =
        [
            default,
            tokens.Foreground,
            tokens.SurfaceRaised,
            tokens.BorderStrong,
            tokens.IsDark ? tokens.Background : tokens.Foreground,
            tokens.IsDark ? tokens.Foreground : tokens.Surface,
            accent,
            ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0.18f),
            tokens.Danger,
        ];

        var canvas = new PaintSurface((dc, rect) =>
        {
            float cell = MathF.Floor(MathF.Min(rect.Width, rect.Height) / GridSize);
            if (cell < 1f) cell = 1f;
            float ox = MathF.Floor((rect.Width - cell * GridSize) * 0.5f);
            float oy = MathF.Floor((rect.Height - cell * GridSize) * 0.5f);

            for (int y = 0; y < GridSize; y++)
            {
                for (int x = 0; x < GridSize; x++)
                {
                    byte code = grid[y * GridSize + x];
                    if (code == 0 || code >= palette.Length) continue;
                    dc.FillRect(new Rect(ox + x * cell, oy + y * cell, cell, cell), palette[code]);
                }
            }
        })
        {
            Width = pxSize,
            Height = pxSize,
            Class = "cursor-pointer",
            OnClick = _ =>
            {
                if (Status is null)
                {
                    _showcaseIdx = (_showcaseIdx + 1) % s_cycle.Length;
                    var next = s_cycle[_showcaseIdx];
                    _showcaseStatus.Value = next;
                    OnStatusChanged?.Invoke(next);
                }
            },
        };
        canvas.Attributes["data-slot"] = "arc-pixel-mascot-canvas";
        canvas.Attributes["aria-label"] = FormattableString.Invariant($"{AssistantName} pixel mascot is {status}");

        var children = new NodeList { canvas };
        if (ShowStatusLabel)
        {
            var badge = new Span
            {
                Class = "rounded-pill border border-border-subtle bg-surface-muted px-2.5 py-0.5 font-mono text-[11px] font-medium text-secondary",
                Children = [new UIText(status.ToString())],
            };
            badge.Attributes["data-slot"] = "arc-pixel-mascot-label";
            children.Add(badge);
        }

        var root = new Div { Children = children };
        return ArcSpecialAiParts.Style(
            root,
            "arc-pixel-mascot",
            "inline-flex flex-col items-center gap-2 select-none",
            Class,
            Rest);
    }
}
