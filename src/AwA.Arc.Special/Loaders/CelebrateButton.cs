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

/// <summary>Lifecycle state of <see cref="CelebrateButton"/>.</summary>
public enum CelebrateButtonStatus
{
    Idle,
    Pending,
    Success,
    Error,
}

/// <summary>
/// Tactile celebratory action button: transitions through Pending spinner into Success with a spring kick and a
/// physics-simulated multi-color confetti particle burst rendered on a vector overlay.
/// </summary>
public sealed partial class CelebrateButton : Component
{
    private struct ConfettiPiece
    {
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public float Size;
        public float Life;
        public int ColorIdx;
        public bool IsCircle;
    }

    private readonly State<int> _tick = new(0);
    private readonly State<CelebrateButtonStatus> _status = new(CelebrateButtonStatus.Idle);
    private IDisposable? _timer;
    private ConfettiPiece[] _pieces = Array.Empty<ConfettiPiece>();
    private double _stateElapsed;
    private double _kickScale = 1.0;
    private double _kickVel;
    private CelebrateButtonStatus? _lastControlled;

    public string Label { get; set; } = "Publish release";
    public string PendingLabel { get; set; } = "Publishing...";
    public string SuccessLabel { get; set; } = "Published!";
    public string ErrorLabel { get; set; } = "Failed";
    public CelebrateButtonStatus? Status { get; set; }
    public int ParticleCount { get; set; } = 28;
    public int ResetAfterMs { get; set; } = 2200;
    public IReadOnlyList<Color>? ConfettiColors { get; set; }
    public Action? OnTrigger { get; set; }
    public Action<CelebrateButtonStatus>? OnStatusChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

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

    private void SetStatus(CelebrateButtonStatus next)
    {
        if (_status.Peek() == next) return;
        _status.Value = next;
        _stateElapsed = 0.0;
        OnStatusChanged?.Invoke(next);
    }

    private void SpawnBurst()
    {
        int count = Math.Clamp(ParticleCount, 8, 60);
        _pieces = new ConfettiPiece[count];
        for (int i = 0; i < count; i++)
        {
            // Deterministic fan angles with natural variation
            double hash = Math.Sin(i * 12.9898 + 78.233) * 43758.5453;
            double frac = hash - Math.Floor(hash);
            double ang = -Math.PI + (i / (double)count) * Math.PI * 2.0 + (frac - 0.5) * 0.4;
            float speed = (float)(75.0 + frac * 115.0);
            _pieces[i] = new ConfettiPiece
            {
                X = 0f,
                Y = 0f,
                Vx = MathF.Cos((float)ang) * speed,
                Vy = MathF.Sin((float)ang) * speed - 48f,
                Size = 3.2f + (float)(frac * 3.0),
                Life = 1.0f,
                ColorIdx = i % 6,
                IsCircle = (i % 3) == 0,
            };
        }
        _kickScale = 1.08;
        _kickVel = 0.8;
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted) return;

        bool active = ArcSpecialParts.StepSpring(ref _kickScale, ref _kickVel, 1.0, 0.025, ArcMotionPresets.Snappy);
        bool anyAlive = false;
        for (int i = 0; i < _pieces.Length; i++)
        {
            if (_pieces[i].Life <= 0f) continue;
            _pieces[i].X += _pieces[i].Vx * 0.025f;
            _pieces[i].Y += _pieces[i].Vy * 0.025f;
            _pieces[i].Vx *= 0.95f;
            _pieces[i].Vy = _pieces[i].Vy * 0.96f + 220f * 0.025f;
            _pieces[i].Life -= 0.025f * 0.85f;
            if (_pieces[i].Life > 0f) anyAlive = true;
        }
        active |= anyAlive;

        if (!Status.HasValue)
        {
            var cur = _status.Peek();
            if (cur == CelebrateButtonStatus.Pending)
            {
                _stateElapsed += 0.025;
                active = true;
                if (_stateElapsed >= 0.65)
                {
                    SetStatus(CelebrateButtonStatus.Success);
                    SpawnBurst();
                }
            }
            else if (cur is CelebrateButtonStatus.Success or CelebrateButtonStatus.Error)
            {
                _stateElapsed += 0.025;
                active = true;
                double resetSec = Math.Max(0.6, ResetAfterMs / 1000.0);
                if (_stateElapsed >= resetSec)
                {
                    SetStatus(CelebrateButtonStatus.Idle);
                }
            }
        }

