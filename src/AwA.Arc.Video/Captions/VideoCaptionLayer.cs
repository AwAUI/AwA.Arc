using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Video;

/// <summary>Overlay component rendering active <see cref="VideoCue"/> subtitles/captions over a video surface.</summary>
public sealed partial class VideoCaptionLayer : Component
{
    public IReadOnlyList<VideoCue>? ActiveCues { get; set; }
    public double FontScale { get; set; } = 1.0;
    public double BackgroundOpacity { get; set; } = 0.78;
    public string? Class { get; set; }

    protected override Node Build()
    {
        var cues = ActiveCues;
        if (cues is null || cues.Count == 0)
        {
            var empty = new Div { Class = "pointer-events-none hidden" };
            empty.Attributes["data-slot"] = "arc-video-captions";
            return empty;
        }

        double scale = Math.Clamp(FontScale, 0.7, 2.0);
        double bgOpacity = Math.Clamp(BackgroundOpacity, 0.0, 1.0);
        double fontPx = Math.Round(14.0 * scale);
        var boxes = new NodeList(cues.Count);

        foreach (var cue in cues)
        {
            string alignClass = cue.Align switch
            {
                VideoCueAlign.Start or VideoCueAlign.Left => "text-left self-start",
                VideoCueAlign.End or VideoCueAlign.Right => "text-right self-end",
                _ => "text-center self-center",
            };

            var runNodes = new NodeList();
            if (cue.Runs.Count > 0)
            {
                foreach (var run in cue.Runs)
                {
                    string runClass = string.Empty;
                    if (run.IsBold) runClass += " font-bold";
                    if (run.IsItalic) runClass += " italic";
                    if (run.IsUnderline) runClass += " underline";
                    runNodes.Add(new Span { Class = runClass.Trim(), Children = [new UIText(run.Text)] });
                }
            }
            else
            {
                runNodes.Add(new UIText(cue.Text));
            }

            var cueBox = new Div
            {
                Class = "max-w-[85%] rounded-control px-3 py-1.5 text-white shadow-sm " + alignClass,
                Style = string.Format(
                    CultureInfo.InvariantCulture,
                    "font-size: {0:0}px; line-height: 1.35; background-color: rgba(0, 0, 0, {1:0.##});",
                    fontPx, bgOpacity),
                Children = runNodes,
            };
            cueBox.Attributes["data-slot"] = "arc-video-cue";
            boxes.Add(cueBox);
        }

        var layer = new Div
        {
            Class = "pointer-events-none absolute inset-x-4 bottom-4 flex flex-col items-center gap-1.5 " + (Class ?? string.Empty),
            Children = boxes,
        };
        layer.Attributes["data-slot"] = "arc-video-captions";
        return layer;
    }
}
