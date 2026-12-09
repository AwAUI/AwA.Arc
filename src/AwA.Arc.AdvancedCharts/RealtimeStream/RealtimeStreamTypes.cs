using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.AdvancedCharts;

/// <summary>Backwards-compatible timestamped reading inside <see cref="RealtimeStream"/>.</summary>
public readonly record struct StreamPoint(
    double TimeMs,
    double Value,
    string? Anomaly = null);

/// <summary>One reading of a <see cref="RealtimeStream"/> (official Arc API).</summary>
public sealed class RealtimeStreamPoint
{
    /// <summary>Creates an empty reading.</summary>
    public RealtimeStreamPoint()
    {
    }

    /// <summary>Creates a reading.</summary>
    public RealtimeStreamPoint(DateTimeOffset time, double value, string? anomaly = null)
    {
        Time = time;
        Value = value;
        Anomaly = anomaly;
    }

    /// <summary>When the reading was taken. Readings arrive in ascending time.</summary>
    public DateTimeOffset Time { get; set; }

    /// <summary>The measured value.</summary>
    public double Value { get; set; }

    /// <summary>Set when your system flagged this reading: the text of its marker. The chart does not detect anomalies itself.</summary>
    public string? Anomaly { get; set; }
}

/// <summary>Optional additional telemetry series overlaid on a <see cref="RealtimeStream"/>.</summary>
public sealed class RealtimeStreamSeries
{
    public RealtimeStreamSeries(string key, string label, IEnumerable<RealtimeStreamPoint>? points = null, Color? color = null)
    {
        Key = key ?? throw new ArgumentNullException(nameof(key));
        Label = label ?? key;
        Points = points;
        Color = color;
    }

    public string Key { get; }
    public string Label { get; }
    public IEnumerable<RealtimeStreamPoint>? Points { get; set; }
    public Color? Color { get; set; }
}

/// <summary>What made a <see cref="RealtimeStream"/> hold still or carry on.</summary>
public enum RealtimeStreamHoldReason
{
    /// <summary><see cref="RealtimeStream.IsPaused"/> changed: the status button, Space or Enter, or your own code.</summary>
    Request,

    /// <summary>The pointer entered or left the plot, or a touch started or ended.</summary>
    Pointer,

    /// <summary>The keyboard moved into or out of the plot, or Escape was pressed.</summary>
    Keyboard,
}

/// <summary>Arguments of <see cref="RealtimeStream.PausedChanged"/>.</summary>
public sealed class RealtimeStreamPausedChangedEventArgs : EventArgs
{
    internal RealtimeStreamPausedChangedEventArgs(bool isPaused, RealtimeStreamHoldReason reason)
    {
        IsPaused = isPaused;
        Reason = reason;
    }

    /// <summary>True when the view now holds still, for whatever reason; false when it follows the feed again.</summary>
    public bool IsPaused { get; }

    /// <summary>What caused this change.</summary>
    public RealtimeStreamHoldReason Reason { get; }
}

/// <summary>A reading flagged as an anomaly with its pop animation progress.</summary>
internal sealed class RealtimeStreamMarker
{
    public RealtimeStreamMarker(long sequence, double progress)
    {
        Sequence = sequence;
        Progress = progress;
    }

    /// <summary>The reading, counted from the first since the last clear (see <see cref="RealtimeStreamBuffer.Dropped"/>).</summary>
    public long Sequence { get; }

    /// <summary>How far the pop has come, 0 to 1.</summary>
    public double Progress { get; set; }
}
