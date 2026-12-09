using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class TypewriterTerminalDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-type",
            "TypewriterTerminal",
            new SpecialDemoItem(
                "TypewriterTerminal",
                "A terminal window that plays a script: each command is typed after the prompt at a person's uneven pace, its output follows line by line, and a block caret blinks whenever the terminal waits.",
                static () => new TypewriterTerminalDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="TypewriterTerminal"/> recreating all 3 official demos
/// (<c>Preview</c>, <c>Tones</c>, <c>Controls</c>) plus an interactive <c>Spans &amp; Motion</c> playground.
/// </summary>
public sealed partial class TypewriterTerminalDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "A looping install script. Tab in: Space pauses, End shows everything, Home starts over."),
        ("Tones", "A test run that plays once: each line has a tone, and Replay appears in the title bar at the end."),
        ("Controls", "AutoPlay is off, so nothing plays until Play. The window is given less height than the script, so the text scrolls to follow the newest line; LineCompleted reports each line."),
        ("Spans & Motion", "Multi-tone ANSI/semantic spans, copy-command action, caret styles, speed multiplier, and Full / Reduced / Off motion compliance."),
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
            btn.Attributes["data-slot"] = $"typewriter-terminal-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(" & ", "-").Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new TypewriterTerminalTonesView { Key = "tt-tab-tones" },
            2 => new TypewriterTerminalControlsView { Key = "tt-tab-controls" },
            3 => new TypewriterTerminalPlaygroundView { Key = "tt-tab-playground" },
            _ => new TypewriterTerminalPreviewView { Key = "tt-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 360px;",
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

/// <summary>Official <c>Preview.axaml</c>: looping install script.</summary>
public sealed partial class TypewriterTerminalPreviewView : Component
{
    internal static readonly IReadOnlyList<TypewriterTerminalLine> PreviewLines =
    [
        TypewriterTerminalLine.Command("lantern init my-site"),
        TypewriterTerminalLine.Output("Creating a new site in ./my-site", TypewriterTerminalTone.Muted),
        TypewriterTerminalLine.Output("Installing 14 packages...", TypewriterTerminalTone.Muted, TimeSpan.FromSeconds(0.6)),
        TypewriterTerminalLine.Output("Ready in 2.3s", TypewriterTerminalTone.Success, TimeSpan.FromSeconds(0.9)),
        TypewriterTerminalLine.Command("cd my-site && lantern dev"),
        TypewriterTerminalLine.Output("Local:   http://localhost:4321", TypewriterTerminalTone.Accent),
        TypewriterTerminalLine.Output("Watching for changes", TypewriterTerminalTone.Muted),
    ];

    protected override Node Build()
    {
        return new TypewriterTerminal
        {
            Title = "~/projects/lantern",
            IsLooping = true,
            MaxWidth = 560,
            Lines = PreviewLines,
        };
    }
}

/// <summary>Official <c>Tones.axaml</c>: test run that plays once with semantic line tones and Replay button.</summary>
public sealed partial class TypewriterTerminalTonesView : Component
{
    internal static readonly IReadOnlyList<TypewriterTerminalLine> TonesLines =
    [
        TypewriterTerminalLine.Command("kiln test --watch=false"),
        TypewriterTerminalLine.Output("  PASS parses empty orders (4 ms)", TypewriterTerminalTone.Success, TimeSpan.FromSeconds(0.3)),
        TypewriterTerminalLine.Output("  PASS rounds totals to the cent (2 ms)", TypewriterTerminalTone.Success),
        TypewriterTerminalLine.Output("  SKIP refunds over 90 days", TypewriterTerminalTone.Warning),
        TypewriterTerminalLine.Output("  FAIL applies the spring coupon", TypewriterTerminalTone.Danger, TimeSpan.FromSeconds(0.4)),
        TypewriterTerminalLine.Output("    expected 18.00, received 20.00", TypewriterTerminalTone.Muted),
        TypewriterTerminalLine.Output("Tests: 1 failed, 1 skipped, 2 passed", TypewriterTerminalTone.Default, TimeSpan.FromSeconds(0.3)),
    ];

    protected override Node Build()
    {
        return new TypewriterTerminal
        {
            Title = "test",
            Prompt = ">",
            TypingSpeed = 22,
            MaxWidth = 560,
            Lines = TonesLines,
        };
    }
}

/// <summary>Official <c>Controls.axaml</c> / <c>Controls.axaml.cs</c>: imperative Play/Pause/Show all + constrained scrolling + LineCompleted.</summary>
public sealed partial class TypewriterTerminalControlsView : Component
{
    internal static readonly IReadOnlyList<TypewriterTerminalLine> BackupLines =
    [
        TypewriterTerminalLine.Command("stash backup --to cold-store"),
        TypewriterTerminalLine.Output("Scanning 3 volumes", TypewriterTerminalTone.Muted),
        TypewriterTerminalLine.Output("  photos     12.4 GB", TypewriterTerminalTone.Default, TimeSpan.FromSeconds(0.3)),
        TypewriterTerminalLine.Output("  documents   1.1 GB"),
        TypewriterTerminalLine.Output("  projects    6.8 GB"),
        TypewriterTerminalLine.Output("Uploading 20.3 GB...", TypewriterTerminalTone.Muted, TimeSpan.FromSeconds(0.5)),
        TypewriterTerminalLine.Output("Verifying checksums", TypewriterTerminalTone.Muted, TimeSpan.FromSeconds(0.8)),
        TypewriterTerminalLine.Output("Backup 0412 stored", TypewriterTerminalTone.Success, TimeSpan.FromSeconds(0.6)),
        TypewriterTerminalLine.Command("stash list"),
        TypewriterTerminalLine.Output("0410  Nov 7   19.9 GB"),
        TypewriterTerminalLine.Output("0411  Nov 8   20.1 GB"),
        TypewriterTerminalLine.Output("0412  Nov 9   20.3 GB", TypewriterTerminalTone.Accent),
    ];

    private readonly State<string> _status = new("Waiting");
    private TypewriterTerminal? _terminal;

    protected override Node Build()
    {
        string status = _status.Value;

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Style = "max-width: 560px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                _terminal?.Play();
                                _status.Value = "Playing";
                            },
                            Children = [new UIText("Play")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                _terminal?.Pause();
                                int completed = _terminal?.CompletedLines ?? 0;
                                _status.Value = FormattableString.Invariant($"Paused after {completed} lines");
                            },
                            Children = [new UIText("Pause")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ => _terminal?.Complete(),
                            Children = [new UIText("Show all")],
                        },
                        new UIText(status)
                        {
                            Class = "ml-2 text-xs text-secondary",
                        },
                    ],
                },
                new TypewriterTerminal
                {
                    Title = "backup",
                    AutoPlay = false,
                    Height = 220,
                    Lines = BackupLines,
                    ControllerRef = t => _terminal = t,
                    OnLineCompleted = (idx, _) =>
                        _status.Value = FormattableString.Invariant($"Line {idx + 1} of {BackupLines.Count}"),
                    OnCompleted = () => _status.Value = "Done",
                },
            ],
        };
    }
}

