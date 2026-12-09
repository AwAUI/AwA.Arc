using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class ShareSheetDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-docks-tabs",
            "ShareSheet",
            new SpecialDemoItem(
                "ShareSheet",
                "Morphing share pill that springs into a 384 px panel (or draggable bottom sheet on phones) with copyable link, access-level accordion, async spinning channels, seeded OKLCH quick-share avatars with flying chips, rolling send count, and slide-over sent confirmation with Undo.",
                static () => new ShareSheetDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="ShareSheet"/> recreating ALL official demos:
/// <c>Preview</c>, <c>Align</c>, <c>Channels</c>, and <c>People</c>, plus a <c>Reduced motion</c> tab.
/// </summary>
public sealed partial class ShareSheetDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "The button opens into the panel around its center. Copy the link, open the access list, pick a few people (watch their OKLCH avatars fly into chips) and send; toggle Server down to see async error recovery."),
        ("Align", "Start keeps the button's left edge, End keeps its right edge, and Center expands symmetrically around it while clamping cleanly inside the viewport."),
        ("Channels", "Each channel button spins while its async ChannelHandler runs, then reads its DoneLabel. Wiki intentionally fails so its pill turns red and reads Failed for two seconds."),
        ("People", "Only people — no link card or channels — with custom Label=\"Send\" and Send glyph. SheetOnPhones=\"False\" keeps the floating panel even on narrow viewports; Undo on confirmation raises OnSendUndone."),
        ("Reduced motion", "Under Reduced motion faces crossfade cleanly without blur, scale, slide, avatar flight, or shake; under Off motion every transition snaps immediately."),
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
            btn.Attributes["data-slot"] = $"share-sheet-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new ShareSheetAlignDemoView { Key = "ss-tab-align" },
            2 => new ShareSheetChannelsDemoView { Key = "ss-tab-channels" },
            3 => new ShareSheetPeopleDemoView { Key = "ss-tab-people" },
            4 => new ShareSheetReducedMotionDemoView { Key = "ss-tab-reduced" },
            _ => new ShareSheetPreviewDemoView { Key = "ss-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 620px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full flex-1 items-center justify-center py-2",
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

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c>: "Spring offsite plan" + Server up / Server down.</summary>
internal sealed partial class ShareSheetPreviewDemoView : Component
{
    private static readonly SegmentedOption[] s_outcomeOptions =
    [
        new("works", "Server up"),
        new("fails", "Server down"),
    ];

    private static readonly IReadOnlyList<ShareSheetAccess> s_accessLevels =
    [
        new ShareSheetAccess { Value = "private", Label = "Private", Description = "Only the people you add", Glyph = ArcIcons.Lock },
        new ShareSheetAccess { Value = "workspace", Label = "Harbor Studio", Description = "Everyone in the workspace can comment", Glyph = ArcIcons.Users },
        new ShareSheetAccess { Value = "public", Label = "Public link", Description = "Anyone with the link can view", Glyph = ArcIcons.Globe },
    ];

    private static readonly IReadOnlyList<ShareSheetChannel> s_channels =
    [
        new ShareSheetChannel { Id = "email", Label = "Email", DoneLabel = "Sent", Glyph = ArcIcons.Mail },
        new ShareSheetChannel { Id = "chat", Label = "Chat", DoneLabel = "Posted", Glyph = ArcIcons.MessageCircle },
        new ShareSheetChannel { Id = "feed", Label = "Feed", DoneLabel = "Shared", Glyph = ArcIcons.Send },
    ];

    private static readonly IReadOnlyList<ShareSheetPerson> s_people =
    [
        new ShareSheetPerson { Id = "lena", Name = "Lena Okoro" },
        new ShareSheetPerson { Id = "tobias", Name = "Tobias Hahn" },
        new ShareSheetPerson { Id = "priya", Name = "Priya Raman" },
        new ShareSheetPerson { Id = "mateo", Name = "Mateo Silva" },
        new ShareSheetPerson { Id = "yuki", Name = "Yuki Tanaka" },
    ];

    private readonly State<string> _outcome = new("works");

    private async Task SendAsync(ShareSheetSubmission submission, CancellationToken token)
    {
        await Task.Delay(900, token).ConfigureAwait(false);
        if (string.Equals(_outcome.Peek(), "fails", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The server refused the share.");
        }
    }

    private static Task ChannelAsync(ShareSheetChannel channel, CancellationToken token)
        => Task.Delay(550, token);

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center justify-between",
            Style = "min-height: 540px;",
            Children =
            [
                new Div
                {
                    Class = "flex w-full flex-1 items-center justify-center",
                    Children =
                    [
                        new ShareSheet
                        {
                            Title = "Spring offsite plan",
                            Link = "https://harbor.example/doc/spring-offsite",
                            Access = "workspace",
                            Align = ShareSheetAlign.Center,
                            AccessLevels = s_accessLevels,
                            Channels = s_channels,
                            People = s_people,
                            SendHandler = SendAsync,
                            ChannelHandler = ChannelAsync,
                        },
                    ],
                },
                new ArcSegmentedControl
                {
                    Options = s_outcomeOptions,
                    Value = _outcome.Value,
                    ValueChanged = v => _outcome.Value = v,
                    Size = ControlSize.Small,
                },
            ],
        };
    }
}