        _tick.Value = _tick.Peek() + 1;
        if (active) ScheduleTick();
    }

    private void HandleClick()
    {
        if (Status.HasValue)
        {
            OnTrigger?.Invoke();
            return;
        }
        if (_status.Peek() == CelebrateButtonStatus.Pending) return;
        OnTrigger?.Invoke();
        SetStatus(CelebrateButtonStatus.Pending);
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            SetStatus(CelebrateButtonStatus.Success);
            return;
        }
        ScheduleTick();
    }

    protected override Node Build()
    {
        _ = _tick.Value;
        var tokens = ArcThemeManager.Tokens;
        var effectiveStatus = Status ?? _status.Value;

        UseEffect(() =>
        {
            if (Status is { } ctrl && _lastControlled != ctrl)
            {
                _lastControlled = ctrl;
                if (ctrl == CelebrateButtonStatus.Success && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
                {
                    SpawnBurst();
                    ScheduleTick();
                }
            }
            return null;
        }, Status);

        string text = effectiveStatus switch
        {
            CelebrateButtonStatus.Pending => PendingLabel,
            CelebrateButtonStatus.Success => SuccessLabel,
            CelebrateButtonStatus.Error => ErrorLabel,
            _ => Label,
        };
        var icon = effectiveStatus switch
        {
            CelebrateButtonStatus.Pending => ArcIcons.LoaderCircle,
            CelebrateButtonStatus.Success => ArcIcons.Check,
            CelebrateButtonStatus.Error => ArcIcons.CircleX,
            _ => ArcIcons.Trophy,
        };
        string btnTone = effectiveStatus switch
        {
            CelebrateButtonStatus.Success => "border-success bg-success text-accent-foreground",
            CelebrateButtonStatus.Error => "border-danger bg-danger text-accent-foreground",
            _ => "border-foreground bg-foreground text-background hover:opacity-90",
        };

        var palette = ConfettiColors;
        var pieces = _pieces;
        var burstSurface = new PaintSurface((dc, bounds) => DrawConfetti(dc, bounds, tokens, palette, pieces))
        {
            Width = 260f,
            Height = 140f,
            Style = "width: 260px; height: 140px;",
            Class = "pointer-events-none absolute left-1/2 top-1/2 -translate-x-1/2 -translate-y-1/2",
        };

        var button = new UIButton
        {
            Disabled = effectiveStatus == CelebrateButtonStatus.Pending,
            Style = FormattableString.Invariant($"transform: scale({_kickScale:0.###});"),
            Class = ArcSpecialParts.Cn(
                "relative z-10 inline-flex items-center justify-center gap-2 rounded-pill border px-5 py-2.5 text-sm font-semibold shadow-raised cursor-pointer transition-colors disabled:opacity-75",
                btnTone),
            OnClick = _ => HandleClick(),
            Children =
            [
                ArcSpecialParts.Glyph(icon, ArcSpecialParts.Cn("size-4", effectiveStatus == CelebrateButtonStatus.Pending ? "arc-special-pulse" : null)),
                new UIText(text),
            ],
        };
        button.Attributes["type"] = "button";
        button.Attributes["data-slot"] = "arc-celebrate-button-trigger";
        button.Attributes["data-status"] = effectiveStatus switch
        {
            CelebrateButtonStatus.Pending => "pending",
            CelebrateButtonStatus.Success => "success",
            CelebrateButtonStatus.Error => "error",
            _ => "idle",
        };

        var root = new Div
        {
            Children = [burstSurface, button],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-celebrate-button",
            "relative inline-flex items-center justify-center p-8",
            Class,
            Rest);
    }

    private static void DrawConfetti(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        IReadOnlyList<Color>? customPalette,
        ConfettiPiece[] pieces)
    {
        if (pieces.Length == 0) return;
        float cx = bounds.Center.X;
        float cy = bounds.Center.Y;
        for (int i = 0; i < pieces.Length; i++)
        {
            var p = pieces[i];
            if (p.Life <= 0.02f) continue;
            Color baseCol = customPalette is { Count: > 0 }
                ? customPalette[p.ColorIdx % customPalette.Count]
                : ArcSpecialParts.SeriesColor(tokens, p.ColorIdx);
            Color c = ArcSpecialParts.WithAlpha(baseCol, Math.Clamp(p.Life, 0f, 1f));
            float px = cx + p.X;
            float py = cy + p.Y;
            if (p.IsCircle)
            {
                ArcSpecialParts.DrawCircle(dc, px, py, p.Size * 0.55f, c);
            }
            else
            {
                var r = new Rect(px - p.Size * 0.7f, py - p.Size * 0.45f, p.Size * 1.4f, p.Size * 0.9f);
                dc.FillRoundRect(new RoundRect(r, 1.5f), c);
            }
        }
    }
}