/// <summary>Interactive playground showcasing multi-span semantic/ANSI coloring, caret shapes, copy-command, and motion levels.</summary>
public sealed partial class TypewriterTerminalPlaygroundView : Component
{
    private static readonly IReadOnlyList<TypewriterTerminalLine> s_richLines =
    [
        TypewriterTerminalLine.FromSpans(
            [
                new("arc ", TypewriterTerminalTone.Default, Bold: true),
                new("deploy ", TypewriterTerminalTone.Accent),
                new("--region ", TypewriterTerminalTone.Muted),
                new("iad ", TypewriterTerminalTone.Default),
                new("--verify", TypewriterTerminalTone.Muted),
            ],
            TypewriterTerminalLineKind.Command),
        TypewriterTerminalLine.FromSpans(
            [
                new("  ✓ ", TypewriterTerminalTone.Success, Bold: true),
                new("Built native AOT bundle ", TypewriterTerminalTone.Default),
                new("[████████████] 100% ", TypewriterTerminalTone.Accent),
                new("420ms", TypewriterTerminalTone.Muted, Dim: true),
            ],
            pause: TimeSpan.FromSeconds(0.35)),
        TypewriterTerminalLine.FromSpans(
            [
                new("  ✓ ", TypewriterTerminalTone.Success, Bold: true),
                new("Uploaded 18 assets ", TypewriterTerminalTone.Default),
                new("2.4 MB ", TypewriterTerminalTone.Warning),
                new("310ms", TypewriterTerminalTone.Muted, Dim: true),
            ],
            pause: TimeSpan.FromSeconds(0.25)),
        TypewriterTerminalLine.Output(
            "  \x1b[32m● Live\x1b[0m  \x1b[36mhttps://lantern.awaui.dev\x1b[0m  \x1b[2m(edge iad-04)\x1b[0m",
            pause: TimeSpan.FromSeconds(0.35)),
    ];