/// <summary>Official <c>Align.axaml</c>: Start, Center, and End aligned buttons for "Field notes".</summary>
internal sealed partial class ShareSheetAlignDemoView : Component
{
    private static readonly IReadOnlyList<ShareSheetPerson> s_people =
    [
        new ShareSheetPerson { Id = "ines", Name = "Ines Duarte" },
        new ShareSheetPerson { Id = "omar", Name = "Omar Haddad" },
        new ShareSheetPerson { Id = "sofie", Name = "Sofie Lind" },
    ];

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full items-start justify-between",
            Style = "max-width: 680px; min-height: 420px; padding-top: 24px;",
            Children =
            [
                new ShareSheet
                {
                    Title = "Field notes",
                    Link = "https://harbor.example/doc/field-notes",
                    Align = ShareSheetAlign.Start,
                    Label = "Start",
                    AccessLevels = Array.Empty<ShareSheetAccess>(),
                    Channels = Array.Empty<ShareSheetChannel>(),
                    People = s_people,
                },
                new ShareSheet
                {
                    Title = "Field notes",
                    Link = "https://harbor.example/doc/field-notes",
                    Align = ShareSheetAlign.Center,
                    Label = "Center",
                    AccessLevels = Array.Empty<ShareSheetAccess>(),
                    Channels = Array.Empty<ShareSheetChannel>(),
                    People = s_people,
                },
                new ShareSheet
                {
                    Title = "Field notes",
                    Link = "https://harbor.example/doc/field-notes",
                    Align = ShareSheetAlign.End,
                    Label = "End",
                    AccessLevels = Array.Empty<ShareSheetAccess>(),
                    Channels = Array.Empty<ShareSheetChannel>(),
                    People = s_people,
                },
            ],
        };
    }
}

/// <summary>Official <c>Channels.axaml</c> / <c>Channels.axaml.cs</c>: "Release checklist" with failing Wiki channel.</summary>
internal sealed partial class ShareSheetChannelsDemoView : Component
{
    private static readonly IReadOnlyList<ShareSheetChannel> s_channels =
    [
        new ShareSheetChannel { Id = "email", Label = "Email", DoneLabel = "Sent", Glyph = ArcIcons.Mail },
        new ShareSheetChannel { Id = "chat", Label = "Chat", DoneLabel = "Posted", Glyph = ArcIcons.MessageSquare },
        new ShareSheetChannel { Id = "wiki", Label = "Wiki", DoneLabel = "Linked", Glyph = ArcIcons.BookOpen },
    ];

    private readonly State<string> _log = new("Nothing posted yet");

    private static async Task ChannelAsync(ShareSheetChannel channel, CancellationToken token)
    {
        await Task.Delay(700, token).ConfigureAwait(false);
        if (string.Equals(channel.Id, "wiki", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The wiki is read-only today.");
        }
    }

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-col items-center",
            Style = "gap: 14px; min-height: 260px; padding-top: 24px;",
            Children =
            [
                new ShareSheet
                {
                    Title = "Release checklist",
                    Link = "https://harbor.example/doc/release-checklist",
                    Align = ShareSheetAlign.Start,
                    AccessLevels = Array.Empty<ShareSheetAccess>(),
                    Channels = s_channels,
                    People = Array.Empty<ShareSheetPerson>(),
                    ChannelHandler = ChannelAsync,
                    OnChannelShared = ch => _log.Value = $"Posted to {ch.Label}",
                },
                new UIText(_log.Value) { Class = "text-xs text-secondary text-center" },
            ],
        };
    }
}

/// <summary>Official <c>People.axaml</c> / <c>People.axaml.cs</c>: "Team photo" people-only Send sheet.</summary>
internal sealed partial class ShareSheetPeopleDemoView : Component
{
    private static readonly IReadOnlyList<ShareSheetPerson> s_people =
    [
        new ShareSheetPerson { Id = "ada", Name = "Ada Moreno" },
        new ShareSheetPerson { Id = "ravi", Name = "Ravi Kapoor" },
        new ShareSheetPerson { Id = "june", Name = "June Park" },
        new ShareSheetPerson { Id = "noel", Name = "Noel Brandt" },
    ];

    private readonly State<string> _log = new("Not sent yet");

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-col items-center",
            Style = "gap: 14px; min-height: 360px; padding-top: 24px;",
            Children =
            [
                new ShareSheet
                {
                    Title = "Team photo",
                    Label = "Send",
                    Glyph = ArcIcons.Send,
                    Link = null,
                    SheetOnPhones = false,
                    Align = ShareSheetAlign.Start,
                    AccessLevels = Array.Empty<ShareSheetAccess>(),
                    Channels = Array.Empty<ShareSheetChannel>(),
                    People = s_people,
                    OnSent = sub => _log.Value = "Sent to " + string.Join(", ", sub.People.Select(static p => p.ShortName)),
                    OnSendUndone = _ => _log.Value = "Taken back",
                },
                new UIText(_log.Value) { Class = "text-xs text-secondary text-center" },
            ],
        };
    }
}

/// <summary>Side-by-side Reduced and Off motion compliance verification.</summary>
internal sealed partial class ShareSheetReducedMotionDemoView : Component
{
    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-wrap items-start justify-center",
            Style = "gap: 32px; min-height: 460px; padding-top: 24px;",
            Children =
            [
                new ShareSheet
                {
                    Title = "Spring offsite plan",
                    Link = "https://harbor.example/doc/spring-offsite",
                    Label = "Reduced motion",
                    Align = ShareSheetAlign.Start,
                    MotionLevel = ArcMotionLevel.Reduced,
                },
                new ShareSheet
                {
                    Title = "Spring offsite plan",
                    Link = "https://harbor.example/doc/spring-offsite",
                    Label = "Motion off",
                    Align = ShareSheetAlign.End,
                    MotionLevel = ArcMotionLevel.Off,
                },
            ],
        };
    }
}
