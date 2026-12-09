using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using ArcSwitch = AwA.Arc.Switch;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class UndoToastDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-controls",
            "UndoToast",
            new SpecialDemoItem(
                "UndoToast",
                "Timed undo toast with 28px countdown ring, hover/focus pause, Ctrl/Cmd+Z undo, swipe-to-dismiss rubber-band physics, and confirmation morph.",
                static () => new UndoToastDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="UndoToast"/> recreating all official demos
/// (<c>Preview.axaml</c> and <c>Countdown.axaml</c>) plus an interactive Motion &amp; Swipe lab.
/// </summary>
public sealed partial class UndoToastDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "Archive a conversation: it leaves the list at once and comes back on Undo (or Ctrl+Z / Cmd+Z). The countdown holds while the pointer or focus is on the toast."),
        ("Countdown", "A longer 8-second window with the 28px countdown ring, and a quieter 5-second toast without it. Each close reports its exact reason."),
        ("Motion & Swipe", "Drag the toast horizontally or downward to test swipe-to-dismiss rubber-band physics, toggle the bottom progress bar, or compare Full, Reduced, and Off motion levels."),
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
            btn.Attributes["data-slot"] = $"undo-toast-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(" & ", "-").Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new UndoToastCountdownDemoView { Key = "ut-tab-countdown" },
            2 => new UndoToastMotionDemoView { Key = "ut-tab-motion" },
            _ => new UndoToastPreviewDemoView { Key = "ut-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 390px;",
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
                    Class = "max-w-[520px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c> interactive conversation archive list.</summary>
internal sealed partial class UndoToastPreviewDemoView : Component
{
    private static readonly string[] s_initialThreads =
    [
        "Venue options for the spring offsite",
        "Invoice 2291 from Harbor Paper Co.",
        "Design review notes",
    ];

    private readonly State<List<string>> _threads = new(() => [.. s_initialThreads]);
    private UndoToast? _toast;

    private async void ArchiveThread(string title)
    {
        var current = _threads.Peek();
        int index = current.IndexOf(title);
        if (index < 0) return;

        var next = new List<string>(current);
        next.RemoveAt(index);
        _threads.Value = next;

        if (_toast is null) return;

        // Official pattern: ShowAsync answers true when the person undid the action.
        bool undone = await _toast.ShowAsync("Conversation archived");
        if (undone && IsMounted)
        {
            _threads.Update(list =>
            {
                if (list.Contains(title)) return list;
                var restored = new List<string>(list);
                restored.Insert(Math.Min(index, restored.Count), title);
                return restored;
            });
        }
    }

    private void ResetThreads()
    {
        _threads.Value = [.. s_initialThreads];
    }

    protected override Node Build()
    {
        var items = _threads.Value;
        var rows = new NodeList(items.Count + 1);

        for (int i = 0; i < items.Count; i++)
        {
            string title = items[i];
            var archiveBtn = new ArcButton
            {
                Variant = ButtonVariant.Secondary,
                Size = ControlSize.Small,
                OnClick = _ => ArchiveThread(title),
                Children = [new UIText("Archive")],
            };

            var row = new Div
            {
                Key = title,
                Class = "flex w-full items-center justify-between gap-3 rounded-control bg-surface-muted",
                Style = "padding: 8px 14px;",
                Children =
                [
                    new UIText(title)
                    {
                        Class = "min-w-0 flex-1 truncate text-sm text-foreground",
                    },
                    archiveBtn,
                ],
            };
            row.Attributes["data-slot"] = "undo-toast-demo-row";
            rows.Add(row);
        }

        if (items.Count == 0)
        {
            rows.Add(new Div
            {
                Class = "flex flex-col items-center justify-center gap-3 rounded-control border border-dashed border-border py-8",
                Children =
                [
                    new UIText("All conversations archived.") { Class = "text-sm text-muted" },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => ResetThreads(),
                        Children = [new UIText("Restore list")],
                    },
                ],
            });
        }

        return new Div
        {
            Class = "relative flex flex-col justify-between",
            Style = "width: 380px; height: 300px; margin: 12px 0;",
            Children =
            [
                new Div
                {
                    Class = "flex w-full flex-col",
                    Style = "gap: 8px;",
                    Children = rows,
                },
                new Div
                {
                    Class = "flex w-full items-end justify-center",
                    Style = "min-height: 52px;",
                    Children =
                    [
                        new UndoToast
                        {
                            DefaultOpen = false,
                            OnReady = t => _toast = t,
                        },
                    ],
                },
            ],
        };
    }
}