    private readonly State<TypewriterTerminalCaretStyle> _caret = new(TypewriterTerminalCaretStyle.Block);
    private readonly State<ArcMotionLevel> _motion = new(ArcMotionLevel.Full);
    private readonly State<string> _copiedNotice = new("");
    private TypewriterTerminal? _terminal;

    protected override Node Build()
    {
        var caret = _caret.Value;
        var motion = _motion.Value;
        string notice = _copiedNotice.Value;

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Style = "max-width: 560px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1.5",
                            Children =
                            [
                                BuildPill("Block", caret == TypewriterTerminalCaretStyle.Block, () => _caret.Value = TypewriterTerminalCaretStyle.Block),
                                BuildPill("Bar", caret == TypewriterTerminalCaretStyle.Bar, () => _caret.Value = TypewriterTerminalCaretStyle.Bar),
                                BuildPill("Underline", caret == TypewriterTerminalCaretStyle.Underline, () => _caret.Value = TypewriterTerminalCaretStyle.Underline),
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-1.5",
                            Children =
                            [
                                BuildPill("Full", motion == ArcMotionLevel.Full, () =>
                                {
                                    _motion.Value = ArcMotionLevel.Full;
                                    _terminal?.Restart();
                                }),
                                BuildPill("Reduced", motion == ArcMotionLevel.Reduced, () =>
                                {
                                    _motion.Value = ArcMotionLevel.Reduced;
                                    _terminal?.Restart();
                                }),
                                BuildPill("Off", motion == ArcMotionLevel.Off, () =>
                                {
                                    _motion.Value = ArcMotionLevel.Off;
                                }),
                            ],
                        },
                    ],
                },
                new TypewriterTerminal
                {
                    Title = "deploy — prod",
                    ShowsCopy = true,
                    ShowsControls = true,
                    CaretStyle = caret,
                    MotionLevel = motion,
                    Lines = s_richLines,
                    ControllerRef = t => _terminal = t,
                    OnCopied = cmd => _copiedNotice.Value = $"Copied: {cmd}",
                },
                string.IsNullOrEmpty(notice)
                    ? new Div { Style = "height: 16px;" }
                    : new UIText(notice) { Class = "font-mono text-[11px] text-success" },
            ],
        };
    }

    private static Node BuildPill(string label, bool active, Action onClick)
    {
        var btn = new UIButton
        {
            Class = TailwindMerge.Cn(
                "inline-flex h-7 items-center rounded-pill px-2.5 text-xs font-medium transition-colors cursor-pointer outline-none",
                active
                    ? "bg-foreground text-background"
                    : "border border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
            OnClick = _ => onClick(),
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }
}
