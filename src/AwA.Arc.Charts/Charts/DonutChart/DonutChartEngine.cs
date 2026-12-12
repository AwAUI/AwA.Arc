using System;
using System.Collections.Generic;
using System.Text;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// Retained simulation and state engine for <see cref="DonutChart"/> and <see cref="DonutChartLegend"/>.
/// Owns grouped slices, stable palette ordering, segment angle/lift/dim springs, cached sector geometry,
/// rolling-drum center readout, and legend row animations with pre-allocated scratch buffers so frames
/// allocate nothing and trigger zero DOM rebuilds.
/// </summary>
internal sealed class DonutChartEngine
{
    internal sealed class SegmentState
    {
        public DonutChartMath.ScalarSpring Start = new(0.0);
        public DonutChartMath.ScalarSpring End = new(0.0);
        public DonutChartMath.ScalarSpring Lift = new(0.0);
        public DonutChartMath.ScalarTween Dim = new(0.0);
        public bool IsLeaving;

        // Cached VectorPath rebuilt only when quantized geometry key changes
        public VectorPath? CachedPath;
        public (double Start, double End, double Lift, double Outer, double Inner, double Corner) GeometryKey;

        public bool IsAnimating => Start.IsAnimating || End.IsAnimating || Lift.IsAnimating || Dim.IsAnimating;
    }

    internal sealed class LegendRowState
    {
        public required DonutChartSlice Slice;
        public DonutChartMath.ScalarSpring Value = new(0.0);
        public DonutChartMath.ScalarSpring Share = new(0.0);
        public DonutChartMath.ScalarSpring Presence = new(1.0);
        public DonutChartMath.ScalarTween Hover = new(0.0);
        public DonutChartMath.ScalarTween Hidden = new(0.0);
        public DonutChartMath.ScalarTween Press = new(1.0);
        public bool IsLeaving;
        public bool IsPressed;
        public Rect Bounds;

        // Per-row dynamic text layout caches (replaced when formatted text changes so shared cache never bloats)
        public string ValueText = string.Empty;
        public double ValueShown = double.NaN;
        public TextLayout? ValueLayout;
        public string ShareText = string.Empty;
        public double ShareShown = double.NaN;
        public TextLayout? ShareLayout;
        public TextEngine? CachedEngine;
        public float CachedFontSize;

        public bool IsAnimating => Value.IsAnimating
            || Share.IsAnimating
            || Presence.IsAnimating
            || Hover.IsAnimating
            || Hidden.IsAnimating
            || Press.IsAnimating;
    }

    private readonly List<DonutChartSlice> _slices = new(8);
    private readonly List<DonutChartSlice> _drawn = new(10);
    private readonly Dictionary<string, SegmentState> _segments = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (double Start, double End)> _targets = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _paletteOrder = new(StringComparer.Ordinal);
    private readonly HashSet<string> _hiddenSet = new(StringComparer.Ordinal);
    private readonly List<string> _hiddenList = new(8);
    private readonly List<LegendRowState> _legendRows = new(10);

    // Pre-allocated scratch buffers reused on every SyncData / Step (zero steady-state GC pressure)
    private readonly List<DonutChartSlice> _scratchParts = new(16);
    private readonly List<DonutChartSlice> _scratchRanked = new(16);
    private readonly HashSet<string> _scratchKeep = new(StringComparer.Ordinal);
    private readonly List<DonutChartSlice> _scratchRest = new(16);
    private readonly List<DonutChartSlice> _scratchNextDrawn = new(10);
    private readonly Dictionary<string, int> _scratchLabelCounts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, LegendRowState> _scratchExistingRows = new(StringComparer.Ordinal);
    private readonly List<LegendRowState> _scratchNextRows = new(10);
    private readonly List<string> _scratchDropKeys = new(4);

    private DonutChartMath.ScalarTween _trackOpacity = new(1.0);
    private DonutChartMath.DrumLine _centerLabel = new("Total");
    private DonutChartMath.DrumLine _centerValue = new(string.Empty);
    private DonutChartMath.DrumLine _centerMeta = new(string.Empty);

    private string? _activeKey;
    private string? _previewKey;
    private int _readoutIndex;
    private bool _swept;
    private bool _hasSyncedOnce;

    // Configuration synced from DonutChart properties
    public string ChartLabel { get; set; } = "Donut chart";
    public string TotalLabel { get; set; } = "Total";
    public string? CenterLabelOverride { get; set; }
    public string? CenterValueOverride { get; set; }
    public string OtherLabel { get; set; } = "Other";
    public string EmptyLabel { get; set; } = "No data yet";
    public string? Unit { get; set; }
    public double GroupBelow { get; set; } = DonutChartMath.DefaultGroupBelow;
    public int MaxSegments { get; set; } = DonutChartMath.DefaultMaxSegments;
    public Func<double, string>? ValueFormatter { get; set; }