/// <summary>Official <c>Countdown.axaml</c> / <c>Countdown.axaml.cs</c> with 8s ring toast, quiet toast, and close reason log.</summary>
internal sealed partial class UndoToastCountdownDemoView : Component
{
    private readonly State<string> _log = new("Closes are listed here.");
    private UndoToast? _long;
    private UndoToast? _quiet;

    private void OnMove() => _long?.Show("3 files moved to Archive");

    private void OnRead() => _quiet?.Show("12 messages marked as read");

    private void OnClosed(UndoToastClosedEventArgs e)
    {
        _log.Value = $"{e.Message}: {e.ReasonName}";
    }

    protected override Node Build()
    {
        var logText = new UIText(_log.Value)
        {
            Class = "text-center text-sm text-secondary",
        };
        logText.Attributes["data-slot"] = "undo-toast-countdown-log";

        return new Div
        {
            Class = "flex w-full flex-col items-center",
            Style = "gap: 16px; margin: 12px 0; min-height: 240px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center",
                    Style = "gap: 8px;",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => OnMove(),
                            Children = [new UIText("Move 3 files")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => OnRead(),
                            Children = [new UIText("Mark as read")],
                        },
                    ],
                },
                new UndoToast
                {
                    Key = "ut-long",
                    DefaultOpen = false,
                    Duration = TimeSpan.FromSeconds(8),
                    OnReady = t => _long = t,
                    OnClosedDetailed = OnClosed,
                },
                new UndoToast
                {
                    Key = "ut-quiet",
                    DefaultOpen = false,
                    IsCountdownVisible = false,
                    OnReady = t => _quiet = t,
                    OnClosedDetailed = OnClosed,
                },
                logText,
            ],
        };
    }
}

/// <summary>Interactive lab demonstrating Swipe-to-dismiss rubber-band physics, bottom progress bar, and Full/Reduced/Off motion levels.</summary>
internal sealed partial class UndoToastMotionDemoView : Component
{
    private static readonly SegmentedOption[] s_motionOptions =
    [
        new("full", "Full"),
        new("reduced", "Reduced"),
        new("off", "Off"),
    ];

    private readonly State<string> _motionKey = new("full");
    private readonly State<bool> _showBar = new(true);
    private readonly State<string> _status = new("Trigger the toast, hover to pause, press Ctrl/Cmd+Z, or swipe to dismiss.");
    private UndoToast? _toast;
    private int _counter;

    private ArcMotionLevel SelectedMotion => _motionKey.Value switch
    {
        "reduced" => ArcMotionLevel.Reduced,
        "off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };

    private void TriggerNext()
    {
        _counter++;
        string msg = (_counter % 3) switch
        {
            1 => "Draft moved to Trash",
            2 => "3 messages archived",
            _ => "Workspace invite revoked",
        };
        _toast?.Show(msg, TimeSpan.FromSeconds(6));
    }

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full max-w-[440px] flex-col items-center gap-5",
            Style = "min-height: 250px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-3",
                    Children =
                    [
                        new ArcSegmentedControl
                        {
                            Options = s_motionOptions,
                            Value = _motionKey.Value,
                            ValueChanged = v => _motionKey.Value = v,
                            Size = ControlSize.Small,
                        },
                        new ArcSwitch
                        {
                            Label = "Progress bar",
                            Checked = _showBar.Value,
                            CheckedChanged = v => _showBar.Value = v,
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Primary,
                            Size = ControlSize.Small,
                            OnClick = _ => TriggerNext(),
                            Children = [new UIText("Trigger toast")],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex w-full items-center justify-center",
                    Style = "min-height: 76px;",
                    Children =
                    [
                        new UndoToast
                        {
                            Key = "ut-lab",
                            DefaultOpen = true,
                            Message = "Draft moved to Trash",
                            Duration = TimeSpan.FromSeconds(6),
                            ShowProgressBar = _showBar.Value,
                            ShowUndoConfirmation = true,
                            MotionLevel = SelectedMotion,
                            OnReady = t => _toast = t,
                            OnClosedDetailed = e => _status.Value = $"{e.Message}: {e.ReasonName}",
                        },
                    ],
                },
                new UIText(_status.Value)
                {
                    Class = "text-center text-xs text-secondary",
                },
            ],
        };
    }
}
