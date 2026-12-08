using System;
using System.Globalization;
using AwAUI.Tailwind;
using AwAUI.UI;

namespace AwA.Arc.A2UI;

/// <summary>Axis orientation of an <see cref="A2UIFlexPanel"/>.</summary>
public enum A2UIOrientation
{
    Horizontal,
    Vertical,
}

/// <summary>Main-axis distribution of an A2UI Row or Column.</summary>
public enum A2UIJustify
{
    Start,
    Center,
    End,
    SpaceBetween,
    SpaceAround,
    SpaceEvenly,
    Stretch,
}

/// <summary>Cross-axis alignment of an A2UI Row or Column.</summary>
public enum A2UIAlign
{
    Start,
    Center,
    End,
    Stretch,
}

/// <summary>
/// Flex layout panel for A2UI Row, Column and List: arranges children along a main axis with gap,
/// CSS-like <see cref="Justify"/>, <see cref="Align"/>, and child weight (flex-grow) support.
/// </summary>
public sealed partial class A2UIFlexPanel : Component
{
    public A2UIOrientation Orientation { get; set; } = A2UIOrientation.Vertical;
    public double Gap { get; set; } = 8.0;
    public A2UIJustify Justify { get; set; } = A2UIJustify.Start;
    public A2UIAlign Align { get; set; } = A2UIAlign.Stretch;
    public bool Wrap { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }

    public static A2UIJustify ParseJustify(string? value) => value switch
    {
        "center" => A2UIJustify.Center,
        "end" => A2UIJustify.End,
        "spaceBetween" => A2UIJustify.SpaceBetween,
        "spaceAround" => A2UIJustify.SpaceAround,
        "spaceEvenly" => A2UIJustify.SpaceEvenly,
        "stretch" => A2UIJustify.Stretch,
        _ => A2UIJustify.Start,
    };

    public static A2UIAlign ParseAlign(string? value) => value switch
    {
        "start" => A2UIAlign.Start,
        "center" => A2UIAlign.Center,
        "end" => A2UIAlign.End,
        _ => A2UIAlign.Stretch,
    };

    protected override Node Build()
    {
        string dirClass = Orientation == A2UIOrientation.Horizontal ? "flex-row" : "flex-col";
        string justifyClass = Justify switch
        {
            A2UIJustify.Center => "justify-center",
            A2UIJustify.End => "justify-end",
            A2UIJustify.SpaceBetween => "justify-between",
            A2UIJustify.SpaceAround => "justify-around",
            A2UIJustify.SpaceEvenly => "justify-evenly",
            A2UIJustify.Stretch => "justify-stretch",
            _ => "justify-start",
        };
        string alignClass = Align switch
        {
            A2UIAlign.Start => "items-start",
            A2UIAlign.Center => "items-center",
            A2UIAlign.End => "items-end",
            _ => "items-stretch",
        };
        string wrapClass = Wrap ? "flex-wrap" : "";

        double gap = double.IsFinite(Gap) && Gap >= 0 ? Gap : 8.0;
        var root = new Div
        {
            Class = TailwindMerge.Cn("flex min-w-0", dirClass, justifyClass, alignClass, wrapClass, Class),
            Style = string.Format(CultureInfo.InvariantCulture, "gap: {0:0.##}px;", gap),
            Children = Children ?? new NodeList(),
        };
        root.Attributes["data-slot"] = "a2ui-flex-panel";
        root.Attributes["data-orientation"] = Orientation == A2UIOrientation.Horizontal ? "horizontal" : "vertical";
        return root;
    }
}