    public string EffectiveTotalLabel => CenterLabelOverride ?? TotalLabel;

    public IReadOnlyList<DonutChartSlice> Slices => _slices;
    public IReadOnlyList<DonutChartSlice> Drawn => _drawn;
    public IReadOnlyList<LegendRowState> LegendRows => _legendRows;
    public IReadOnlyList<string> HiddenKeys => _hiddenList;
    public string? ActiveKey => _activeKey;
    public string? PreviewKey => _previewKey;
    public double TrackOpacity => _trackOpacity.Value;
    public string? Announcement { get; private set; }

    public ref readonly DonutChartMath.DrumLine CenterLabelLine => ref _centerLabel;
    public ref readonly DonutChartMath.DrumLine CenterValueLine => ref _centerValue;
    public ref readonly DonutChartMath.DrumLine CenterMetaLine => ref _centerMeta;

    /// <summary>The segment currently shown in the center: hover/keyboard preview first, then pinned selection.</summary>
    public string? CurrentKey => IsVisibleSlice(_previewKey) ? _previewKey : IsVisibleSlice(_activeKey) ? _activeKey : null;

    /// <summary>Sum of all currently visible slices.</summary>
    public double VisibleTotal
    {
        get
        {
            double total = 0.0;
            for (int i = 0; i < _slices.Count; i++)
            {
                var slice = _slices[i];
                if (!_hiddenSet.Contains(slice.Key))
                {
                    total += slice.Value;
                }
            }
            return total;
        }
    }

    public bool IsEmpty => _slices.Count == 0 || VisibleTotal <= 0.0;

    public bool IsSliceHidden(string key) => _hiddenSet.Contains(key);

