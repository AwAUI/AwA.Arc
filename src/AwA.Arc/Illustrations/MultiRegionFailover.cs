using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Health state of a region in <see cref="MultiRegionFailover"/>.</summary>
public enum RegionHealth
{
    Healthy,
    Down,
    Recovering,
}

/// <summary>
/// Animated multi-region architecture diagram showing a global load balancer routing traffic
/// across primary and standby regions, with interactive region failure &amp; automatic database promotion.
/// </summary>
public sealed partial class MultiRegionFailover : Illustration
{
    public static readonly IReadOnlyList<string> DefaultRegions = ["us-east-1", "eu-west-1", "ap-southeast-1"];

    private readonly State<int> _failedRegion = new(-1);

    /// <summary>Region names (2 or 3; defaults to us-east-1, eu-west-1, ap-southeast-1).</summary>
    public IReadOnlyList<string>? Regions { get; set; }

    /// <summary>Automatically cycles through steady -> failover -> recovery when true (default true).</summary>
    public bool IsAutomatic { get; set; } = true;

    /// <summary>Invoked when the active primary region index changes.</summary>
    public Action<string>? PrimaryRegionChanged { get; set; }

    protected override string SlotName => "arc-illustration-failover";

    protected override string EffectiveTitle => Title ?? "Multi-region failover";

    private IReadOnlyList<string> ActiveRegions => Regions is { Count: >= 2 } ? Regions : DefaultRegions;

    private int ResolveFailedIndex(float phase)
    {
        if (_failedRegion.Value >= 0) return _failedRegion.Value;
        if (IsAutomatic && phase is >= 0.35f and < 0.78f) return 0;
        return -1;
    }

    private int ResolvePrimaryIndex(int failedIdx, int count)
    {
        if (failedIdx != 0) return 0;
        return count > 1 ? 1 : 0;
    }

    protected override string? EffectiveBadge
    {
        get
        {
            if (!string.IsNullOrEmpty(Badge)) return Badge;
            var regions = ActiveRegions;
            int failed = ResolveFailedIndex(CurrentPhase);
            int primary = ResolvePrimaryIndex(failed, regions.Count);
            return "Primary: " + regions[primary];
        }
    }

    protected override Node? BuildHeaderExtra()
    {
        var regions = ActiveRegions;
        int failed = _failedRegion.Value;
        bool primaryDown = failed == 0;
        var btn = new UIButton(primaryDown ? "Recover " + regions[0] : "Fail " + regions[0])
        {
            Class = ArcParts.Cn(
                "inline-flex h-7 items-center rounded-pill border px-2.5 text-[11px] font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                primaryDown
                    ? "border-success bg-success-subtle text-success"
                    : "border-danger/40 bg-danger-subtle text-danger"),
            OnClick = _ =>
            {
                int nextFailed = primaryDown ? -1 : 0;
                _failedRegion.Value = nextFailed;
                int primary = ResolvePrimaryIndex(nextFailed, regions.Count);
                PrimaryRegionChanged?.Invoke(regions[primary]);
            },
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-failover-simulate";
        return btn;
    }

    protected override string? EffectiveCaption(float phase)
    {
        if (!string.IsNullOrEmpty(Caption)) return Caption;
        var regions = ActiveRegions;
        int failed = ResolveFailedIndex(phase);
        int primary = ResolvePrimaryIndex(failed, regions.Count);
        if (failed >= 0)
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "{0} failed health checks — traffic shifted and database promoted to {1}.",
                regions[failed],
                regions[primary]);
        }
        return string.Format(
            CultureInfo.InvariantCulture,
            "Global load balancer serves traffic from {0} with live replication to standby regions.",
            regions[primary]);
    }

    protected override Node? BuildStageOverlay(float phase)
    {
        var regions = ActiveRegions;
        int count = Math.Min(3, regions.Count);
        int failed = ResolveFailedIndex(phase);
        int primary = ResolvePrimaryIndex(failed, count);

        var pills = new NodeList(count);
        for (int i = 0; i < count; i++)
        {
            bool isDown = i == failed;
            bool isPrimary = i == primary;
            string status = isDown ? "DOWN" : isPrimary ? "PRIMARY" : "REPLICA";
            string tone = isDown
                ? "bg-danger-subtle text-danger"
                : isPrimary
                    ? "bg-success-subtle text-success"
                    : "bg-surface-muted text-secondary";
            pills.Add(new Div
            {
                Class = ArcParts.Cn("inline-flex items-center gap-1.5 rounded-pill px-2 py-0.5 text-[10px] font-semibold", tone),
                Children = [new UIText(regions[i] + " · " + status)],
            });
        }

        return new Div
        {
            Class = "pointer-events-none absolute inset-x-0 bottom-2 flex items-center justify-center gap-2 px-3",
            Children = pills,
        };
    }

    protected override void PaintScene(DrawingContext dc, Rect bounds, float phase, IllustrationPalette p)
    {
        PaintBackgroundGrid(dc, bounds, p);

        var regions = ActiveRegions;
        int count = Math.Min(3, regions.Count);
        int failed = ResolveFailedIndex(phase);
        int primary = ResolvePrimaryIndex(failed, count);

        float lbX = bounds.X + bounds.Width * 0.22f;
        float lbY = bounds.Y + bounds.Height * 0.44f;
        float regX = bounds.X + bounds.Width * 0.72f;
        float spanY = MathF.Min(126f, bounds.Height * 0.64f);

        // Users -> Load balancer
        float userX = bounds.X + bounds.Width * 0.08f;
        PaintConnector(dc, new Point(userX + 16f, lbY), new Point(lbX - 28f, lbY), p.Accent, 2f);
        dc.FillCircle(new Point(userX, lbY), 14f, p.AccentSubtle);
        dc.FillCircle(new Point(userX, lbY), 5f, p.Accent);

        // Load balancer box
        PaintNodeBox(dc, new Rect(lbX - 28f, lbY - 22f, 56f, 44f), p.Surface, p.BorderStrong, highlighted: true, p.Accent);

        for (int i = 0; i < count; i++)
        {
            float ry = count == 1
                ? lbY
                : lbY - spanY * 0.5f + spanY * ((float)i / (count - 1));
            bool isDown = i == failed;
            bool isPrimary = i == primary;

            var start = new Point(lbX + 28f, lbY);
            var end = new Point(regX - 44f, ry);

            Color lineCol = isDown ? p.DangerSubtle : (isPrimary ? p.Success : p.Border);
            PaintConnector(dc, start, end, lineCol, isPrimary ? 2.2f : 1.25f);

            if (isPrimary)
            {
                for (int k = 0; k < 2; k++)
                {
                    float t = (phase * 2.4f + k * 0.5f) % 1f;
                    dc.FillCircle(new Point(Lerp(start.X, end.X, t), Lerp(start.Y, end.Y, t)), 4f, p.Success);
                }
            }

            Color statusColor = isDown ? p.Danger : isPrimary ? p.Success : p.Series2;
            PaintNodeBox(dc, new Rect(regX - 44f, ry - 16f, 88f, 32f), p.Surface, p.BorderStrong, highlighted: isPrimary || isDown, statusColor);
            dc.FillCircle(new Point(regX - 28f, ry), 4.5f, statusColor);
            dc.FillRoundRect(new RoundRect(new Rect(regX - 14f, ry - 6f, 46f, 4f), 2f), p.BorderStrong);
            dc.FillRoundRect(new RoundRect(new Rect(regX - 14f, ry + 2f, 32f, 4f), 2f), p.Border);
        }
    }
}
