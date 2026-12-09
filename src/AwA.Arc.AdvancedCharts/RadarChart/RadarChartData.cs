using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.AdvancedCharts;

/// <summary>How the concentric guide rings of a <see cref="RadarChart"/> are drawn.</summary>
public enum RadarGridShape
{
    /// <summary>Concentric circles (official Arc default).</summary>
    Circle,

    /// <summary>Concentric polygons with one corner on each axis.</summary>
    Polygon,
}

/// <summary>One measure of a <see cref="RadarChart"/>; axes run clockwise from the top in the order given.</summary>
public sealed record RadarAxis(
    string Key,
    string Label,
    double? Maximum = null);

/// <summary>A value of a <see cref="RadarSeries"/> on one axis.</summary>
public sealed record RadarValue(
    string Axis,
    double Value);

/// <summary>
/// Data series plotted on an Arc Pro <see cref="RadarChart"/>: a closed profile with a value per axis.
/// Supports both legacy positional values (<c>new RadarSeries(id, label, [..])</c>) and official Arc
/// axis-keyed values (<c>new RadarSeries(key, label, dictionary)</c>).
/// </summary>
public sealed record RadarSeries(
    string Id,
    string Label,
    IReadOnlyList<double> Values,
    Color? Color = null)
{
    /// <summary>Optional axis-keyed values map (used when constructed from key-value pairs).</summary>
    public IReadOnlyDictionary<string, double>? AxisValues { get; init; }

    /// <summary>Official Arc alias for <see cref="Id"/>: stable identity preserved across dataset morphs.</summary>
    public string Key => Id;

    /// <summary>Creates a series from values keyed by axis key (official Arc constructor).</summary>
    public RadarSeries(
        string key,
        string label,
        IEnumerable<KeyValuePair<string, double>> values,
        Color? color = null)
        : this(key, label, Array.Empty<double>(), color)
    {
        var map = new Dictionary<string, double>(StringComparer.Ordinal);
        if (values is not null)
        {
            foreach (var (axis, value) in values)
            {
                map[axis] = value;
            }
        }
        AxisValues = map;
    }

    /// <summary>Creates a series from <see cref="RadarValue"/> entries.</summary>
    public RadarSeries(
        string key,
        string label,
        IEnumerable<RadarValue> values,
        Color? color = null)
        : this(key, label, Array.Empty<double>(), color)
    {
        var map = new Dictionary<string, double>(StringComparer.Ordinal);
        if (values is not null)
        {
            foreach (var item in values)
            {
                if (item is not null)
                {
                    map[item.Axis] = item.Value;
                }
            }
        }
        AxisValues = map;
    }

    /// <summary>Returns the raw value on the given axis (or <see cref="double.NaN"/> when missing).</summary>
    public double ValueOf(string axisKey, int axisIndex = -1)
    {
        if (AxisValues is not null)
        {
            return AxisValues.TryGetValue(axisKey, out double v) ? v : double.NaN;
        }
        if (axisIndex >= 0 && Values is not null && axisIndex < Values.Count)
        {
            return Values[axisIndex];
        }
        return double.NaN;
    }
}

/// <summary>Arguments raised when the active reading axis of a <see cref="RadarChart"/> changes.</summary>
public sealed class RadarChartActiveAxisChangedEventArgs : EventArgs
{
    public RadarChartActiveAxisChangedEventArgs(string? key, RadarAxis? axis, int axisIndex)
    {
        Key = key;
        Axis = axis;
        AxisIndex = axisIndex;
    }

    /// <summary>Key of the axis being read, or null when the reading was cleared.</summary>
    public string? Key { get; }

    /// <summary>The axis being read, or null.</summary>
    public RadarAxis? Axis { get; }

    /// <summary>Zero-based index of the active axis, or -1 when cleared.</summary>
    public int AxisIndex { get; }
}

/// <summary>
/// One profile on screen: vertices in unit coordinates (the outer ring has radius 1) and a lazily cached
/// closed <see cref="VectorPath"/>. Morph frames update vertices in place and rebuild the path only when
/// center, radius, or vertices actually moved — zero allocations at rest.
/// </summary>
internal sealed class RadarChartShape
{
    private readonly Point[] _points;
    private VectorPath? _path;

    public RadarChartShape(RadarSeries series, int index, int axisCount)
    {
        Series = series;
        Index = index;
        FromX = new double[axisCount];
        FromY = new double[axisCount];
        ToX = new double[axisCount];
        ToY = new double[axisCount];
        NowX = new double[axisCount];
        NowY = new double[axisCount];
        Values = new double[axisCount];
        _points = new Point[axisCount];
    }

    public RadarSeries Series { get; }

    /// <summary>Position in series order: selects both series hue and line pattern.</summary>
    public int Index { get; }

    public double[] FromX { get; }
    public double[] FromY { get; }
    public double[] ToX { get; }
    public double[] ToY { get; }
    public double[] NowX { get; }
    public double[] NowY { get; }

    /// <summary>Raw values per axis (NaN when missing), used for tooltip and accessibility readings.</summary>
    public double[] Values { get; }

    public ReadOnlySpan<Point> ScreenPoints => _points;

    public VectorPath? Path => _points.Length >= 3 ? (_path ??= BuildPath()) : null;

    /// <summary>Moves screen points to the current unit vertices for a web at <paramref name="center"/>.</summary>
    public void Sync(Point center, double radius)
    {
        if (NowX.Length == 0)
        {
            return;
        }
        bool dirty = _path is null;
        for (int i = 0; i < _points.Length; i++)
        {
            var pt = new Point((float)(center.X + NowX[i] * radius), (float)(center.Y + NowY[i] * radius));
            if (_points[i] != pt)
            {
                _points[i] = pt;
                dirty = true;
            }
        }
        if (dirty)
        {
            _path = null;
        }
    }

    /// <summary>Advances unit vertices to <paramref name="t"/> between From and To (a spring may overshoot past 1).</summary>
    public void Advance(double t)
    {
        for (int i = 0; i < NowX.Length; i++)
        {
            NowX[i] = FromX[i] + (ToX[i] - FromX[i]) * t;
            NowY[i] = FromY[i] + (ToY[i] - FromY[i]) * t;
        }
    }

    private VectorPath BuildPath()
    {
        var pb = new PathBuilder();
        pb.MoveTo(_points[0]);
        for (int i = 1; i < _points.Length; i++)
        {
            pb.LineTo(_points[i]);
        }
        return pb.Close().ToPath();
    }
}
