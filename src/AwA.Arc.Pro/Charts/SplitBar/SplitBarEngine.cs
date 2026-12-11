using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;

namespace AwA.Arc.Pro;

/// <summary>Text measurement abstraction used by <see cref="SplitBarEngine"/> to fit labels inside vs. outside lane.</summary>
internal interface ISplitBarTextMeasurer
{
    double MeasureLabelName(string text);
    double MeasureLabelShare(string text);
}

/// <summary>Readout line snapshot for a highlighted segment (ping-ponged across lines 1 and 2 during crossfade).</summary>
internal sealed class SplitBarReadoutSegmentState
{
    public string Label { get; set; } = string.Empty;
    public int ColorIndex { get; set; }
    public Color? ExplicitColor { get; set; }
    public double ShareValue { get; set; }
    public double RawValue { get; set; }
    public SplitBarRollingNumber ShareRoll { get; } = new();
    public SplitBarRollingNumber ValueRoll { get; } = new();
}

/// <summary>
/// Pure physics, layout, hit-testing, label-placement, keyboard-navigation, and readout state engine
/// for <see cref="SplitBar"/> — 1:1 port of official <c>TKCode.Arc</c> <c>SplitBar.cs</c>,
/// <c>SplitBar.Motion.cs</c>, <c>SplitBar.Readout.cs</c>, and <c>SplitBarTrack.cs</c>.
/// Pre-allocates and reuses scratch arrays so every paint/tick executes with zero heap allocations.
/// </summary>
internal sealed class SplitBarEngine
{
    private readonly List<SplitBarSlot> _slots = new(8);
    private readonly HashSet<string> _hiddenIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> _seenInitialHidden = new(StringComparer.Ordinal);

    // Pre-allocated scratch buffers (zero per-frame allocations)
    private double[] _starts = new double[16];
    private double[] _widths = new double[16];
    private Rect[] _partRects = new Rect[16];
    private int _partRectCount;
    private (SplitBarSlot Slot, double Center, double Width)[] _laneScratch = new (SplitBarSlot, double, double)[16];
    private double[] _laneXs = new double[16];
    private readonly List<SplitBarSlot> _keptScratch = new(16);
    private readonly List<SplitBarSlot> _resultScratch = new(16);

    // Clock & lane state
    private double _wall;
    private double _sum;
    private double _scale = 1.0;
    private double _remainder;
    private bool _primed;
    private bool _settling;
    private SplitBarValue _lane;
    private int _laneTarget;
    private double _barWidth = 540.0;

    // Highlight & keyboard anchor
    private int _highlightedIndex = -1;
    private int _keyboardAnchor = -1;
    private bool _keyboardHighlight;

    // 3-line readout crossfade (0 = total, 1 & 2 = alternating segment lines)
    private readonly SplitBarValue[] _lineOpacity = new SplitBarValue[3];
    private readonly SplitBarValue[] _lineY = new SplitBarValue[3];
    private readonly SplitBarValue[] _lineBlur = new SplitBarValue[3];
    private readonly SplitBarReadoutSegmentState[] _segmentLines = [new(), new()];
    private readonly SplitBarRollingNumber _sumRoll = new();
    private int _currentReadoutLine;
    private SplitBarSlot? _readoutSlot;

    // Configuration mirror
    public string? Title { get; set; }
    public string? Unit { get; set; }
    public string TotalLabel { get; set; } = "Total";
    public double Total { get; set; } = double.NaN;
    public string? RemainderLabel { get; set; } = "Remaining";
    public int ValueDecimals { get; set; }
    public string? ValuePrefix { get; set; }
    public string? ValueSuffix { get; set; }
    public bool ShowsPercent { get; set; } = true;
    public Func<double, string>? FormatValueFunc { get; set; }

    public string? LastAnnouncement { get; private set; }
    public string ReadoutSummaryText { get; private set; } = string.Empty;

    public SplitBarEngine()
    {
        _lineOpacity[0].Jump(1.0);
        _lineOpacity[1].Jump(0.0);
        _lineOpacity[2].Jump(0.0);
    }

    // ---- Inspection Properties ----------------------------------------------------------------

    public IReadOnlyList<SplitBarSlot> Slots => _slots;
    public double Wall => _wall;
    public double Sum => _sum;
    public double Scale => _scale;
    public double RemainderShare => _remainder;
    public double LaneHeight => Math.Max(0.0, _lane.Value(_wall));
    public double BarWidth => _barWidth;
    public int HighlightedIndex => _highlightedIndex;
    public bool IsKeyboardHighlight => _keyboardHighlight;
    public bool IsEmpty => _sum <= 0.0;
    public int ReadoutLine => _currentReadoutLine;
    public SplitBarRollingNumber SumRoll => _sumRoll;
    public SplitBarReadoutSegmentState GetReadoutSegmentLine(int lineIndex) => _segmentLines[lineIndex - 1];
    public double GetReadoutLineOpacity(int lineIndex) => Math.Clamp(_lineOpacity[lineIndex].Value(_wall), 0.0, 1.0);
    public double GetReadoutLineY(int lineIndex) => _lineY[lineIndex].Value(_wall);
    public double GetReadoutLineBlur(int lineIndex) => Math.Max(0.0, _lineBlur[lineIndex].Value(_wall));
    public ReadOnlySpan<double> LayoutStarts => _starts.AsSpan(0, _slots.Count);
    public ReadOnlySpan<double> LayoutWidths => _widths.AsSpan(0, _slots.Count);

