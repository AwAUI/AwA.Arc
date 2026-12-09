using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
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

internal static class LinkUnfurlDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-surfaces",
            "LinkUnfurl",
            new SpecialDemoItem(
                "LinkUnfurl",
                "Chat composer with inline link chips, loading shimmer sweep, continuous chip-to-card spring unfurl morph, upward drag-to-fold, custom resolver/send handlers, and reduced motion.",
                static () => new LinkUnfurlDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="LinkUnfurl"/> recreating all 5 official demos:
/// Preview, Manual open, Resolver, Narrow, and Reduced motion.
/// </summary>
public sealed partial class LinkUnfurlDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "The composer pastes its first sample on its own 1.1s after mount. Click any link chip, press Alt+Enter, click the collapse icon, or drag a card upward to fold it back into the text."),
        ("Manual open", "AutoExpand=false with LinkAccent=Series2: pasted links resolve to their favicon and title inline, staying folded until you click the chip or its sample pill."),
        ("Resolver", "Custom async Resolver and SendHandler with live event logging. Addresses containing \"missing\" return no preview (retryable on click); messages containing \"fail\" are rejected with an inline alert."),
        ("Narrow", "Fixed 340 px composer: below 560 px paddings step down; below 360 px the \"Try\" label hides and cards span the full lane width."),
        ("Reduced motion", "MotionLevel=Reduced: cards open and fold immediately without morph travel, and loading links show a steady tint instead of the shimmer sweep."),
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
            btn.Attributes["data-slot"] = $"link-unfurl-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new LinkUnfurlManualOpenView { Key = "lu-tab-manual" },
            2 => new LinkUnfurlResolverView { Key = "lu-tab-resolver" },
            3 => new LinkUnfurlNarrowView { Key = "lu-tab-narrow" },
            4 => new LinkUnfurlReducedMotionView { Key = "lu-tab-reduced" },
            _ => new LinkUnfurlPreviewView { Key = "lu-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 460px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full items-start justify-center py-2",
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

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c>: #trail-club composer with Replay button.</summary>
internal sealed partial class LinkUnfurlPreviewView : Component
{
    private LinkUnfurl? _composer;

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Style = "max-width:576px;padding:8px 0;",
            Children =
            [
                new LinkUnfurl
                {
                    Label = LinkUnfurlSamples.Channel,
                    Placeholder = LinkUnfurlSamples.Channel,
                    Text = LinkUnfurlSamples.Message,
                    Samples = LinkUnfurlSamples.Previews,
                    AutoPlay = true,
                    OnReady = c => _composer = c,
                },
                new UIText("A sandbox: messages stay on this page. Any address you paste unfurls the same way, and its card folds back when you click the link or pull the card upward.")
                {
                    Class = "text-center text-xs text-muted",
                    Style = "line-height:18px;",
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => _composer?.Replay(),
                    Children =
                    [
                        new AwAUI.UI.Svg(ArcIcons.RotateCcw) { Class = "size-4 shrink-0 pointer-events-none" },
                        new UIText("Replay"),
                    ],
                },
            ],
        };
    }
}

/// <summary>Official <c>ManualOpen.axaml</c>: AutoExpand=false with Series2 LinkAccent.</summary>
internal sealed partial class LinkUnfurlManualOpenView : Component
{
    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        return new Div
        {
            Class = "flex w-full justify-center py-2",
            Style = "max-width:576px;",
            Children =
            [
                new LinkUnfurl
                {
                    AutoPlay = false,
                    AutoExpand = false,
                    LinkAccent = tokens.Series2,
                    Label = "Message #kitchen-crew",
                    Placeholder = "Message #kitchen-crew",
                    Text = "Tonight we cook this one ",
                    Samples = LinkUnfurlSamples.Previews,
                },
            ],
        };
    }
}

/// <summary>Official <c>Resolver.axaml</c> / <c>Resolver.axaml.cs</c>: custom Resolver + SendHandler + live Events log.</summary>
internal sealed partial class LinkUnfurlResolverView : Component
{
    private readonly State<int> _logRevision = new(0);
    private readonly List<string> _log = new();
    private LinkUnfurl? _composer;
    private bool _wired;

