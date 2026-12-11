using System;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// The status mark at the start of the status line of <see cref="BuildingBlocks"/>, ported 1:1 from official
/// <c>TKCode.Arc.BuildingBlocksMark</c>: a dashed square while idle, four small rounded blocks while building
/// (with full motion a light runs clockwise round them, 300 ms a block; otherwise they fill one per phase),
/// and a fading check mark on Ready, painted with zero per-frame heap allocations.
/// </summary>
internal sealed class BuildingBlocksMark
{
    /// <summary>Seconds the light spends on each of the four blocks.</summary>
    public const double BeatSeconds = 0.3;

    /// <summary>The opacity of a block the light is not on.</summary>
    public const double RestOpacity = 0.28;

    private static readonly Stroke s_checkStroke = new(2.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_dashStroke = new(1f, dashes: [2f, 2f]);
    private static readonly VectorPath s_checkPath = BuildCheckPath();

    private BuildingBlocksPhase _phase = BuildingBlocksPhase.Idle;
    private BuildingBlocksTween _check;
    private double _now;
    private double _beat;
    private bool _animated;

    public BuildingBlocksMark()
    {
        _check.Jump(0);
    }

    /// <summary>The phase drawn.</summary>
    public BuildingBlocksPhase Phase => _phase;

    /// <summary>The light runs round the blocks (building, full motion).</summary>
    public bool IsLightRunning => _animated && IsBuilding(_phase);

    /// <summary>The check's appearance is still fading in.</summary>
    public bool IsMoving => _check.IsMoving(_now);

    private static bool IsBuilding(BuildingBlocksPhase phase) =>
        phase is BuildingBlocksPhase.Layout or BuildingBlocksPhase.Components or BuildingBlocksPhase.Styling;

    /// <summary>Shows <paramref name="phase"/>; <paramref name="level"/> decides whether the light runs and the check fades.</summary>
    public bool Show(BuildingBlocksPhase phase, ArcMotionLevel level)
    {
        bool animated = level == ArcMotionLevel.Full;
        bool animatedChanged = animated != _animated;
        _animated = animated;
        if (phase == _phase)
        {
            if (level == ArcMotionLevel.Off && _check.IsMoving(_now))
            {
                _check.Jump(_check.Target);
                return true;
            }
            return animatedChanged;
        }
        _phase = phase;
        if (phase == BuildingBlocksPhase.Ready)
        {
            _check.Jump(0);
            _check.To(1, _now, level == ArcMotionLevel.Off ? 0 : ArcMotionPresets.Fast.TotalSeconds, 0, BuildingBlocksEaseKind.Enter);
        }
        else
        {
            _check.Jump(0);
        }
        return true;
    }

    /// <summary>Lands the check fade immediately (initial Idle/Done open or motion turned Off).</summary>
    public void Settle()
    {
        _check.Jump(_check.Target);
    }

    /// <summary>Moves the light and check fade on; returns true when the mark needs a repaint.</summary>
    public bool Advance(double seconds)
    {
        if (seconds <= 0)
        {
            return false;
        }
        bool redraw = IsLightRunning || IsMoving;
        _now += seconds;
        if (IsLightRunning)
        {
            _beat = (_beat + seconds) % (4.0 * BeatSeconds);
        }
        return redraw;
    }

    /// <summary>The opacity block <paramref name="index"/> (clockwise from the top left: 0 TL, 1 TR, 2 BR, 3 BL) is drawn with.</summary>
    public double BlockOpacity(int index)
    {
        if (!IsLightRunning)
        {
            int filled = _phase switch
            {
                BuildingBlocksPhase.Layout => 0,
                BuildingBlocksPhase.Components => 1,
                _ => 2,
            };
            return index <= filled ? 1.0 : RestOpacity;
        }
        double light = _beat / BeatSeconds;
        double distance = Math.Abs(light - index);
        distance = Math.Min(distance, 4.0 - distance);
        return RestOpacity + (1.0 - RestOpacity) * Math.Max(0.0, 1.0 - distance);
    }

    /// <summary>Paints the 16×16 status mark centered in <paramref name="bounds"/> with zero heap allocations.</summary>
    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, BuildingBlocksTone tone, Color? explicitTint)
    {
        float size = MathF.Min(bounds.Width, bounds.Height);
        if (size <= 0f)
        {
            return;
        }

        Color tint = BuildingBlocksPalette.Tint(explicitTint, tone, tokens.Accent, tokens.Foreground);
        Color muted = tokens.TextMuted;
        var box = new Rect(bounds.X + (bounds.Width - size) * 0.5f, bounds.Y + (bounds.Height - size) * 0.5f, size, size);

        switch (_phase)
        {
            case BuildingBlocksPhase.Idle:
            {
                float inset = size * 0.125f + 0.5f;
                var inner = new Rect(box.X + inset, box.Y + inset, MathF.Max(0f, size - 2f * inset), MathF.Max(0f, size - 2f * inset));
                var rr = new RoundRect(inner, size * 0.18f);
                dc.StrokeRoundRect(in rr, muted, s_dashStroke);
                break;
            }
            case BuildingBlocksPhase.Ready:
            {
                double alpha = _check.Value(_now);
                if (alpha <= 0.001)
                {
                    break;
                }
                float scale = size / 24f;
                Color checkColor = alpha >= 0.999 ? tint : Oklch.WithAlpha(tint, tint.A * alpha);
                dc.Save();
                Matrix3x2 mat = Matrix3x2.CreateScale(scale, scale) * Matrix3x2.CreateTranslation(box.X, box.Y);
                dc.Transform(in mat);
                dc.StrokePath(s_checkPath, checkColor, s_checkStroke);
                dc.Restore();
                break;
            }
            default:
            {
                float gap = size * 0.125f;
                float inset = size * 0.0625f;
                float cell = (size - 2f * inset - gap) * 0.5f;
                float r = cell * 0.28f;
                for (int k = 0; k < 4; k++)
                {
                    // Clockwise from the top left: 0 TL, 1 TR, 2 BR, 3 BL.
                    int col = k is 1 or 2 ? 1 : 0;
                    int row = k >= 2 ? 1 : 0;
                    var rect = new Rect(box.X + inset + col * (cell + gap), box.Y + inset + row * (cell + gap), cell, cell);
                    var rr = new RoundRect(rect, r);
                    double op = BlockOpacity(k);
                    dc.FillRoundRect(in rr, Oklch.WithAlpha(tint, tint.A * op));
                }
                break;
            }
        }
    }

    private static VectorPath BuildCheckPath()
    {
        // Exact Lucide Check icon (24x24 viewBox): M20 6 L9 17 L4 12
        var pb = new PathBuilder();
        pb.MoveTo(20f, 6f);
        pb.LineTo(9f, 17f);
        pb.LineTo(4f, 12f);
        return pb.ToPath();
    }
}
