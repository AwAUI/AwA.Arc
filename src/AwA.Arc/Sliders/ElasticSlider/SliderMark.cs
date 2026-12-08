using System.Globalization;

namespace AwA.Arc;

/// <summary>
/// A mark on an <see cref="ElasticSlider"/> track. A mark without a label draws a detent tick; a mark with a
/// <see cref="Label"/> also prints it under the track, and clicking the label moves the thumb there. On an elastic
/// slider, marks act as magnetic detents the dragged thumb clicks into within 7 px.
/// </summary>
public sealed class SliderMark
{
    public SliderMark()
    {
    }

    public SliderMark(double value, string? label = null)
    {
        Value = value;
        Label = label;
    }

    /// <summary>Where the mark sits, in the slider's value units.</summary>
    public double Value { get; set; }

    /// <summary>Text printed under the track; when null or empty, the mark renders as a bare tick.</summary>
    public string? Label { get; set; }

    /// <summary>A bare number creates an unlabeled detent tick.</summary>
    public static implicit operator SliderMark(double value) => new(value);

    public override string ToString() => Label ?? Value.ToString(CultureInfo.InvariantCulture);
}
