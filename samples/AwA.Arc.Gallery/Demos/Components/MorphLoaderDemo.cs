using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class MorphLoaderDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-loaders",
            "MorphLoader",
            new SpecialDemoItem(
                "MorphLoader",
                "Four continuous strokes on a 24-unit grid driven by 28 critically damped springs: morphs smoothly between hopping Dots, breathing Bars, turning Ring, and tumbling Square, then folds with 35 ms stagger and a 1.14× pop into a Success check or Error cross.",
                static () => new MorphLoaderDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="MorphLoader"/> recreating all 5 official demos:
/// Preview, States, Sizes, In button, and Reduced motion.
/// </summary>
public sealed partial class MorphLoaderDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "A 72 px accent loader with custom labels (Saving / Saved / Couldn't save): switch between Dots, Bars, Ring, and Square at any time (even during a result), or trigger Resolve / Reject to see the 35 ms staggered fold, 1.14× pop, and 1.7 s auto-reset."),
        ("States", "Every loading variant and both result shapes at 32 px. The second row turns Tone off so the check and cross inherit the text foreground instead of taking Success and Danger tones."),
        ("Sizes", "The 24-unit grid scales cleanly to any Size: 16 to 32 px suit inline controls (at 16 px a 3-unit StrokeWidth matches 1.75 px icon strokes), while 48 px and up anchor empty states."),
        ("In button", "A decorative 18 px Ring loader inside a Secondary button that announces its own label: every other upload fails so both outcomes appear, and Settled events stream into the log below."),
        ("Reduced motion", "Under reduced motion every shape holds still and switches instantaneously (color included); while loading, the resting shape breathes in opacity (1 → 0.45 → 1 over 1.8 s) so it still reads as busy."),
    ];

    protected override Node Build()
    {
        int active = _tabIndex.Value;

        var tabButtons = new NodeList(Tabs.Length);
        for (int i = 0; i < Tabs.Length; i++)
        {
            int idx = i;
            bool selected = active == idx;
            var btn = new UIButton
            {
                Class = TailwindMerge.Cn(
                    "inline-flex items-center justify-center rounded-pill px-3.5 py-1.5 text-xs font-medium transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected
                        ? "bg-foreground text-background shadow-resting"
                        : "bg-surface text-secondary border border-border hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => _tabIndex.Value = idx,
                Children = [new UIText(Tabs[i].Label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = $"morph-loader-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new MorphLoaderStatesView { Key = "ml-tab-states" },
            2 => new MorphLoaderSizesView { Key = "ml-tab-sizes" },
            3 => new MorphLoaderInButtonView { Key = "ml-tab-in-button" },
            4 => new MorphLoaderReducedMotionView { Key = "ml-tab-reduced" },
            _ => new MorphLoaderPreviewView { Key = "ml-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 380px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full items-center justify-center py-2",
                    Children = [stage],
                },
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[560px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c>: 220 px stage, shape picker, Resolve / Reject with 1.7 s auto-reset.</summary>
internal sealed partial class MorphLoaderPreviewView : Component
{
    private static readonly TimeSpan s_resultHold = TimeSpan.FromMilliseconds(1700);

    private static readonly MorphLoaderLabels s_previewLabels = new()
    {
        Loading = "Saving",
        Success = "Saved",
        Error = "Couldn't save",
    };

    private static readonly SegmentedOption[] s_shapeOptions =
    [
        new("Dots", "Dots"),
        new("Bars", "Bars"),
        new("Ring", "Ring"),
        new("Square", "Square"),
    ];

    private readonly State<MorphLoaderVariant> _variant = new(MorphLoaderVariant.Dots);
    private readonly State<MorphLoaderStatus> _status = new(MorphLoaderStatus.Loading);
    private IDisposable? _resetTimer;

    protected override void OnUnmount()
    {
        StopResetTimer();
    }

    private void StopResetTimer()
    {
        _resetTimer?.Dispose();
        _resetTimer = null;
    }

    private void ShowResult(MorphLoaderStatus status)
    {
        StopResetTimer();
        _status.Value = status;
        _resetTimer = Root?.Clock?.Schedule(s_resultHold, () =>
        {
            _resetTimer = null;
            if (IsMounted)
            {
                _status.Value = MorphLoaderStatus.Loading;
            }
        });
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        MorphLoaderVariant variant = _variant.Value;
        MorphLoaderStatus status = _status.Value;
        bool loading = status == MorphLoaderStatus.Loading;

        string variantKey = variant switch
        {
            MorphLoaderVariant.Bars => "Bars",
            MorphLoaderVariant.Ring => "Ring",
            MorphLoaderVariant.Square => "Square",
            _ => "Dots",
        };

        var resolveBtn = new ArcButton
        {
            Variant = ButtonVariant.Secondary,
            Size = ControlSize.Small,
            Disabled = !loading,
            Class = !loading ? "px-3.5 opacity-45" : "px-3.5",
            OnClick = _ => ShowResult(MorphLoaderStatus.Success),
            Rest = new AttributeDictionary { ["data-slot"] = "morph-loader-preview-resolve" },
            Children = [new UIText("Resolve")],
        };

        var rejectBtn = new ArcButton
        {
            Variant = ButtonVariant.Secondary,
            Size = ControlSize.Small,
            Disabled = !loading,
            Class = !loading ? "px-3.5 opacity-45" : "px-3.5",
            OnClick = _ => ShowResult(MorphLoaderStatus.Error),
            Rest = new AttributeDictionary { ["data-slot"] = "morph-loader-preview-reject" },
            Children = [new UIText("Reject")],
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center justify-center",
            Style = "max-width: 480px; padding: 16px 0; gap: 20px;",
            Children =
            [
                new Div
                {
                    Class = "flex w-full items-center justify-center",
                    Style = "height: 220px;",
                    Children =
                    [
                        new MorphLoader
                        {
                            Size = 72f,
                            Variant = variant,
                            Status = status,
                            Foreground = tokens.Accent,
                            Labels = s_previewLabels,
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center",
                    Style = "gap: 10px;",
                    Children =
                    [
                        new ArcSegmentedControl
                        {
                            Options = s_shapeOptions,
                            Value = variantKey,
                            Size = ControlSize.Small,
                            ValueChanged = key =>
                            {
                                if (Enum.TryParse<MorphLoaderVariant>(key, out var next))
                                {
                                    _variant.Value = next;
                                }
                            },
                        },
                        new Div
                        {
                            Class = "flex items-center",
                            Style = "gap: 8px;",
                            Children = [resolveBtn, rejectBtn],
                        },
                    ],
                },
            ],
        };
    }
}

/// <summary>Official <c>States.axaml</c>: 6-column grid at 32 px + second row with Tone off.</summary>
internal sealed partial class MorphLoaderStatesView : Component
{
    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center",
            Style = "max-width: 560px; padding: 24px 0; gap: 20px;",
            Children =
            [
                // Row 1 & 2: all 4 variants + Success + Error
                new Div
                {
                    Class = "flex w-full items-center",
                    Children =
                    [
                        StateCell("Dots", new MorphLoader { Size = 32f, Variant = MorphLoaderVariant.Dots }),
                        StateCell("Bars", new MorphLoader { Size = 32f, Variant = MorphLoaderVariant.Bars }),
                        StateCell("Ring", new MorphLoader { Size = 32f, Variant = MorphLoaderVariant.Ring }),
                        StateCell("Square", new MorphLoader { Size = 32f, Variant = MorphLoaderVariant.Square }),
                        StateCell("Success", new MorphLoader { Size = 32f, Status = MorphLoaderStatus.Success }),
                        StateCell("Error", new MorphLoader { Size = 32f, Status = MorphLoaderStatus.Error }),
                    ],
                },
                // Row 3: Tone off spanning first 4 columns, then Success (Tone=false) and Error (Tone=false)
                new Div
                {
                    Class = "flex w-full items-center",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-center",
                            Style = "flex: 4 1 0;",
                            Children = [new UIText("Tone off") { Class = "text-xs text-muted text-center" }],
                        },
                        new Div
                        {
                            Class = "flex items-center justify-center",
                            Style = "flex: 1 1 0;",
                            Children = [new MorphLoader { Size = 32f, Status = MorphLoaderStatus.Success, Tone = false }],
                        },
                        new Div
                        {
                            Class = "flex items-center justify-center",
                            Style = "flex: 1 1 0;",
                            Children = [new MorphLoader { Size = 32f, Status = MorphLoaderStatus.Error, Tone = false }],
                        },
                    ],
                },
            ],
        };
    }

    private static Node StateCell(string caption, Node loader) => new Div
    {
        Class = "flex flex-col items-center justify-center",
        Style = "flex: 1 1 0; gap: 10px;",
        Children =
        [
            loader,
            new UIText(caption) { Class = "text-xs text-muted text-center" },
        ],
    };
}

/// <summary>Official <c>Sizes.axaml</c>: 16 (StrokeWidth 3), 24, 32, and 48 px Rings in 48 px slots.</summary>
internal sealed partial class MorphLoaderSizesView : Component
{
    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-wrap items-center justify-center",
            Style = "gap: 40px; padding: 32px 0;",
            Children =
            [
                SizeColumn("16", 16f, 3f),
                SizeColumn("24", 24f, 2.5f),
                SizeColumn("32", 32f, 2.5f),
                SizeColumn("48", 48f, 2.5f),
            ],
        };
    }

    private static Node SizeColumn(string caption, float size, float strokeWidth) => new Div
    {
        Class = "flex flex-col items-center",
        Style = "gap: 12px;",
        Children =
        [
            new Div
            {
                Class = "flex items-center justify-center",
                Style = "height: 48px;",
                Children =
                [
                    new MorphLoader
                    {
                        Variant = MorphLoaderVariant.Ring,
                        Size = size,
                        StrokeWidth = strokeWidth,
                    },
                ],
            },
            new UIText(caption) { Class = "text-xs text-muted text-center" },
        ],
    };
}

/// <summary>Official <c>InButton.axaml</c> / <c>InButton.axaml.cs</c>: decorative 18 px Ring inside an upload button + Settled event log.</summary>
internal sealed partial class MorphLoaderInButtonView : Component
{
    private static readonly TimeSpan s_workDelay = TimeSpan.FromMilliseconds(1400);
    private static readonly TimeSpan s_restDelay = TimeSpan.FromMilliseconds(1600);

    private readonly State<bool> _busy = new(false);
    private readonly State<MorphLoaderStatus> _status = new(MorphLoaderStatus.Loading);
    private readonly State<string> _label = new("Upload report");
    private readonly State<int> _logRevision = new(0);

    private readonly List<string> _entries = new();
    private int _attempt;
    private IDisposable? _workTimer;
    private IDisposable? _restTimer;

    protected override void OnUnmount()
    {
        StopTimers();
    }

    private void StopTimers()
    {
        _workTimer?.Dispose();
        _workTimer = null;
        _restTimer?.Dispose();
        _restTimer = null;
    }

    private void OnUpload()
    {
        if (_busy.Peek())
        {
            return;
        }
        StopTimers();
        _attempt++;
        _busy.Value = true;
        _status.Value = MorphLoaderStatus.Loading;
        _label.Value = "Uploading";

        _workTimer = Root?.Clock?.Schedule(s_workDelay, FinishUpload);
    }

    private void FinishUpload()
    {
        _workTimer = null;
        if (!IsMounted)
        {
            return;
        }
        bool ok = _attempt % 2 == 1;
        _status.Value = ok ? MorphLoaderStatus.Success : MorphLoaderStatus.Error;
        _label.Value = ok ? "Uploaded" : "Upload failed";
        _restTimer = Root?.Clock?.Schedule(s_restDelay, ResetUpload);
    }

    private void ResetUpload()
    {
        _restTimer = null;
        if (!IsMounted)
        {
            return;
        }
        _busy.Value = false;
        _status.Value = MorphLoaderStatus.Loading;
        _label.Value = "Upload report";
    }

    private void OnSettled(MorphLoaderSettledEventArgs e)
    {
        _entries.Add($"Upload {_attempt}: settled on {e.Status}");
        if (_entries.Count > 4)
        {
            _entries.RemoveAt(0);
        }
        if (IsMounted)
        {
            _logRevision.Update(v => v + 1);
        }
    }

    protected override Node Build()
    {
        _ = _logRevision.Value;
        bool busy = _busy.Value;
        MorphLoaderStatus status = _status.Value;
        string label = _label.Value;

        Node iconSlot = busy
            ? new MorphLoader
            {
                Size = 18f,
                Variant = MorphLoaderVariant.Ring,
                Status = status,
                IsDecorative = true,
                OnSettled = OnSettled,
            }
            : new AwAUI.UI.Svg(ArcIcons.Upload)
            {
                Class = "size-4 shrink-0 pointer-events-none",
            };

        var uploadButton = new ArcButton
        {
            Variant = ButtonVariant.Secondary,
            OnClick = _ => OnUpload(),
            Rest = new AttributeDictionary
            {
                ["aria-label"] = label,
                ["data-slot"] = "morph-loader-in-button-upload",
            },
            Children =
            [
                new Div
                {
                    Class = "inline-flex items-center",
                    Style = "gap: 8px;",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-center shrink-0",
                            Style = "width: 18px; height: 18px;",
                            Children = [iconSlot],
                        },
                        new UIText(label) { Class = "text-sm font-medium" },
                    ],
                },
            ],
        };

        var logItems = new NodeList(_entries.Count + 1)
        {
            new UIText("Settled events") { Class = "text-xs text-muted" },
        };
        for (int i = 0; i < _entries.Count; i++)
        {
            logItems.Add(new UIText(_entries[i])
            {
                Class = "text-foreground",
                Style = "font-size: 13px; line-height: 18px;",
            });
        }

        return new Div
        {
            Class = "flex flex-col items-center",
            Style = "width: 320px; padding: 32px 0; gap: 20px;",
            Children =
            [
                uploadButton,
                new Div
                {
                    Class = "flex w-full flex-col rounded-[12px] border border-border bg-surface/60",
                    Style = "padding: 10px 12px; min-height: 96px; gap: 4px;",
                    Children = logItems,
                },
            ],
        };
    }
}

/// <summary>Official <c>ReducedMotion.axaml</c> / <c>ReducedMotion.axaml.cs</c>: 48 px loader under Reduced motion with Shape + Status pickers.</summary>
internal sealed partial class MorphLoaderReducedMotionView : Component
{
    private static readonly SegmentedOption[] s_shapeOptions =
    [
        new("Dots", "Dots"),
        new("Bars", "Bars"),
        new("Ring", "Ring"),
        new("Square", "Square"),
    ];

    private static readonly SegmentedOption[] s_statusOptions =
    [
        new("Loading", "Loading"),
        new("Success", "Success"),
        new("Error", "Error"),
    ];

    private readonly State<MorphLoaderVariant> _variant = new(MorphLoaderVariant.Square);
    private readonly State<MorphLoaderStatus> _status = new(MorphLoaderStatus.Loading);

    protected override Node Build()
    {
        MorphLoaderVariant variant = _variant.Value;
        MorphLoaderStatus status = _status.Value;

        string variantKey = variant switch
        {
            MorphLoaderVariant.Dots => "Dots",
            MorphLoaderVariant.Bars => "Bars",
            MorphLoaderVariant.Ring => "Ring",
            _ => "Square",
        };
        string statusKey = status switch
        {
            MorphLoaderStatus.Success => "Success",
            MorphLoaderStatus.Error => "Error",
            _ => "Loading",
        };

        return new Div
        {
            Class = "flex flex-col items-center",
            Style = "padding: 32px 0; gap: 24px;",
            Children =
            [
                new MorphLoader
                {
                    Size = 48f,
                    Variant = variant,
                    Status = status,
                    MotionLevelOverride = ArcMotionLevel.Reduced,
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center",
                    Style = "gap: 10px;",
                    Children =
                    [
                        new ArcSegmentedControl
                        {
                            Options = s_shapeOptions,
                            Value = variantKey,
                            Size = ControlSize.Small,
                            ValueChanged = key =>
                            {
                                if (Enum.TryParse<MorphLoaderVariant>(key, out var next))
                                {
                                    _variant.Value = next;
                                }
                            },
                        },
                        new ArcSegmentedControl
                        {
                            Options = s_statusOptions,
                            Value = statusKey,
                            Size = ControlSize.Small,
                            ValueChanged = key =>
                            {
                                if (Enum.TryParse<MorphLoaderStatus>(key, out var next))
                                {
                                    _status.Value = next;
                                }
                            },
                        },
                    ],
                },
            ],
        };
    }
}