    public int VisibleSlotCount
    {
        get
        {
            int c = 0;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (!_slots[i].IsLeaving) c++;
            }
            return c;
        }
    }

    public bool IsMoving
    {
        get
        {
            if (_lane.IsMoving(_wall) || _sumRoll.IsMoving(_wall) || IsReadoutMoving)
            {
                return true;
            }
            for (int i = 0; i < _slots.Count; i++)
            {
                var s = _slots[i];
                if (s.Share.IsMoving(_wall)
                    || s.Dim.IsMoving(_wall)
                    || s.Fill.IsMoving(_wall)
                    || s.NameOpen.IsMoving(_wall)
                    || s.Inside.IsMoving(_wall)
                    || s.Outside.IsMoving(_wall)
                    || s.OutsideX.IsMoving(_wall)
                    || s.InsideShare.IsMoving(_wall)
                    || s.LaneShare.IsMoving(_wall)
                    || s.IsShaking)
                {
                    return true;
                }
            }
            return false;
        }
    }

    public bool IsReadoutMoving
    {
        get
        {
            for (int i = 0; i < 3; i++)
            {
                if (_lineOpacity[i].IsMoving(_wall) || _lineY[i].IsMoving(_wall) || _lineBlur[i].IsMoving(_wall))
                {
                    return true;
                }
            }
            return _segmentLines[0].ShareRoll.IsMoving(_wall)
                || _segmentLines[0].ValueRoll.IsMoving(_wall)
                || _segmentLines[1].ShareRoll.IsMoving(_wall)
                || _segmentLines[1].ValueRoll.IsMoving(_wall);
        }
    }

    // ---- Formatting ---------------------------------------------------------------------------

    public string FormatValue(double value)
    {
        if (FormatValueFunc is { } fn)
        {
            return fn(value);
        }
        int decimals = Math.Clamp(ValueDecimals, 0, 6);
        string num = decimals switch
        {
            0 => value.ToString("N0", CultureInfo.InvariantCulture),
            1 => value.ToString("N1", CultureInfo.InvariantCulture),
            2 => value.ToString("N2", CultureInfo.InvariantCulture),
            3 => value.ToString("N3", CultureInfo.InvariantCulture),
            4 => value.ToString("N4", CultureInfo.InvariantCulture),
            5 => value.ToString("N5", CultureInfo.InvariantCulture),
            _ => value.ToString("N6", CultureInfo.InvariantCulture),
        };
        if (string.IsNullOrEmpty(ValuePrefix) && string.IsNullOrEmpty(ValueSuffix))
        {
            return num;
        }
        return string.Concat(ValuePrefix, num, ValueSuffix);
    }

    public static string FormatShare(double share)
        => (share * 100.0).ToString("0.0", CultureInfo.InvariantCulture) + "%";

    public string FormatWithUnit(double value)
        => string.IsNullOrEmpty(Unit) ? FormatValue(value) : FormatValue(value) + " " + Unit;

    public string Describe(int index)
    {
        var slot = SlotAt(index);
        if (slot is null) return string.Empty;
        if (slot.IsHidden) return (slot.Segment.Label ?? string.Empty) + ", hidden.";
        return $"{slot.Segment.Label}, {FormatShare(slot.BaseShare)}, {FormatWithUnit(Math.Max(0.0, slot.Segment.Value))}.";
    }

    public string TrackAccessibleName()
    {
        var parts = new List<string>(_slots.Count + 1);
        var hidden = new List<string>();
        for (int i = 0; i < _slots.Count; i++)
        {
            var slot = _slots[i];
            if (slot.IsLeaving) continue;
            if (slot.IsHidden)
            {
                hidden.Add($"{slot.Segment.Label} hidden.");
            }
            else
            {
                parts.Add($"{slot.Segment.Label} {FormatShare(slot.BaseShare)}");
            }
        }
        if (_remainder > 0.0005 && RemainderLabel is not null)
        {
            parts.Add($"{RemainderLabel} {FormatShare(_remainder)}");
        }
        string text = string.Join(", ", parts) + ". Use the arrow keys to read each share.";
        if (!string.IsNullOrEmpty(Title))
        {
            text = Title + ": " + text;
        }
        if (hidden.Count > 0)
        {
            text += " " + string.Join(" ", hidden);
        }
        return text;
    }

    // ---- Slot Lookup --------------------------------------------------------------------------

    public SplitBarSlot? SlotAt(int index)
    {
        if (index < 0) return null;
        int visible = 0;
        for (int i = 0; i < _slots.Count; i++)
        {
            var slot = _slots[i];
            if (slot.IsLeaving) continue;
            if (visible == index) return slot;
            visible++;
        }
        return null;
    }

    public int IndexOf(SplitBarSlot slot)
    {
        int visible = 0;
        for (int i = 0; i < _slots.Count; i++)
        {
            var s = _slots[i];
            if (s.IsLeaving) continue;
            if (ReferenceEquals(s, slot)) return visible;
            visible++;
        }
        return -1;
    }

    public int IndexOfId(string id)
    {
        int visible = 0;
        for (int i = 0; i < _slots.Count; i++)
        {
            var s = _slots[i];
            if (s.IsLeaving) continue;
            if (string.Equals(s.Segment.Id, id, StringComparison.Ordinal)) return visible;
            visible++;
        }
        return -1;
    }

    public SplitBarSlot? HighlightedSlot()
    {
        var slot = SlotAt(_highlightedIndex);
        return slot is { IsHidden: false } ? slot : null;
    }

    public bool IsSegmentHidden(string id) => _hiddenIds.Contains(id);

    public double GetLegendShakeOffset(string id)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            var s = _slots[i];
            if (!s.IsLeaving && string.Equals(s.Segment.Id, id, StringComparison.Ordinal))
            {
                return s.ShakeOffset;
            }
        }
        return 0.0;
    }

    public SplitBarLabelMode GetLabelMode(string id)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            var s = _slots[i];
            if (!s.IsLeaving && string.Equals(s.Segment.Id, id, StringComparison.Ordinal))
            {
                return s.Mode;
            }
        }
        return SplitBarLabelMode.None;
    }

    public List<double> GetTargetShares()
    {
        var shares = new List<double>(_slots.Count);
        for (int i = 0; i < _slots.Count; i++)
        {
            if (!_slots[i].IsLeaving)
            {
                shares.Add(_slots[i].BaseShare);
            }
        }
        return shares;
    }

    public List<double> GetCurrentShares()
    {
        var shares = new List<double>(_slots.Count);
        for (int i = 0; i < _slots.Count; i++)
        {
            if (!_slots[i].IsLeaving)
            {
                shares.Add(Math.Max(0.0, _slots[i].Share.Value(_wall)));
            }
        }
        return shares;
    }

    // ---- Sync & Retarget ----------------------------------------------------------------------

    public void Sync(IReadOnlyList<SplitBarSegment> segments, ISplitBarTextMeasurer measurer, bool fullMotion)
    {
        bool animate = !_settling && _primed && fullMotion;
        _keptScratch.Clear();

        for (int i = 0; i < segments.Count; i++)
        {
            var seg = segments[i];
            if (seg is null) continue;

            // Honor initial IsHidden on first sighting of a segment Id
            if (_seenInitialHidden.Add(seg.Id) && seg.IsHidden)
            {
                _hiddenIds.Add(seg.Id);
            }

            SplitBarSlot? slot = null;
            for (int j = 0; j < _slots.Count; j++)
            {
                var existing = _slots[j];
                if (!existing.IsLeaving && string.Equals(existing.Segment.Id, seg.Id, StringComparison.Ordinal))
                {
                    slot = existing;
                    break;
                }
            }

            if (slot is null)
            {
                slot = new SplitBarSlot(seg);
                slot.Share.Jump(0.0);
                slot.IsHidden = _hiddenIds.Contains(seg.Id);
            }
            else
            {
                if (!string.Equals(slot.Segment.Label, seg.Label, StringComparison.Ordinal))
                {
                    slot.ResetMeasures();
                }
                slot.Segment = seg;
                slot.IsHidden = _hiddenIds.Contains(seg.Id);
            }

            slot.ColorIndex = _keptScratch.Count;
            _keptScratch.Add(slot);
        }

        // Preserve leaving slots right after the slot they followed so removed parts shrink in place!
        _resultScratch.Clear();
        for (int i = 0; i < _keptScratch.Count; i++)
        {
            _resultScratch.Add(_keptScratch[i]);
        }

        int insertAt = 0;
        for (int i = 0; i < _slots.Count; i++)
        {
            var slot = _slots[i];
            int keptPos = _resultScratch.IndexOf(slot);
            if (keptPos >= 0)
            {
                insertAt = keptPos + 1;
                continue;
            }
            if (!slot.IsLeaving)
            {
                slot.IsLeaving = true;
            }
            if (animate)
            {
                _resultScratch.Insert(insertAt++, slot);
            }
        }

        _slots.Clear();
        for (int i = 0; i < _resultScratch.Count; i++)
        {
            _slots.Add(_resultScratch[i]);
        }

        EnsureScratchCapacity(_slots.Count);
        Retarget(measurer, fullMotion);
    }

    public void OnBarWidthChanged(double width, bool first, ISplitBarTextMeasurer measurer, bool fullMotion)
    {
        if (width <= 1.0) return;
        if (!first && Math.Abs(width - _barWidth) <= 0.25) return;
        _barWidth = width;
        if (_slots.Count == 0) return;
        _settling = first;
        try
        {
            Retarget(measurer, fullMotion);
        }
        finally
        {
            _settling = false;
        }
    }

    public void ResetTextMeasurements(ISplitBarTextMeasurer measurer, bool fullMotion, bool instant)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            _slots[i].ResetMeasures();
        }
        if (_slots.Count == 0) return;
        _settling = instant;
        try
        {
            Retarget(measurer, fullMotion);
        }
        finally
        {
            _settling = false;
        }
    }

    public bool SetHighlightedIndex(int index, bool fromKeyboard, ISplitBarTextMeasurer measurer, bool fullMotion)
    {
        int count = VisibleSlotCount;
        int normalized = index >= 0 && index < count && SlotAt(index) is { IsHidden: false } ? index : -1;
        if (_highlightedIndex == normalized)
        {
            if (normalized >= 0)
            {
                _keyboardHighlight = fromKeyboard;
            }
            return false;
        }
        _highlightedIndex = normalized;
        _keyboardHighlight = normalized >= 0 && fromKeyboard;
        if (fromKeyboard && normalized >= 0)
        {
            _keyboardAnchor = -1;
            Announce(Describe(normalized));
        }
        Retarget(measurer, fullMotion);
        return true;
    }

    public bool Toggle(int index, ISplitBarTextMeasurer measurer, bool fullMotion, out SplitBarSegment? toggledSegment, out bool newHidden, out bool refused)
    {
        toggledSegment = null;
        newHidden = false;
        refused = false;
        var slot = SlotAt(index);
        if (slot is null) return false;

        if (!slot.IsHidden && OnCount() <= 1)
        {
            refused = true;
            Refuse(slot, fullMotion);
            return false;
        }

        bool hide = !slot.IsHidden;
        slot.IsHidden = hide;
        if (hide)
        {
            _hiddenIds.Add(slot.Segment.Id);
            if (_highlightedIndex == index)
            {
                _highlightedIndex = -1;
            }
        }
        else
        {
            _hiddenIds.Remove(slot.Segment.Id);
        }

        toggledSegment = slot.Segment;
        newHidden = hide;
        Announce($"{slot.Segment.Label} {(hide ? "hidden" : "shown")}.");
        Retarget(measurer, fullMotion);
        return true;
    }

    public void SetKeyboardAnchor(int index) => _keyboardAnchor = index;

    public int StepKeyboard(int direction, bool fromEnd)
    {
        int count = VisibleSlotCount;
        if (count == 0) return -1;
        int from = _highlightedIndex < 0 ? _keyboardAnchor : _highlightedIndex;
        bool startFromEnd = fromEnd || (_highlightedIndex < 0 && _keyboardAnchor < 0);
        int at = startFromEnd ? (direction > 0 ? -1 : count) : from;
        for (int n = 0; n < count; n++)
        {
            at = ((at + direction) % count + count) % count;
            if (SlotAt(at) is { IsHidden: false })
            {
                return at;
            }
        }
        return -1;
    }

    public void Retarget(ISplitBarTextMeasurer measurer, bool fullMotion)
    {
        double sum = 0.0;
        for (int i = 0; i < _slots.Count; i++)
        {
            var s = _slots[i];
            if (!s.IsLeaving && !s.IsHidden)
            {
                sum += Math.Max(0.0, s.Segment.Value);
            }
        }
        _sum = sum;
        double total = Total;
        _scale = double.IsFinite(total) && total > sum ? total : sum;
        _remainder = _scale > 0.0 ? Math.Max(0.0, 1.0 - sum / _scale) : 0.0;

        for (int i = 0; i < _slots.Count; i++)
        {
            var s = _slots[i];
            s.BaseShare = s.IsLeaving || s.IsHidden || _scale <= 0.0
                ? 0.0
                : Math.Max(0.0, s.Segment.Value) / _scale;
            s.TargetShare = s.BaseShare;
        }

        int visibleCount = VisibleSlotCount;
        if (_highlightedIndex >= visibleCount || (SlotAt(_highlightedIndex) is { IsHidden: true }))
        {
            _highlightedIndex = -1;
        }

        var highlighted = HighlightedSlot();
        double width = _barWidth;
        if (highlighted is not null && width > 0.0 && highlighted.BaseShare < 1.0)
        {
            // Exact TKCode.Arc hover widening physics: +4.5% minimum boost or enough to show its own label,
            // with all other parts giving way proportionally so the bar stays at 100%.
            double nameW = MeasureName(highlighted, measurer);
            double shareW = measurer.MeasureLabelShare(FormatShare(highlighted.BaseShare));
            double label = nameW + SplitBarTokens.LabelNameGap + shareW;
            double fit = (label + SplitBarTokens.LabelFitPadding + 2.0 * SplitBarTokens.SegmentGap + 1.0) / width;
            double grown = Math.Min(Math.Max(highlighted.BaseShare + SplitBarTokens.HighlightGrow, fit), 1.0);
            double rest = (1.0 - grown) / (1.0 - highlighted.BaseShare);
            for (int i = 0; i < _slots.Count; i++)
            {
                var s = _slots[i];
                s.TargetShare = ReferenceEquals(s, highlighted) ? grown : s.BaseShare * rest;
            }
        }

        bool animate = !_settling && _primed && fullMotion;
        PlaceLabels(width, measurer, animate);

        for (int i = 0; i < _slots.Count; i++)
        {
            var s = _slots[i];
            if (animate)
            {
                s.Share.Spring(s.TargetShare, _wall, SplitBarMotionSpecs.EdgeSpring);
            }
            else
            {
                s.Share.Jump(s.TargetShare);
            }
        }

        if (!animate)
        {
            PruneLeavingSlots();
        }

        _primed = true;
        UpdateDimming(animate);
        UpdateRollingShares(animate);
        UpdateReadout(animate);
    }

    // ---- Label Fitting & 3-Pass Collision Avoidance -------------------------------------------

    private void PlaceLabels(double width, ISplitBarTextMeasurer measurer, bool animate)
    {
        if (width <= 0.0)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                slot.Mode = slot.IsLeaving || slot.IsHidden ? SplitBarLabelMode.None : SplitBarLabelMode.Share;
                SetLabelValues(slot, animate);
            }
            return;
        }

        double gap = SplitBarTokens.SegmentGap;
        double start = 0.0;
        int last = _slots.Count - 1;
        int laneCount = 0;
        EnsureScratchCapacity(_slots.Count);

        for (int i = 0; i < _slots.Count; i++)
        {
            var slot = _slots[i];
            double w = slot.TargetShare * width;
            if (slot.IsLeaving || slot.IsHidden || slot.BaseShare <= 0.0)
            {
                slot.Mode = SplitBarLabelMode.None;
            }
            else
            {
                double visible = w - (i == 0 ? 0.0 : gap * 0.5) - (i == last ? 0.0 : gap * 0.5);
                double shareW = measurer.MeasureLabelShare(FormatShare(slot.BaseShare));
                double nameW = MeasureName(slot, measurer);
                double padding = SplitBarTokens.LabelFitPadding + (i == last ? SplitBarTokens.LastLabelExtraWidth : 0.0);

                if (visible >= nameW + SplitBarTokens.LabelNameGap + shareW + padding)
                {
                    slot.Mode = SplitBarLabelMode.Full;
                }
                else if (visible >= shareW + SplitBarTokens.LabelFitPadding)
                {
                    slot.Mode = SplitBarLabelMode.Share;
                }
                else
                {
                    slot.Mode = SplitBarLabelMode.Lane;
                    double laneW = nameW + SplitBarTokens.LaneNameGap + shareW;
                    slot.LaneWidth = laneW;
                    _laneScratch[laneCount++] = (slot, start + w * 0.5, laneW);
                }
            }
            start += w;
        }

        if (laneCount > 0)
        {
            double right = width - SplitBarTokens.LaneEdgeInset;
            double labelGap = SplitBarTokens.LaneLabelGap;
            if (laneCount > 1)
            {
                double totalW = 0.0;
                for (int i = 0; i < laneCount; i++)
                {
                    totalW += _laneScratch[i].Width;
                }
                labelGap = Math.Clamp((right - totalW) / (laneCount - 1), labelGap * 0.25, labelGap);
            }

            // Pass 1: center under segment, push right to avoid overlap
            for (int i = 0; i < laneCount; i++)
            {
                double x = _laneScratch[i].Center - _laneScratch[i].Width * 0.5;
                if (i > 0)
                {
                    x = Math.Max(x, _laneXs[i - 1] + _laneScratch[i - 1].Width + labelGap);
                }
                _laneXs[i] = Math.Max(0.0, x);
            }

            // Pass 2: pull left from right edge
            for (int i = laneCount - 1; i >= 0; i--)
            {
                double limit = i == laneCount - 1
                    ? right - _laneScratch[i].Width
                    : _laneXs[i + 1] - labelGap - _laneScratch[i].Width;
                _laneXs[i] = Math.Min(_laneXs[i], limit);
            }

            // Pass 3: enforce left edge and minimum gap
            for (int i = 0; i < laneCount; i++)
            {
                _laneXs[i] = Math.Max(_laneXs[i], i == 0 ? 0.0 : _laneXs[i - 1] + _laneScratch[i - 1].Width + labelGap);
            }

            for (int i = 0; i < laneCount; i++)
            {
                var slot = _laneScratch[i].Slot;
                if (!slot.IsOutside || !animate)
                {
                    slot.OutsideX.Jump(_laneXs[i]);
                }
                else
                {
                    slot.OutsideX.Spring(_laneXs[i], _wall, SplitBarMotionSpecs.EdgeSpring);
                }
            }
        }

        for (int i = 0; i < _slots.Count; i++)
        {
            SetLabelValues(_slots[i], animate);
        }

        int laneTarget = laneCount > 0 ? (int)Math.Round(SplitBarTokens.LaneHeight) : 0;
        if (laneTarget != _laneTarget || !animate)
        {
            _laneTarget = laneTarget;
            if (animate)
            {
                _lane.Spring(laneTarget, _wall, SplitBarMotionSpecs.LaneSpring);
            }
            else
            {
                _lane.Jump(laneTarget);
            }
        }
    }

    private void SetLabelValues(SplitBarSlot slot, bool animate)
    {
        double name = slot.Mode == SplitBarLabelMode.Full ? 1.0 : 0.0;
        double inside = slot.Mode is SplitBarLabelMode.Full or SplitBarLabelMode.Share ? 1.0 : 0.0;
        double outside = slot.Mode == SplitBarLabelMode.Lane ? 1.0 : 0.0;
        slot.IsOutside = outside > 0.0;

        if (animate)
        {
            if (Math.Abs(slot.NameOpen.Target - name) > 1e-6)
            {
                slot.NameOpen.Spring(name, _wall, SplitBarMotionSpecs.NameSpring);
            }
            if (Math.Abs(slot.Inside.Target - inside) > 1e-6)
            {
                slot.Inside.Tween(inside, _wall, SplitBarMotionSpecs.FadeSeconds, SplitBarEase.Standard);
            }
            if (Math.Abs(slot.Outside.Target - outside) > 1e-6)
            {
                slot.Outside.Tween(outside, _wall, SplitBarMotionSpecs.FadeSeconds, SplitBarEase.Standard);
            }
        }
        else
        {
            slot.NameOpen.Jump(name);
            slot.Inside.Jump(inside);
            slot.Outside.Jump(outside);
        }
    }

    private void UpdateDimming(bool animate)
    {
        var highlighted = HighlightedSlot();
        for (int i = 0; i < _slots.Count; i++)
        {
            var slot = _slots[i];
            double dim = highlighted is not null && !ReferenceEquals(slot, highlighted) ? 1.0 : 0.0;
            double fill = ReferenceEquals(slot, highlighted) ? 1.0 : 0.0;
            if (animate)
            {
                if (Math.Abs(slot.Dim.Target - dim) > 1e-6)
                {
                    slot.Dim.Tween(dim, _wall, SplitBarMotionSpecs.DimSeconds, SplitBarEase.Standard);
                }
                if (Math.Abs(slot.Fill.Target - fill) > 1e-6)
                {
                    slot.Fill.Tween(fill, _wall, SplitBarMotionSpecs.FillSeconds, SplitBarEase.Standard);
                }
            }
            else
            {
                slot.Dim.Jump(dim);
                slot.Fill.Jump(fill);
            }
        }
    }

    private void UpdateRollingShares(bool animate)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            var slot = _slots[i];
            double sharePct = Math.Round(slot.BaseShare * 1000.0) / 10.0;
            string formatted = FormatShare(slot.BaseShare);
            slot.InsideShare.Set(formatted, sharePct, _wall, animate);
            slot.LaneShare.Set(formatted, sharePct, _wall, animate);
        }
    }

    public void UpdateReadout(bool animate)
    {
        string sumText = FormatValue(_sum);
        _sumRoll.Set(sumText, _sum, _wall, animate);

        var highlighted = HighlightedSlot();
        if (!ReferenceEquals(highlighted, _readoutSlot))
        {
            int next = highlighted is null ? 0 : (_currentReadoutLine == 1 ? 2 : 1);
            if (highlighted is not null)
            {
                PopulateSegmentReadoutLine(_segmentLines[next - 1], highlighted, instant: true);
            }
            SwitchReadoutLine(next, animate);
            _readoutSlot = highlighted;
        }
        else if (highlighted is not null && _currentReadoutLine > 0)
        {
            PopulateSegmentReadoutLine(_segmentLines[_currentReadoutLine - 1], highlighted, instant: !animate);
        }

        if (highlighted is not null)
        {
            string share = FormatShare(highlighted.BaseShare);
            string val = FormatWithUnit(Math.Max(0.0, highlighted.Segment.Value));
            ReadoutSummaryText = $"{highlighted.Segment.Label} {share} {val}";
        }
        else
        {
            string ofTotal = double.IsFinite(Total) && Total > 0.0 ? " of " + FormatValue(Total) : string.Empty;
            string unitPart = string.IsNullOrEmpty(Unit) ? string.Empty : " " + Unit;
            ReadoutSummaryText = $"{TotalLabel} {sumText}{ofTotal}{unitPart}".Trim();
        }
    }

    private void PopulateSegmentReadoutLine(SplitBarReadoutSegmentState line, SplitBarSlot slot, bool instant)
    {
        line.Label = slot.Segment.Label ?? string.Empty;
        line.ColorIndex = slot.ColorIndex;
        line.ExplicitColor = slot.Segment.Color;
        double sharePct = Math.Round(slot.BaseShare * 1000.0) / 10.0;
        double rawVal = Math.Max(0.0, slot.Segment.Value);
        line.ShareValue = sharePct;
        line.RawValue = rawVal;
        line.ShareRoll.Set(FormatShare(slot.BaseShare), sharePct, _wall, !instant);
        line.ValueRoll.Set(FormatWithUnit(rawVal), rawVal, _wall, !instant);
    }

    private void SwitchReadoutLine(int next, bool animate)
    {
        int previous = _currentReadoutLine;
        _currentReadoutLine = next;
        if (previous == next) return;

        if (animate)
        {
            _lineOpacity[previous].Tween(0.0, _wall, SplitBarMotionSpecs.ReadoutExitSeconds, SplitBarEase.Linear);
            _lineY[previous].Tween(-SplitBarMotionSpecs.ReadoutTravel, _wall, SplitBarMotionSpecs.ReadoutExitSeconds, SplitBarEase.Linear);
            _lineBlur[previous].Tween(SplitBarMotionSpecs.ReadoutBlur, _wall, SplitBarMotionSpecs.ReadoutExitSeconds, SplitBarEase.Linear);

            _lineOpacity[next].Jump(0.0);
            _lineY[next].Jump(SplitBarMotionSpecs.ReadoutTravel);
            _lineBlur[next].Jump(SplitBarMotionSpecs.ReadoutBlur);

            _lineOpacity[next].Tween(1.0, _wall, SplitBarMotionSpecs.ReadoutFadeSeconds, SplitBarEase.InOut);
            _lineY[next].Tween(0.0, _wall, SplitBarMotionSpecs.ReadoutEnterSeconds, SplitBarEase.Standard);
            _lineBlur[next].Tween(0.0, _wall, SplitBarMotionSpecs.ReadoutEnterSeconds, SplitBarEase.Standard);
        }
        else
        {
            for (int i = 0; i < 3; i++)
            {
                _lineOpacity[i].Jump(i == next ? 1.0 : 0.0);
                _lineY[i].Jump(0.0);
                _lineBlur[i].Jump(0.0);
            }
        }
    }

    // ---- Frame Tick & Settle ------------------------------------------------------------------

    public bool Step(double dt, bool fullMotion, out bool shakesChanged)
    {
        _wall += dt;
        shakesChanged = false;

        if (!fullMotion)
        {
            SettleAll(out shakesChanged);
            PruneLeavingSlots();
            return false;
        }

        double[] keys = SplitBarMotionSpecs.ShakeKeyframes;
        for (int i = 0; i < _slots.Count; i++)
        {
            var slot = _slots[i];
            if (!slot.IsShaking) continue;
            shakesChanged = true;
            double t = (_wall - slot.ShakeStart) / SplitBarMotionSpecs.ShakeSeconds;
            if (t >= 1.0)
            {
                slot.IsShaking = false;
                slot.ShakeOffset = 0.0;
            }
            else
            {
                double scaled = Math.Max(0.0, t) * (keys.Length - 1);
                int k = Math.Min((int)scaled, keys.Length - 2);
                double p = SplitBarMotionSpecs.Ease(SplitBarEase.InOut, scaled - k);
                slot.ShakeOffset = keys[k] + (keys[k + 1] - keys[k]) * p;
            }
        }

        bool moving = IsMoving;
        if (!moving)
        {
            PruneLeavingSlots();
        }
        return moving;
    }

    public void SettleAll(out bool shakesCleared)
    {
        shakesCleared = false;
        for (int i = 0; i < _slots.Count; i++)
        {
            var s = _slots[i];
            s.Share.Jump(s.Share.Target);
            s.Dim.Jump(s.Dim.Target);
            s.Fill.Jump(s.Fill.Target);
            s.NameOpen.Jump(s.NameOpen.Target);
            s.Inside.Jump(s.Inside.Target);
            s.Outside.Jump(s.Outside.Target);
            s.OutsideX.Jump(s.OutsideX.Target);
            s.InsideShare.Settle();
            s.LaneShare.Settle();
            if (s.IsShaking)
            {
                s.IsShaking = false;
                s.ShakeOffset = 0.0;
                shakesCleared = true;
            }
        }
        _lane.Jump(_lane.Target);
        _sumRoll.Settle();
        for (int i = 0; i < 3; i++)
        {
            _lineOpacity[i].Jump(_lineOpacity[i].Target);
            _lineY[i].Jump(_lineY[i].Target);
            _lineBlur[i].Jump(_lineBlur[i].Target);
        }
        _segmentLines[0].ShareRoll.Settle();
        _segmentLines[0].ValueRoll.Settle();
        _segmentLines[1].ShareRoll.Settle();
        _segmentLines[1].ValueRoll.Settle();
    }

    // ---- Track Geometry & Hit Testing (ZERO Allocations) --------------------------------------

    public static Rect GetBarRect(double width)
        => new(0f, (float)SplitBarTokens.HighlightLift, (float)Math.Max(0.0, width), (float)SplitBarTokens.BarHeight);

    public double ComputeTrackTotalHeight()
    {
        double lane = LaneHeight;
        return SplitBarTokens.BarHeight + 2.0 * SplitBarTokens.HighlightLift
            + SplitBarTokens.SectionGap + Math.Max(0.0, lane - SplitBarTokens.SectionGap);
    }

    public void ComputeLayout(Rect barRect)
    {
        int n = _slots.Count;
        EnsureScratchCapacity(n);

        double total = 0.0;
        for (int i = 0; i < n; i++)
        {
            total += Math.Max(0.0, _slots[i].Share.Value(_wall));
        }

        // Clamp overshooting spring sum so the last part never spills past the track right edge
        double scale = total > 1.0 ? barRect.Width / total : barRect.Width;
        double x = barRect.X;
        int visibleOut = 0;
        for (int i = 0; i < n; i++)
        {
            double w = Math.Max(0.0, _slots[i].Share.Value(_wall)) * scale;
            _starts[i] = x;
            _widths[i] = w;
            if (!_slots[i].IsLeaving)
            {
                _partRects[visibleOut++] = GetVisibleRect(i, n, x, w, barRect);
            }
            x += w;
        }
        _partRectCount = visibleOut;
    }

    public static Rect GetVisibleRect(int index, int count, double start, double width, Rect barRect)
    {
        double half = SplitBarTokens.SegmentGap * 0.5;
        double left = start + (index == 0 ? 0.0 : half);
        double right = start + width - (index == count - 1 ? 0.0 : half);
        return new Rect((float)left, barRect.Y, (float)Math.Max(0.0, right - left), barRect.Height);
    }

    public ReadOnlySpan<Rect> GetPartRects(double width)
    {
        ComputeLayout(GetBarRect(width));
        return _partRects.AsSpan(0, _partRectCount);
    }

    public int HitTest(double x, double y, double width)
    {
        if (y < 0.0 || y > SplitBarTokens.BarHeight + 2.0 * SplitBarTokens.HighlightLift)
        {
            return -1;
        }
        var rects = GetPartRects(width);
        double half = SplitBarTokens.SegmentGap * 0.5;
        for (int i = 0; i < rects.Length; i++)
        {
            var r = rects[i];
            if (r.Width > 0f && x >= r.Left - half && x <= r.Right + half && SlotAt(i) is { IsHidden: false })
            {
                return i;
            }
        }
        return -1;
    }

    // ---- Internal Helpers ---------------------------------------------------------------------

    private int OnCount()
    {
        int count = 0;
        for (int i = 0; i < _slots.Count; i++)
        {
            var s = _slots[i];
            if (!s.IsLeaving && !s.IsHidden) count++;
        }
        return count;
    }

    private void Refuse(SplitBarSlot slot, bool fullMotion)
    {
        Announce($"{slot.Segment.Label} is the only share shown, so it stays on.");
        if (fullMotion)
        {
            slot.ShakeStart = _wall;
            slot.IsShaking = true;
        }
    }

    private void Announce(string message)
    {
        LastAnnouncement = string.Equals(LastAnnouncement, message, StringComparison.Ordinal)
            ? message + " "
            : message;
    }

    private double MeasureName(SplitBarSlot slot, ISplitBarTextMeasurer measurer)
    {
        string label = slot.Segment.Label ?? string.Empty;
        if (double.IsNaN(slot.NameWidth) || !string.Equals(slot.MeasuredLabel, label, StringComparison.Ordinal))
        {
            slot.NameWidth = measurer.MeasureLabelName(label);
            slot.MeasuredLabel = label;
        }
        return slot.NameWidth;
    }

    private void PruneLeavingSlots()
    {
        for (int i = _slots.Count - 1; i >= 0; i--)
        {
            if (_slots[i].IsLeaving)
            {
                _slots.RemoveAt(i);
            }
        }
    }

    private void EnsureScratchCapacity(int count)
    {
        if (_starts.Length < count)
        {
            int cap = Math.Max(count, _starts.Length * 2);
            _starts = new double[cap];
            _widths = new double[cap];
            _partRects = new Rect[cap];
            _laneScratch = new (SplitBarSlot, double, double)[cap];
            _laneXs = new double[cap];
        }
    }
}
