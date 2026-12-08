using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using AwA.Arc.Motion;
using AwA.Arc.Primitives;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc;

/// <summary>
/// P16 PathMorph icon transition: geometrically interpolates aligned vector contours between two built-in
/// <see cref="ArcIcons"/> glyphs on <see cref="ArcSpring.Morph"/>, falling back to a smooth blur-scale swap
/// for custom <see cref="SvgDocument"/> inputs without raw path data.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "MotionValue is disposed in Component.OnUnmount.")]
public sealed partial class IconMorph : Component
{
    private readonly MotionValue _morph = new(0);
    private bool _initialized;
    private string? _cachedFromPath;
    private string? _cachedToPath;
    private List<ArcPathMorph.Contour>? _alignedFrom;
    private List<ArcPathMorph.Contour>? _alignedTo;

    public SvgDocument? Icon { get; set; }
    public SvgDocument? SecondaryIcon { get; set; }
    public bool IsToggled { get; set; }
    public ControlSize Size { get; set; } = ControlSize.Medium;
    public string? AriaLabel { get; set; }
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    public Action<PointerEvent>? OnClick { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _morph.Dispose();
        _alignedFrom = null;
        _alignedTo = null;
        _cachedFromPath = null;
        _cachedToPath = null;
    }

    protected override Node Build()
    {
        bool toggled = IsToggled;
        double target = toggled ? 1.0 : 0.0;
        var motionLevel = ArcThemeManager.MotionLevel;

        string? fromPath = ArcIcons.GetPathData(Icon);
        string? toPath = ArcIcons.GetPathData(SecondaryIcon);
        bool canMorph = !string.IsNullOrEmpty(fromPath) && !string.IsNullOrEmpty(toPath);

        UseEffect(() =>
        {
            if (!_initialized)
            {
                _initialized = true;
                _morph.Jump(target);
                return null;
            }

            if (motionLevel != ArcMotionLevel.Full || !canMorph)
            {
                _morph.Jump(target);
            }
            else
            {
                _morph.AnimateTo(Root?.Clock, target, ArcSpring.Morph);
            }
            return null;
        }, target, motionLevel, canMorph);

        double animated = _morph.Value;
        double t = _initialized ? animated : target;

        string boxSize = Size switch
        {
            ControlSize.Small => "size-4",
            ControlSize.Large => "size-6",
            _ => "size-5",
        };

        float pixelSize = Size switch
        {
            ControlSize.Small => 16f,
            ControlSize.Large => 24f,
            _ => 20f,
        };

        NodeList visualChildren;
        if (canMorph)
        {
            if (!string.Equals(_cachedFromPath, fromPath, StringComparison.Ordinal) ||
                !string.Equals(_cachedToPath, toPath, StringComparison.Ordinal))
            {
                _cachedFromPath = fromPath;
                _cachedToPath = toPath;
                var contoursA = ArcPathMorph.ParseAndResample(fromPath!);
                var contoursB = ArcPathMorph.ParseAndResample(toPath!);
                (_alignedFrom, _alignedTo) = ArcPathMorph.Align(contoursA, contoursB);
            }

            var tokens = ArcThemeManager.Tokens;
            var strokeColor = tokens.Foreground;
            float scale = pixelSize / 24f;
            var morphedPath = ArcPathMorph.InterpolateToPath(_alignedFrom!, _alignedTo!, t, scale);
            var stroke = new Stroke(1.75f * scale, StrokeCap.Round, StrokeJoin.Round);

            var surface = new PaintSurface((dc, _) =>
            {
                dc.StrokePath(morphedPath, strokeColor, stroke);
            })
            {
                Width = pixelSize,
                Height = pixelSize,
                Class = "shrink-0 pointer-events-none",
            };
            surface.Attributes["aria-hidden"] = "true";
            visualChildren = [surface];
        }
        else
        {
            string glyphSize = boxSize + " shrink-0 pointer-events-none";
            visualChildren = new NodeList();
            if (Icon is not null)
            {
                var primary = new Div
                {
                    Class = toggled
                        ? "absolute inset-0 flex items-center justify-center transition-all duration-200 opacity-0 scale-75 -rotate-45"
                        : "absolute inset-0 flex items-center justify-center transition-all duration-200 opacity-100 scale-100 rotate-0",
                    Style = toggled ? "filter: blur(2px);" : "filter: blur(0px);",
                    Children = [ArcParts.Glyph(Icon, glyphSize)],
                };
                primary.Attributes["aria-hidden"] = "true";
                visualChildren.Add(primary);
            }

            if (SecondaryIcon is not null)
            {
                var secondary = new Div
                {
                    Class = toggled
                        ? "absolute inset-0 flex items-center justify-center transition-all duration-200 opacity-100 scale-100 rotate-0"
                        : "absolute inset-0 flex items-center justify-center transition-all duration-200 opacity-0 scale-75 rotate-45",
                    Style = toggled ? "filter: blur(0px);" : "filter: blur(2px);",
                    Children = [ArcParts.Glyph(SecondaryIcon, glyphSize)],
                };
                secondary.Attributes["aria-hidden"] = "true";
                visualChildren.Add(secondary);
            }
        }

        if (OnClick is not null)
        {
            string buttonBox = Size switch
            {
                ControlSize.Small => "size-[var(--arc-control-sm)]",
                ControlSize.Large => "size-[var(--arc-control-lg)]",
                _ => "size-[var(--arc-control-md)]",
            };

            var button = ArcParts.Style(
                new UIButton
                {
                    Disabled = Disabled,
                    OnClick = OnClick,
                    Children =
                    [
                        new Div
                        {
                            Class = ArcParts.Cn("relative inline-flex items-center justify-center", boxSize),
                            Children = visualChildren,
                        },
                    ],
                },
                "arc-icon-morph",
                ArcParts.Cn(
                    "inline-flex shrink-0 items-center justify-center rounded-control text-foreground arc-press-96 outline-none cursor-pointer " +
                    "hover:bg-surface-muted focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background disabled:pointer-events-none disabled:opacity-45",
                    buttonBox),
                Class,
                Rest);
            button.Attributes["type"] = "button";
            button.Attributes["data-toggled"] = toggled ? "true" : "false";
            button.Attributes["aria-pressed"] = toggled ? "true" : "false";
            if (!string.IsNullOrEmpty(AriaLabel))
            {
                button.Attributes["aria-label"] ??= AriaLabel;
            }
            return button;
        }

        var container = ArcParts.Style(
            new Div { Children = visualChildren },
            "arc-icon-morph",
            ArcParts.Cn("relative inline-flex shrink-0 items-center justify-center", boxSize),
            Class,
            Rest);
        container.Attributes["data-toggled"] = toggled ? "true" : "false";
        if (!string.IsNullOrEmpty(AriaLabel))
        {
            container.Attributes["aria-label"] ??= AriaLabel;
        }
        return container;
    }
}