    private void Wire(LinkUnfurl composer)
    {
        if (_wired && ReferenceEquals(_composer, composer)) return;
        _composer = composer;
        _wired = true;
        composer.LinkAdded += (_, e) => AddLog($"Added {e.Link.Address}");
        composer.LinkResolved += (_, e) => AddLog($"{e.Link.Status}: {e.Link.Preview?.Title ?? e.Link.Address}");
        composer.PreviewToggled += (_, e) => AddLog(e.Link.IsExpanded ? "Card opened" : "Card folded");
        composer.LinkRemoved += (_, e) => AddLog($"Removed {e.Link.Address}");
        composer.SendRequested += (_, e) => AddLog($"Sending {e.Message.Text.Length} characters, {e.Message.Previews.Count} preview(s)");
    }

    private void AddLog(string line)
    {
        _log.Insert(0, line);
        if (_log.Count > 8)
        {
            _log.RemoveAt(_log.Count - 1);
        }
        if (IsMounted)
        {
            _logRevision.Update(v => v + 1);
        }
    }

    private static async Task<LinkUnfurlPreview?> CustomResolveAsync(string url, CancellationToken cancellationToken)
    {
        await Task.Delay(700, cancellationToken);
        if (url.Contains("missing", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }
        var plain = LinkUnfurl.CreatePlainPreview(url);
        return plain with
        {
            Description = $"Fetched by the demo's resolver at {DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture)}",
        };
    }

    private static async Task CustomSendAsync(LinkUnfurlMessage message)
    {
        await Task.Delay(900);
        if (message.Text.Contains("fail", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The server turned this message down. Remove \"fail\" and send again.");
        }
    }

    protected override Node Build()
    {
        _ = _logRevision.Value;

        var logItems = new NodeList(Math.Max(1, _log.Count));
        if (_log.Count == 0)
        {
            logItems.Add(new UIText("Paste a link or send a message to watch lifecycle events.") { Class = "text-xs text-muted" });
        }
        else
        {
            for (int i = 0; i < _log.Count; i++)
            {
                logItems.Add(new UIText(_log[i]) { Key = $"log-{i}", Class = "text-xs text-secondary break-words" });
            }
        }

        return new Div
        {
            Class = "flex w-full flex-wrap items-start justify-center gap-6",
            Style = "max-width:860px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-1 flex-col gap-3",
                    Style = "min-width:300px;max-width:576px;",
                    Children =
                    [
                        new LinkUnfurl
                        {
                            AutoPlay = false,
                            Samples = Array.Empty<LinkUnfurlPreview>(),
                            Label = "Comment on the release notes",
                            Placeholder = "Add a comment",
                            Text = "Changelog draft is up: ",
                            Resolver = CustomResolveAsync,
                            SendHandler = CustomSendAsync,
                            OnReady = Wire,
                        },
                        new Div
                        {
                            Class = "flex flex-wrap items-center gap-2",
                            Children =
                            [
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Secondary,
                                    Size = ControlSize.Small,
                                    OnClick = _ => _composer?.Paste(LinkUnfurlSamples.PlainAddress),
                                    Children = [new UIText("Paste valid link")],
                                },
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Secondary,
                                    Size = ControlSize.Small,
                                    OnClick = _ => _composer?.Paste("https://example.org/missing-page"),
                                    Children = [new UIText("Paste missing link")],
                                },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-1.5 rounded-[14px] border border-border bg-surface p-3.5",
                    Style = "width:240px;min-height:140px;",
                    Children =
                    [
                        new UIText("Events") { Class = "text-xs font-semibold text-foreground" },
                        new Div { Class = "flex flex-col gap-1", Children = logItems },
                    ],
                },
            ],
        };
    }
}

/// <summary>Official <c>Narrow.axaml</c>: 340px width demonstrating compact padding and hidden "Try" label.</summary>
internal sealed partial class LinkUnfurlNarrowView : Component
{
    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full justify-center py-2",
            Children =
            [
                new LinkUnfurl
                {
                    Width = 340.0,
                    AutoPlay = false,
                    Label = LinkUnfurlSamples.Channel,
                    Placeholder = LinkUnfurlSamples.Channel,
                    Text = string.Empty,
                    Samples = LinkUnfurlSamples.Previews,
                },
            ],
        };
    }
}

/// <summary>Official <c>ReducedMotion.axaml</c>: reduced motion level override.</summary>
internal sealed partial class LinkUnfurlReducedMotionView : Component
{
    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full justify-center py-2",
            Style = "max-width:576px;",
            Children =
            [
                new LinkUnfurl
                {
                    MotionLevel = ArcMotionLevel.Reduced,
                    AutoPlay = false,
                    Label = LinkUnfurlSamples.Channel,
                    Placeholder = LinkUnfurlSamples.Channel,
                    Text = string.Empty,
                    Samples = LinkUnfurlSamples.Previews,
                },
            ],
        };
    }
}