    public bool IsVisibleSlice(string? key)
    {
        if (string.IsNullOrEmpty(key) || _hiddenSet.Contains(key))
        {
            return false;
        }
        for (int i = 0; i < _slices.Count; i++)
        {
            if (string.Equals(_slices[i].Key, key, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    public DonutChartSlice? FindSlice(string? key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return null;
        }
        for (int i = 0; i < _slices.Count; i++)
        {
            if (string.Equals(_slices[i].Key, key, StringComparison.Ordinal))
            {
                return _slices[i];
            }
        }
        return null;
    }

    public int IndexOfSlice(string? key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return -1;
        }
        for (int i = 0; i < _slices.Count; i++)
        {
            if (string.Equals(_slices[i].Key, key, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    public bool TryGetSegment(string key, out SegmentState segment)
        => _segments.TryGetValue(key, out segment!);

    public bool TryGetTarget(string key, out (double Start, double End) target)
        => _targets.TryGetValue(key, out target);

    public bool IsMoving
    {
        get
        {
            if (_trackOpacity.IsAnimating
                || _centerLabel.IsAnimating
                || _centerValue.IsAnimating
                || _centerMeta.IsAnimating)
            {
                return true;
            }
            foreach (var seg in _segments.Values)
            {
                if (seg.IsAnimating)
                {
                    return true;
                }
            }
            for (int i = 0; i < _legendRows.Count; i++)
            {
                if (_legendRows[i].IsAnimating)
                {
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>Synchronizes incoming data, applying "Other" grouping and stable palette ordering.</summary>
    public void SyncData(
        IReadOnlyList<ChartDatum> data,
        ArcMotionLevel motion,
        bool animateReveal)
    {
        bool firstSync = !_hasSyncedOnce;
        _hasSyncedOnce = true;

        SliceData(data);

        // Colors follow a key from the first time it is seen, so a segment keeps its color across datasets.
        for (int i = 0; i < _slices.Count; i++)
        {
            string key = _slices[i].Key;
            if (!string.Equals(key, DonutChartMath.OtherKey, StringComparison.Ordinal)
                && !_paletteOrder.ContainsKey(key))
            {
                _paletteOrder[key] = _paletteOrder.Count;
            }
        }

        // Preserve leaving slices in _drawn at their relative neighbor position while they close, then drop out.
        _scratchNextDrawn.Clear();
        for (int i = 0; i < _slices.Count; i++)
        {
            _scratchNextDrawn.Add(_slices[i]);
        }

        for (int index = 0; index < _drawn.Count; index++)
        {
            var item = _drawn[index];
            if (ContainsKey(_scratchNextDrawn, item.Key))
            {
                continue;
            }

            int insertAt = 0;
            for (int before = index - 1; before >= 0; before--)
            {
                int found = IndexOfKey(_scratchNextDrawn, _drawn[before].Key);
                if (found >= 0)
                {
                    insertAt = found + 1;
                    break;
                }
            }

            _scratchNextDrawn.Insert(insertAt, new DonutChartSlice
            {
                Key = item.Key,
                Label = item.Label,
                Value = 0.0,
                Color = item.Color,
                DataIndex = item.DataIndex,
                Members = item.Members,
            });
        }

        _drawn.Clear();
        for (int i = 0; i < _scratchNextDrawn.Count; i++)
        {
            _drawn.Add(_scratchNextDrawn[i]);
        }

        SyncLegendRows(motion, firstSync);
        Relayout(motion, animateReveal);
        UpdateCenter(motion, immediate: firstSync);
        RefreshLegendState(motion, immediate: firstSync);
    }

    /// <summary>Replays the official first-view staggered sweep animation from 12 o'clock.</summary>
    public void ReplayReveal(ArcMotionLevel motion)
    {
        _swept = false;
        foreach (var seg in _segments.Values)
        {
            seg.Start.Jump(0.0);
            seg.End.Jump(0.0);
            seg.Lift.Jump(0.0);
            seg.Dim.Jump(0.0);
            seg.CachedPath = null;
        }
        Relayout(motion, animateReveal: true);
    }

    /// <summary>Applies controlled hidden keys (replacing the hidden set and triggering smooth reflow).</summary>
    public bool ApplyHiddenKeys(IReadOnlyList<string>? keys, ArcMotionLevel motion)
    {
        bool changed = false;
        int newCount = keys?.Count ?? 0;
        if (newCount != _hiddenList.Count)
        {
            changed = true;
        }
        else if (keys is not null)
        {
            for (int i = 0; i < newCount; i++)
            {
                if (!string.Equals(keys[i], _hiddenList[i], StringComparison.Ordinal))
                {
                    changed = true;
                    break;
                }
            }
        }

        if (!changed)
        {
            return false;
        }

        _hiddenSet.Clear();
        _hiddenList.Clear();
        if (keys is not null)
        {
            for (int i = 0; i < keys.Count; i++)
            {
                string k = keys[i];
                if (!string.IsNullOrEmpty(k) && _hiddenSet.Add(k))
                {
                    _hiddenList.Add(k);
                }
            }
        }

        if (_hasSyncedOnce)
        {
            Relayout(motion, animateReveal: false);
            UpdateCenter(motion, immediate: false);
            RefreshLegendState(motion, immediate: false);
        }
        return true;
    }

    /// <summary>Sets or clears the pinned selected key.</summary>
    public bool Select(string? key, ArcMotionLevel motion)
    {
        string? normalized = string.IsNullOrEmpty(key) ? null : key;
        if (string.Equals(_activeKey, normalized, StringComparison.Ordinal))
        {
            return false;
        }
        _activeKey = normalized;
        OnCurrentChanged(motion);
        return true;
    }

    /// <summary>Sets or clears the hover/keyboard preview key.</summary>
    public bool SetPreview(string? key, ArcMotionLevel motion)
    {
        string? normalized = string.IsNullOrEmpty(key) ? null : key;
        if (string.Equals(_previewKey, normalized, StringComparison.Ordinal))
        {
            return false;
        }
        _previewKey = normalized;
        OnCurrentChanged(motion);
        return true;
    }

    /// <summary>Toggles a slice's hidden state with last-visible-slice protection.</summary>
    public bool ToggleHidden(string key, ArcMotionLevel motion, out bool refused)
    {
        refused = false;
        if (string.IsNullOrEmpty(key))
        {
            return false;
        }
        var slice = FindSlice(key);
        if (slice is null)
        {
            return false;
        }

        bool currentlyHidden = _hiddenSet.Contains(key);
        if (!currentlyHidden)
        {
            int visibleCount = 0;
            for (int i = 0; i < _slices.Count; i++)
            {
                if (!_hiddenSet.Contains(_slices[i].Key))
                {
                    visibleCount++;
                }
            }
            if (visibleCount <= 1)
            {
                refused = true;
                Announcement = $"{slice.Label} cannot be hidden because at least one segment must remain visible.";
                return false;
            }
            _hiddenSet.Add(key);
            _hiddenList.Add(key);
        }
        else
        {
            _hiddenSet.Remove(key);
            _hiddenList.Remove(key);
        }

        Relayout(motion, animateReveal: false);
        UpdateCenter(motion, immediate: false);
        RefreshLegendState(motion, immediate: false);

        Announcement = $"{slice.Label} {(currentlyHidden ? "shown" : "hidden")}. {EffectiveTotalLabel} {FormatWithUnit(VisibleTotal)}.";
        return true;
    }

    /// <summary>Updates legend hover and press states without rebuilding the DOM.</summary>
    public void SetLegendHover(string? key, ArcMotionLevel motion)
    {
        bool instant = motion == ArcMotionLevel.Off;
        for (int i = 0; i < _legendRows.Count; i++)
        {
            var row = _legendRows[i];
            double to = !row.IsLeaving && string.Equals(row.Slice.Key, key, StringComparison.Ordinal) ? 1.0 : 0.0;
            if (instant)
            {
                row.Hover.Jump(to);
            }
            else
            {
                row.Hover.AnimateTo(to, DonutChartMath.FastTweenSeconds);
            }
        }
    }

    public void SetLegendPressed(string? key, ArcMotionLevel motion)
    {
        bool full = motion == ArcMotionLevel.Full;
        for (int i = 0; i < _legendRows.Count; i++)
        {
            var row = _legendRows[i];
            bool pressed = !row.IsLeaving && string.Equals(row.Slice.Key, key, StringComparison.Ordinal);
            if (row.IsPressed == pressed)
            {
                continue;
            }
            row.IsPressed = pressed;
            double to = pressed ? 0.985 : 1.0;
            if (full)
            {
                row.Press.AnimateTo(to, DonutChartMath.InstantTweenSeconds);
            }
            else
            {
                row.Press.Jump(to);
            }
        }
    }

    /// <summary>Immediately settles all active springs and tweens (e.g., when switching to Off/Reduced motion).</summary>
    public void SettleAll(bool includeFades)
    {
        if (includeFades)
        {
            _trackOpacity.Jump(_trackOpacity.Target);
            _centerLabel.Settle();
            _centerValue.Settle();
            _centerMeta.Settle();
        }

        _scratchDropKeys.Clear();
        foreach (var (key, seg) in _segments)
        {
            seg.Start.Jump(seg.Start.Target);
            seg.End.Jump(seg.End.Target);
            seg.Lift.Jump(seg.Lift.Target);
            if (includeFades)
            {
                seg.Dim.Jump(seg.Dim.Target);
            }
            if (seg.IsLeaving)
            {
                _scratchDropKeys.Add(key);
            }
        }
        for (int i = 0; i < _scratchDropKeys.Count; i++)
        {
            DropSegment(_scratchDropKeys[i]);
        }

        for (int i = _legendRows.Count - 1; i >= 0; i--)
        {
            var row = _legendRows[i];
            row.Value.Jump(row.Value.Target);
            row.Share.Jump(row.Share.Target);
            row.Presence.Jump(row.Presence.Target);
            row.Press.Jump(row.Press.Target);
            if (includeFades)
            {
                row.Hover.Jump(row.Hover.Target);
                row.Hidden.Jump(row.Hidden.Target);
            }
            if (row.IsLeaving)
            {
                _legendRows.RemoveAt(i);
            }
        }
    }

    /// <summary>Advances all springs and tweens by <paramref name="dt"/> seconds. Returns true if still animating.</summary>
    public bool Step(double dt, out bool legendHeightChanged)
    {
        legendHeightChanged = false;
        bool moving = false;

        moving |= _trackOpacity.Step(dt);
        moving |= _centerLabel.Step(dt);
        moving |= _centerValue.Step(dt);
        moving |= _centerMeta.Step(dt);

        _scratchDropKeys.Clear();
        foreach (var (key, seg) in _segments)
        {
            bool startMoving = seg.Start.Step(dt);
            bool endMoving = seg.End.Step(dt);
            bool liftMoving = seg.Lift.Step(dt);
            bool dimMoving = seg.Dim.Step(dt);
            bool segMoving = startMoving || endMoving || liftMoving || dimMoving;
            moving |= segMoving;

            if (seg.IsLeaving && !startMoving && !endMoving)
            {
                _scratchDropKeys.Add(key);
            }
        }
        for (int i = 0; i < _scratchDropKeys.Count; i++)
        {
            DropSegment(_scratchDropKeys[i]);
        }

        for (int i = _legendRows.Count - 1; i >= 0; i--)
        {
            var row = _legendRows[i];
            double prevPresence = row.Presence.Value;
            bool valMoving = row.Value.Step(dt);
            bool shareMoving = row.Share.Step(dt);
            bool presMoving = row.Presence.Step(dt);
            bool hovMoving = row.Hover.Step(dt);
            bool hidMoving = row.Hidden.Step(dt);
            bool prsMoving = row.Press.Step(dt);

            if (Math.Abs(row.Presence.Value - prevPresence) > 1e-5)
            {
                legendHeightChanged = true;
            }

            if (row.IsLeaving && !presMoving && row.Presence.Value <= 0.005)
            {
                _legendRows.RemoveAt(i);
                legendHeightChanged = true;
                continue;
            }

            moving |= valMoving || shareMoving || presMoving || hovMoving || hidMoving || prsMoving;
        }

        return moving;
    }

    /// <summary>Performs polar hit testing on the ring surface using target turn ranges (gap-tolerant).</summary>
    public string? PolarHitTest(Point localPoint, in DonutChartMath.RingGeometry geom, out bool insideAnnulus)
    {
        insideAnnulus = DonutChartMath.TryPolarToTurn(localPoint, in geom, out double turn);
        if (!insideAnnulus)
        {
            return null;
        }

        for (int i = 0; i < _slices.Count; i++)
        {
            string key = _slices[i].Key;
            if (_hiddenSet.Contains(key))
            {
                continue;
            }
            if (_targets.TryGetValue(key, out var arc)
                && arc.End > arc.Start
                && turn >= arc.Start
                && (turn < arc.End || (arc.End >= 1.0 - 1e-9 && turn <= 1.0)))
            {
                return key;
            }
        }
        return null;
    }

    /// <summary>Resolves the display color of <paramref name="slice"/> using stable palette ordering and OKLab neutrals.</summary>
    public Color SliceColor(DonutChartSlice slice, ArcDesignTokens tokens)
    {
        if (slice.Color is { } explicitColor)
        {
            return explicitColor;
        }
        if (string.Equals(slice.Key, DonutChartMath.OtherKey, StringComparison.Ordinal))
        {
            return DonutChartMath.OtherColor(tokens);
        }
        int order = _paletteOrder.TryGetValue(slice.Key, out int idx) ? idx : 0;
        return DonutChartMath.SeriesColor(tokens, order);
    }

    public string FormatValue(double value)
        => ValueFormatter is not null ? ValueFormatter(value) : DonutChartMath.Grouped(value);

    public string FormatWithUnit(double value)
    {
        string formatted = FormatValue(value);
        return string.IsNullOrEmpty(Unit) ? formatted : $"{formatted} {Unit}";
    }

    public string Describe(DonutChartSlice slice)
    {
        double total = VisibleTotal;
        double share = total > 0.0 ? slice.Value / total : 0.0;
        string text = $"{slice.Label}, {FormatWithUnit(slice.Value)}, {DonutChartMath.Share(share)}";
        if (slice.Members is { Count: > 0 } members)
        {
            var sb = new StringBuilder(text);
            sb.Append(". Includes ");
            for (int i = 0; i < members.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(members[i].Label);
            }
            return sb.ToString();
        }
        return text;
    }

    public string BuildSummary()
    {
        double total = VisibleTotal;
        if (total <= 0.0)
        {
            return $"{ChartLabel}. {EmptyLabel}.";
        }
        var sb = new StringBuilder();
        sb.Append(ChartLabel).Append(". ").Append(EffectiveTotalLabel).Append(' ').Append(FormatWithUnit(total)).Append('.');
        for (int i = 0; i < _slices.Count; i++)
        {
            var slice = _slices[i];
            if (!_hiddenSet.Contains(slice.Key))
            {
                sb.Append(' ').Append(Describe(slice)).Append('.');
            }
        }
        return sb.ToString();
    }

    public string BuildDataTable()
    {
        double total = VisibleTotal;
        if (total <= 0.0)
        {
            return string.Empty;
        }
        var sb = new StringBuilder("Segment\tValue\tShare");
        for (int i = 0; i < _slices.Count; i++)
        {
            var slice = _slices[i];
            if (_hiddenSet.Contains(slice.Key))
            {
                continue;
            }
            if (slice.Members is { Count: > 0 } members)
            {
                for (int m = 0; m < members.Count; m++)
                {
                    var member = members[m];
                    sb.Append('\n')
                      .Append(member.Label).Append(" (").Append(OtherLabel).Append(")\t")
                      .Append(FormatWithUnit(member.Value)).Append('\t')
                      .Append(DonutChartMath.Share(member.Value / total));
                }
            }
            else
            {
                sb.Append('\n')
                  .Append(slice.Label).Append('\t')
                  .Append(FormatWithUnit(slice.Value)).Append('\t')
                  .Append(DonutChartMath.Share(slice.Value / total));
            }
        }
        return sb.ToString();
    }

    public void UpdateCenterFromProps(ArcMotionLevel motion)
    {
        if (_hasSyncedOnce)
        {
            UpdateCenter(motion, immediate: false);
        }
    }

    public void SetAnnouncement(string? message)
    {
        Announcement = message;
    }

    // ---- Internal algorithms (1:1 TKCode.Arc DonutChart) ------------------------------------

    private void SliceData(IReadOnlyList<ChartDatum> data)
    {
        _slices.Clear();
        _scratchParts.Clear();
        _scratchLabelCounts.Clear();

        double total = 0.0;
        for (int i = 0; i < data.Count; i++)
        {
            var datum = data[i];
            if (datum is null) continue;
            double v = datum.Value;
            if (!double.IsFinite(v) || v <= 0.0) continue;

            string label = datum.Label ?? string.Empty;
            string key;
            if (_scratchLabelCounts.TryGetValue(label, out int count))
            {
                count++;
                _scratchLabelCounts[label] = count;
                key = $"{label}#{count}";
            }
            else
            {
                _scratchLabelCounts[label] = 1;
                key = string.IsNullOrEmpty(label) ? $"slice-{i}" : label;
            }

            _scratchParts.Add(new DonutChartSlice
            {
                Key = key,
                Label = label,
                Value = v,
                Color = datum.Color,
                DataIndex = i,
            });
            total += v;
        }

        if (total <= 0.0 || _scratchParts.Count == 0)
        {
            return;
        }

        double groupBelow = Math.Max(0.0, double.IsFinite(GroupBelow) ? GroupBelow : DonutChartMath.DefaultGroupBelow);
        int maxSegments = Math.Max(2, MaxSegments);

        _scratchRanked.Clear();
        for (int i = 0; i < _scratchParts.Count; i++)
        {
            _scratchRanked.Add(_scratchParts[i]);
        }
        _scratchRanked.Sort(static (a, b) => b.Value.CompareTo(a.Value));

        _scratchKeep.Clear();
        for (int rank = 0; rank < _scratchRanked.Count; rank++)
        {
            var part = _scratchRanked[rank];
            if (part.Value / total >= groupBelow && rank < maxSegments - 1)
            {
                _scratchKeep.Add(part.Key);
            }
        }

        _scratchRest.Clear();
        for (int i = 0; i < _scratchParts.Count; i++)
        {
            var part = _scratchParts[i];
            if (!_scratchKeep.Contains(part.Key))
            {
                _scratchRest.Add(part);
            }
        }

        // Grouping a single small part into "Other" hides it for nothing — exact TKCode.Arc rule.
        if (_scratchRest.Count < 2)
        {
            for (int i = 0; i < _scratchParts.Count; i++)
            {
                _slices.Add(_scratchParts[i]);
            }
            return;
        }

        for (int i = 0; i < _scratchParts.Count; i++)
        {
            var part = _scratchParts[i];
            if (_scratchKeep.Contains(part.Key))
            {
                _slices.Add(part);
            }
        }

        double otherSum = 0.0;
        var members = new DonutSliceMember[_scratchRest.Count];
        for (int i = 0; i < _scratchRest.Count; i++)
        {
            var part = _scratchRest[i];
            otherSum += part.Value;
            members[i] = new DonutSliceMember(part.Key, part.Label, part.Value);
        }

        _slices.Add(new DonutChartSlice
        {
            Key = DonutChartMath.OtherKey,
            Label = string.IsNullOrEmpty(OtherLabel) ? "Other" : OtherLabel,
            Value = otherSum,
            Members = members,
        });
    }

    private void ComputeTargets()
    {
        _targets.Clear();
        double total = VisibleTotal;
        if (total <= 0.0)
        {
            total = 1.0;
        }

        double at = 0.0;
        for (int i = 0; i < _slices.Count; i++)
        {
            var slice = _slices[i];
            double end = at + (_hiddenSet.Contains(slice.Key) ? 0.0 : slice.Value / total);
            _targets[slice.Key] = (at, end);
            at = end;
        }
    }

    private void Relayout(ArcMotionLevel motion, bool animateReveal)
    {
        ComputeTargets();

        bool first = !_swept;
        _swept = true;

        double trackTarget = _slices.Count == 0 ? 1.0 : 0.0;
        if (motion == ArcMotionLevel.Full)
        {
            if (first && !animateReveal)
            {
                _trackOpacity.Jump(trackTarget);
            }
            else
            {
                _trackOpacity.AnimateTo(trackTarget, DonutChartMath.ConsideredTweenSeconds);
            }
        }
        else
        {
            _trackOpacity.Jump(trackTarget);
        }

        bool fullMotion = motion == ArcMotionLevel.Full;

        for (int index = 0; index < _drawn.Count; index++)
        {
            var item = _drawn[index];
            bool leaving = !_targets.ContainsKey(item.Key);
            (double Start, double End) to = leaving
                ? (PlaceBefore(index), PlaceBefore(index))
                : _targets[item.Key];

            if (!_segments.TryGetValue(item.Key, out var seg))
            {
                double from = 0.0;
                if (!first)
                {
                    for (int before = index - 1; before >= 0; before--)
                    {
                        if (_segments.TryGetValue(_drawn[before].Key, out var prior))
                        {
                            from = prior.End.Value;
                            break;
                        }
                    }
                }

                seg = new SegmentState
                {
                    Start = new DonutChartMath.ScalarSpring(from),
                    End = new DonutChartMath.ScalarSpring(from),
                    Lift = new DonutChartMath.ScalarSpring(0.0),
                    Dim = new DonutChartMath.ScalarTween(0.0),
                };
                _segments[item.Key] = seg;
            }

            seg.IsLeaving = leaving;

            if (!fullMotion || (first && !animateReveal))
            {
                seg.Start.Jump(to.Start);
                seg.End.Jump(to.End);
                if (leaving)
                {
                    _scratchDropKeys.Add(item.Key);
                }
                continue;
            }

            if (first)
            {
                // One sweep: every segment leaves the top together, each trailing edge a beat behind the one before.
                double endDelay = DonutChartMath.RevealBaseDelaySeconds + index * DonutChartMath.RevealStaggerSeconds;
                seg.Start.AnimateTo(to.Start, DonutChartMath.RevealSpring, delaySeconds: 0.0, restDelta: 0.0005);
                seg.End.AnimateTo(to.End, DonutChartMath.RevealSpring, delaySeconds: endDelay, restDelta: 0.0005);
                continue;
            }

            seg.Start.AnimateTo(to.Start, DonutChartMath.SettleSpring, delaySeconds: 0.0, restDelta: 0.0005);
            seg.End.AnimateTo(to.End, DonutChartMath.SettleSpring, delaySeconds: 0.0, restDelta: 0.0005);
        }

        if (_scratchDropKeys.Count > 0)
        {
            for (int i = 0; i < _scratchDropKeys.Count; i++)
            {
                DropSegment(_scratchDropKeys[i]);
            }
            _scratchDropKeys.Clear();
        }

        UpdateLift(motion);
    }

    private double PlaceBefore(int index)
    {
        for (int before = index - 1; before >= 0; before--)
        {
            if (_targets.TryGetValue(_drawn[before].Key, out var arc))
            {
                return arc.End;
            }
        }
        return 0.0;
    }

    private void DropSegment(string key)
    {
        if (IndexOfSlice(key) >= 0)
        {
            return;
        }
        _segments.Remove(key);
        for (int i = _drawn.Count - 1; i >= 0; i--)
        {
            if (string.Equals(_drawn[i].Key, key, StringComparison.Ordinal))
            {
                _drawn.RemoveAt(i);
            }
        }
    }

    private void UpdateLift(ArcMotionLevel motion)
    {
        string? current = CurrentKey;
        bool full = motion == ArcMotionLevel.Full;
        bool off = motion == ArcMotionLevel.Off;

        foreach (var (key, seg) in _segments)
        {
            double liftTo = string.Equals(key, current, StringComparison.Ordinal) ? 1.0 : 0.0;
            if (Math.Abs(seg.Lift.Target - liftTo) > 1e-9 || (!full && Math.Abs(seg.Lift.Value - liftTo) > 1e-9))
            {
                if (full)
                {
                    seg.Lift.AnimateTo(liftTo, DonutChartMath.PopSpring, delaySeconds: 0.0, restDelta: 0.001);
                }
                else
                {
                    seg.Lift.Jump(liftTo);
                }
            }

            double dimTo = current is not null && !string.Equals(key, current, StringComparison.Ordinal) ? 1.0 : 0.0;
            if (Math.Abs(seg.Dim.Target - dimTo) > 1e-9 || (off && Math.Abs(seg.Dim.Value - dimTo) > 1e-9))
            {
                if (off)
                {
                    seg.Dim.Jump(dimTo);
                }
                else
                {
                    seg.Dim.AnimateTo(dimTo, DonutChartMath.StandardTweenSeconds);
                }
            }
        }
    }

    private void OnCurrentChanged(ArcMotionLevel motion)
    {
        UpdateLift(motion);
        UpdateCenter(motion, immediate: false);
    }

    private void UpdateCenter(ArcMotionLevel motion, bool immediate)
    {
        double total = VisibleTotal;
        string? current = CurrentKey;
        int index = 0;
        DonutChartSlice? active = null;
        for (int i = 0; i < _slices.Count; i++)
        {
            if (string.Equals(_slices[i].Key, current, StringComparison.Ordinal))
            {
                index = i + 1;
                active = _slices[i];
                break;
            }
        }

        int direction = index >= _readoutIndex ? 1 : -1;
        _readoutIndex = index;

        string label;
        string value;
        string meta;
        if (active is not null)
        {
            label = active.Label;
            value = FormatValue(active.Value);
            string totalLower = EffectiveTotalLabel.ToLowerInvariant();
            meta = $"{DonutChartMath.Share(active.Value / (total <= 0.0 ? 1.0 : total))} of {totalLower}";
        }
        else
        {
            label = total > 0.0 ? EffectiveTotalLabel : EmptyLabel;
            value = total > 0.0 ? (CenterValueOverride ?? FormatValue(total)) : string.Empty;
            meta = string.IsNullOrEmpty(Unit) ? string.Empty : Unit;
        }

        _centerLabel.Set(label, direction, motion, immediate);
        _centerValue.Set(value, direction, motion, immediate);
        _centerMeta.Set(meta, direction, motion, immediate);
    }

    private void SyncLegendRows(ArcMotionLevel motion, bool firstSync)
    {
        _scratchExistingRows.Clear();
        for (int i = 0; i < _legendRows.Count; i++)
        {
            var row = _legendRows[i];
            _scratchExistingRows[row.Slice.Key] = row;
        }

        _scratchNextRows.Clear();
        bool full = motion == ArcMotionLevel.Full;

        for (int i = 0; i < _slices.Count; i++)
        {
            var slice = _slices[i];
            if (!_scratchExistingRows.Remove(slice.Key, out var row))
            {
                double startPresence = !firstSync && full && _legendRows.Count > 0 ? 0.0 : 1.0;
                double total = VisibleTotal;
                double initShare = _hiddenSet.Contains(slice.Key) || total <= 0.0 ? 0.0 : slice.Value / total;
                row = new LegendRowState
                {
                    Slice = slice,
                    Value = new DonutChartMath.ScalarSpring(slice.Value),
                    Share = new DonutChartMath.ScalarSpring(initShare),
                    Presence = new DonutChartMath.ScalarSpring(startPresence),
                    Hidden = new DonutChartMath.ScalarTween(_hiddenSet.Contains(slice.Key) ? 1.0 : 0.0),
                };
            }
            else
            {
                row.Slice = slice;
                row.IsLeaving = false;
            }

            if (row.Presence.Target < 1.0)
            {
                if (full)
                {
                    row.Presence.AnimateTo(1.0, DonutChartMath.RowPresenceSpring, restDelta: 0.002);
                }
                else
                {
                    row.Presence.Jump(1.0);
                }
            }
            _scratchNextRows.Add(row);
        }

        // Rows that leave close their height smoothly first, keeping their vertical slot.
        foreach (var leaving in _scratchExistingRows.Values)
        {
            if (!full)
            {
                continue;
            }
            int oldIdx = _legendRows.IndexOf(leaving);
            leaving.IsLeaving = true;
            leaving.Presence.AnimateTo(0.0, DonutChartMath.RowPresenceSpring, restDelta: 0.002);
            int insertAt = Math.Clamp(oldIdx, 0, _scratchNextRows.Count);
            _scratchNextRows.Insert(insertAt, leaving);
        }

        _legendRows.Clear();
        for (int i = 0; i < _scratchNextRows.Count; i++)
        {
            _legendRows.Add(_scratchNextRows[i]);
        }
    }

    private void RefreshLegendState(ArcMotionLevel motion, bool immediate)
    {
        double total = VisibleTotal;
        bool full = motion == ArcMotionLevel.Full;
        bool off = motion == ArcMotionLevel.Off;

        for (int i = 0; i < _legendRows.Count; i++)
        {
            var row = _legendRows[i];
            if (row.IsLeaving)
            {
                continue;
            }
            bool hidden = _hiddenSet.Contains(row.Slice.Key);
            double share = hidden || total <= 0.0 ? 0.0 : row.Slice.Value / total;

            if (immediate || !full)
            {
                row.Value.Jump(row.Slice.Value);
                row.Share.Jump(share);
            }
            else
            {
                double valRest = Math.Max(0.001, Math.Abs(row.Slice.Value) * 0.0005);
                row.Value.AnimateTo(row.Slice.Value, DonutChartMath.CountSpring, restDelta: valRest);
                row.Share.AnimateTo(share, DonutChartMath.CountSpring, restDelta: 0.0005);
            }

            double hiddenTarget = hidden ? 1.0 : 0.0;
            if (immediate || off)
            {
                row.Hidden.Jump(hiddenTarget);
            }
            else
            {
                row.Hidden.AnimateTo(hiddenTarget, DonutChartMath.StandardTweenSeconds);
            }
        }
    }

    private static bool ContainsKey(List<DonutChartSlice> list, string key)
        => IndexOfKey(list, key) >= 0;

    private static int IndexOfKey(List<DonutChartSlice> list, string key)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Key, key, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }
}
