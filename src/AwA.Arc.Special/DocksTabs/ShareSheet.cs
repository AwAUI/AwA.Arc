using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Anchor alignment for <see cref="ShareSheet"/>.</summary>
public enum ShareSheetAlign
{
    End,
    Start,
    Center,
}

/// <summary>A suggested recipient in <see cref="ShareSheet"/>.</summary>
public sealed class ShareSheetPerson
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Role { get; set; }
    public Color? AccentColor { get; set; }

    public string ShortName
    {
        get
        {
            string trimmed = Name.Trim();
            int sp = trimmed.IndexOf(' ', StringComparison.Ordinal);
            return sp > 0 ? trimmed[..sp] : trimmed;
        }
    }

    public string Initials
    {
        get
        {
            string trimmed = Name.Trim();
            if (trimmed.Length == 0) return "?";
            int sp = trimmed.IndexOf(' ', StringComparison.Ordinal);
            return sp > 0 && sp + 1 < trimmed.Length
                ? string.Concat(char.ToUpperInvariant(trimmed[0]), char.ToUpperInvariant(trimmed[sp + 1]))
                : new string(char.ToUpperInvariant(trimmed[0]), 1);
        }
    }
}

/// <summary>An access permission option for the shared link in <see cref="ShareSheet"/>.</summary>
public sealed class ShareSheetAccess
{
    public string Value { get; set; } = "";
    public string Label { get; set; } = "";
    public string? Description { get; set; }
    public SvgDocument? Glyph { get; set; }
}

/// <summary>A channel pill button (Email, Team chat, Embed) in <see cref="ShareSheet"/>.</summary>
public sealed class ShareSheetChannel
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public string DoneLabel { get; set; } = "Done";
    public SvgDocument? Glyph { get; set; }
}

/// <summary>Payload emitted when <see cref="ShareSheet"/> sends to selected people.</summary>
public sealed record ShareSheetSubmission(IReadOnlyList<ShareSheetPerson> People, ShareSheetAccess? Access);

/// <summary>
/// Morphing share button and panel: stretches into a sharing surface with copyable link, access level picker,
/// quick channel pills, suggested people chips, and a send confirmation card with Undo and Done.
/// </summary>
public sealed partial class ShareSheet : Component
{
    private static readonly IReadOnlyList<ShareSheetPerson> s_defaultPeople =
    [
        new ShareSheetPerson { Id = "maya", Name = "Maya Lin", Role = "Design" },
        new ShareSheetPerson { Id = "devon", Name = "Devon Park", Role = "Engineering" },
        new ShareSheetPerson { Id = "sora", Name = "Sora Chen", Role = "Product" },
        new ShareSheetPerson { Id = "alex", Name = "Alex Rivera", Role = "Motion" },
    ];

    private static readonly IReadOnlyList<ShareSheetAccess> s_defaultAccess =
    [
        new ShareSheetAccess { Value = "invited", Label = "Only invited people", Description = "Can view and comment", Glyph = ArcIcons.Lock },
        new ShareSheetAccess { Value = "workspace", Label = "Workspace members", Description = "Anyone in Arc Studio can edit", Glyph = ArcIcons.Users },
        new ShareSheetAccess { Value = "public", Label = "Anyone with the link", Description = "Public read-only preview", Glyph = ArcIcons.Globe },
    ];

    private static readonly IReadOnlyList<ShareSheetChannel> s_defaultChannels =
    [
        new ShareSheetChannel { Id = "email", Label = "Email", DoneLabel = "Sent", Glyph = ArcIcons.Mail },
        new ShareSheetChannel { Id = "chat", Label = "Team chat", DoneLabel = "Posted", Glyph = ArcIcons.MessageSquare },
        new ShareSheetChannel { Id = "embed", Label = "Embed", DoneLabel = "Copied", Glyph = ArcIcons.Code },
    ];

    private readonly State<bool> _isOpen = new(false);
    private readonly State<bool> _isConfirmed = new(false);
    private readonly State<bool> _linkCopied = new(false);
    private readonly State<string?> _accessValue = new((string?)null);
    private readonly State<string?> _doneChannelId = new((string?)null);
    private readonly State<int> _selectionTick = new(0);
    private readonly State<string?> _hintMessage = new((string?)null);
    private readonly List<string> _selectedIds = [];

    private ShareSheetSubmission? _lastSubmission;
    private IDisposable? _copyTimer;
    private IDisposable? _channelTimer;

    public IReadOnlyList<ShareSheetPerson>? People { get; set; }
    public IReadOnlyList<ShareSheetAccess>? AccessLevels { get; set; }
    public IReadOnlyList<ShareSheetChannel>? Channels { get; set; }
    public string Title { get; set; } = "Q4 Design System";
    public string Link { get; set; } = "https://arc.design/s/q4-system";
    public string Label { get; set; } = "Share";
    public ShareSheetAlign Align { get; set; } = ShareSheetAlign.Start;
    public Action<string, ShareSheetAccess?>? OnLinkCopied { get; set; }
    public Action<ShareSheetChannel>? OnChannelShared { get; set; }
    public Action<ShareSheetSubmission>? OnSent { get; set; }
    public Action<ShareSheetSubmission>? OnSendUndone { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _copyTimer?.Dispose();
        _copyTimer = null;
        _channelTimer?.Dispose();
        _channelTimer = null;
    }

    protected override Node Build()
    {
        var people = People is { Count: > 0 } cp ? cp : s_defaultPeople;
        var accessLevels = AccessLevels is { Count: > 0 } ca ? ca : s_defaultAccess;
        var channels = Channels is { Count: > 0 } cc ? cc : s_defaultChannels;

        bool open = _isOpen.Value;
        bool confirmed = _isConfirmed.Value;
        bool copied = _linkCopied.Value;
        string? doneChannel = _doneChannelId.Value;
        string? hint = _hintMessage.Value;
        _ = _selectionTick.Value;

        string activeAccessVal = _accessValue.Value ?? (accessLevels.Count > 0 ? accessLevels[0].Value : "");
        ShareSheetAccess? activeAccess = null;
        for (int i = 0; i < accessLevels.Count; i++)
        {
            if (string.Equals(accessLevels[i].Value, activeAccessVal, StringComparison.Ordinal))
            {
                activeAccess = accessLevels[i];
                break;
            }
        }

        var tokens = ArcThemeManager.Tokens;
        Node body = !open
            ? BuildTrigger()
            : confirmed
                ? BuildConfirmation(tokens)
                : BuildPanel(people, accessLevels, channels, activeAccess, copied, doneChannel, hint, tokens);

        string alignClass = Align switch
        {
            ShareSheetAlign.End => "items-end",
            ShareSheetAlign.Center => "items-center",
            _ => "items-start",
        };

        var root = new Div
        {
            Class = ArcSpecialParts.Cn("inline-flex flex-col", alignClass),
            OnKeyDown = e =>
            {
                if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && _isOpen.Peek())
                {
                    e.PreventDefault();
                    CloseSheet();
                }
            },
            Children = [body],
        };

        var styled = ArcSpecialParts.Style(root, "arc-share-sheet", "relative inline-flex", Class, Rest);
        styled.Attributes["data-state"] = !open ? "closed" : confirmed ? "confirmed" : "open";
        return styled;
    }

    private Node BuildTrigger()
    {
        var btn = new UIButton
        {
            Class = "inline-flex h-10 items-center gap-2 rounded-pill border border-border-strong bg-surface-raised px-4 text-xs font-semibold text-foreground shadow-raised hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ =>
            {
                _isOpen.Value = true;
                _isConfirmed.Value = false;
                _hintMessage.Value = null;
            },
            Children =
            [
                ArcSpecialParts.Glyph(ArcIcons.Share2, "size-4 pointer-events-none"),
                new UIText(Label),
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-share-sheet-trigger";
        return btn;
    }

    private Node BuildPanel(
        IReadOnlyList<ShareSheetPerson> people,
        IReadOnlyList<ShareSheetAccess> accessLevels,
        IReadOnlyList<ShareSheetChannel> channels,
        ShareSheetAccess? activeAccess,
        bool copied,
        string? doneChannel,
        string? hint,
        ArcDesignTokens tokens)
    {
        var header = new Div
        {
            Class = "flex items-center justify-between gap-2 px-4 pt-3.5 pb-2.5 border-b border-border-subtle",
            Children =
            [
                new UIText(FormattableString.Invariant($"Share \"{Title}\"")) { Class = "text-sm font-semibold text-foreground truncate" },
                BuildCloseBtn(),
            ],
        };

        // Copy link bar
        var copyBtn = new UIButton
        {
            Class = ArcSpecialParts.Cn(
                "inline-flex items-center gap-1.5 rounded-pill px-3 py-1.5 text-xs font-semibold transition-colors cursor-pointer shrink-0 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                copied ? "bg-success text-accent-foreground" : "bg-foreground text-background hover:opacity-90"),
            OnClick = _ => CopyLink(activeAccess),
            Children =
            [
                ArcSpecialParts.Glyph(copied ? ArcIcons.Check : ArcIcons.Copy, "size-3.5 pointer-events-none"),
                new UIText(copied ? "Copied" : "Copy"),
            ],
        };
        copyBtn.Attributes["type"] = "button";
        copyBtn.Attributes["data-slot"] = "arc-share-sheet-copy";

        var linkBar = new Div
        {
            Class = "flex items-center justify-between gap-2 rounded-control border border-border bg-surface px-3 py-1.5",
            Children =
            [
                new UIText(Link) { Class = "text-xs text-secondary truncate font-mono" },
                copyBtn,
            ],
        };

        // Access levels
        var accessList = new Div { Class = "flex flex-col gap-1" };
        for (int i = 0; i < accessLevels.Count; i++)
        {
            var level = accessLevels[i];
            bool selected = activeAccess is not null && string.Equals(level.Value, activeAccess.Value, StringComparison.Ordinal);
            var rowBtn = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "flex items-center justify-between gap-2.5 rounded-control px-2.5 py-2 text-left transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected ? "bg-accent-subtle text-foreground" : "hover:bg-surface-muted/70 text-secondary"),
                OnClick = _ => _accessValue.Value = level.Value,
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2.5 min-w-0",
                        Children =
                        [
                            ArcSpecialParts.Glyph(level.Glyph ?? ArcIcons.Lock, "size-4 shrink-0"),
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new UIText(level.Label) { Class = "text-xs font-medium text-foreground truncate" },
                                    new UIText(level.Description ?? "") { Class = "text-[11px] text-muted truncate" },
                                ],
                            },
                        ],
                    },
                    selected ? ArcSpecialParts.Glyph(ArcIcons.Check, "size-4 text-accent shrink-0") : new Div { Class = "size-4 shrink-0" },
                ],
            };
            rowBtn.Attributes["type"] = "button";
            rowBtn.Attributes["data-slot"] = "arc-share-sheet-access";
            accessList.Children.Add(rowBtn);
        }

        // Channel pills
        var channelRow = new Div { Class = "flex flex-wrap gap-1.5" };
        for (int i = 0; i < channels.Count; i++)
        {
            var ch = channels[i];
            bool isDone = string.Equals(ch.Id, doneChannel, StringComparison.Ordinal);
            var chBtn = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "inline-flex items-center gap-1.5 rounded-pill border px-3 py-1 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isDone ? "border-success/40 bg-success-subtle text-success" : "border-border bg-surface text-foreground hover:bg-surface-muted"),
                OnClick = _ => ShareToChannel(ch),
                Children =
                [
                    ArcSpecialParts.Glyph(isDone ? ArcIcons.Check : (ch.Glyph ?? ArcIcons.Share2), "size-3.5 pointer-events-none"),
                    new UIText(isDone ? ch.DoneLabel : ch.Label),
                ],
            };
            chBtn.Attributes["type"] = "button";
            chBtn.Attributes["data-slot"] = "arc-share-sheet-channel";
            channelRow.Children.Add(chBtn);
        }

        // People avatars
        var peopleRow = new Div { Class = "flex flex-wrap gap-2" };
        for (int i = 0; i < people.Count; i++)
        {
            var person = people[i];
            bool picked = _selectedIds.Contains(person.Id);
            Color avColor = ArcSpecialParts.SeriesColor(tokens, i, person.AccentColor);
            var pBtn = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "flex items-center gap-2 rounded-pill border py-1 pl-1 pr-2.5 text-xs transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    picked
                        ? "border-accent bg-accent-subtle text-foreground font-medium"
                        : "border-border bg-surface text-secondary hover:bg-surface-muted"),
                OnClick = _ => TogglePerson(person.Id),
                Children =
                [
                    new Div
                    {
                        Style = FormattableString.Invariant($"background-color: {ArcSpecialParts.CssColor(avColor)};"),
                        Class = "flex size-6 items-center justify-center rounded-pill text-[10px] font-semibold text-accent-foreground",
                        Children = [new UIText(picked ? "✓" : person.Initials)],
                    },
                    new UIText(person.ShortName),
                ],
            };
            pBtn.Attributes["type"] = "button";
            pBtn.Attributes["data-slot"] = "arc-share-sheet-person";
            peopleRow.Children.Add(pBtn);
        }

        int count = _selectedIds.Count;
        string sendLabel = count == 0
            ? "Send"
            : count == 1
                ? "Send to 1 person"
                : FormattableString.Invariant($"Send to {count} people");

        var sendBtn = new UIButton
        {
            Class = "w-full rounded-control bg-accent px-4 py-2 text-xs font-semibold text-accent-foreground hover:bg-accent-strong transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => SendShare(people, activeAccess),
            Children = [new UIText(sendLabel)],
        };
        sendBtn.Attributes["type"] = "button";
        sendBtn.Attributes["data-slot"] = "arc-share-sheet-send";

        var bodyChildren = new NodeList(7);
        bodyChildren.Add(linkBar);
        bodyChildren.Add(accessList);
        bodyChildren.Add(channelRow);
        bodyChildren.Add(new Div
        {
            Class = "flex flex-col gap-1.5",
            Children =
            [
                new UIText("Suggested people") { Class = "text-[11px] font-medium text-muted uppercase tracking-wide" },
                peopleRow,
            ],
        });
        if (!string.IsNullOrEmpty(hint))
        {
            bodyChildren.Add(new UIText(hint) { Class = "text-xs text-warning" });
        }
        bodyChildren.Add(sendBtn);

        var panel = new Div
        {
            Class = "w-[360px] overflow-hidden rounded-panel border border-border-strong bg-surface-raised shadow-floating",
            Children =
            [
                header,
                new Div { Class = "flex flex-col gap-3 p-4", Children = bodyChildren },
            ],
        };
        panel.Attributes["data-slot"] = "arc-share-sheet-panel";
        return panel;
    }

    private Node BuildConfirmation(ArcDesignTokens tokens)
    {
        var sub = _lastSubmission;
        string heading = sub is null || sub.People.Count == 0
            ? "Shared"
            : sub.People.Count == 1
                ? FormattableString.Invariant($"Shared with {sub.People[0].Name}")
                : FormattableString.Invariant($"Shared with {sub.People[0].ShortName} and {sub.People.Count - 1} others");

        string detail = sub?.Access is { } a ? FormattableString.Invariant($"{a.Label} · {a.Description}") : "Link access updated";

        var badgeCanvas = new PaintSurface((dc, rect) =>
        {
            var c = rect.Center;
            ArcSpecialParts.DrawCircle(dc, c.X, c.Y, 18f, ArcSpecialParts.WithAlpha(tokens.Success, 0.16f));
            ArcSpecialParts.StrokeCircle(dc, c.X, c.Y, 17f, tokens.Success, new Stroke(1.5f));
        })
        {
            Width = 40f,
            Height = 40f,
            Class = "block",
        };

        var undoBtn = new UIButton
        {
            Class = "rounded-pill border border-border bg-surface px-3.5 py-1.5 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => UndoShare(),
            Children = [new UIText("Undo")],
        };
        undoBtn.Attributes["type"] = "button";
        undoBtn.Attributes["data-slot"] = "arc-share-sheet-undo";

        var doneBtn = new UIButton
        {
            Class = "rounded-pill bg-foreground px-4 py-1.5 text-xs font-semibold text-background hover:opacity-90 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => CloseSheet(),
            Children = [new UIText("Done")],
        };
        doneBtn.Attributes["type"] = "button";
        doneBtn.Attributes["data-slot"] = "arc-share-sheet-done";

        var panel = new Div
        {
            Class = "flex w-[340px] flex-col gap-3 rounded-panel border border-border-strong bg-surface-raised p-4 shadow-floating",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "relative flex size-10 shrink-0 items-center justify-center",
                            Children =
                            [
                                badgeCanvas,
                                new Div
                                {
                                    Class = "absolute inset-0 flex items-center justify-center text-success pointer-events-none",
                                    Children = [ArcSpecialParts.Glyph(ArcIcons.Check, "size-4")],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new UIText(heading) { Class = "text-sm font-semibold text-foreground truncate" },
                                new UIText(detail) { Class = "text-xs text-muted truncate" },
                            ],
                        },
                    ],
                },
                new Div { Class = "flex items-center justify-end gap-2", Children = [undoBtn, doneBtn] },
            ],
        };
        panel.Attributes["data-slot"] = "arc-share-sheet-panel";
        return panel;
    }

    private UIButton BuildCloseBtn()
    {
        var btn = new UIButton
        {
            Class = "flex size-7 items-center justify-center rounded-control text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => CloseSheet(),
            Children = [ArcSpecialParts.Glyph(ArcIcons.X, "size-4 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = "Close";
        return btn;
    }

    private void TogglePerson(string id)
    {
        int idx = _selectedIds.IndexOf(id);
        if (idx >= 0) _selectedIds.RemoveAt(idx);
        else _selectedIds.Add(id);
        _hintMessage.Value = null;
        _selectionTick.Update(v => v + 1);
    }

    private void CopyLink(ShareSheetAccess? access)
    {
        _linkCopied.Value = true;
        OnLinkCopied?.Invoke(Link, access);
        _copyTimer?.Dispose();
        _copyTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(1800), () =>
        {
            _linkCopied.Value = false;
        });
    }

    private void ShareToChannel(ShareSheetChannel ch)
    {
        _doneChannelId.Value = ch.Id;
        OnChannelShared?.Invoke(ch);
        _channelTimer?.Dispose();
        _channelTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(1800), () =>
        {
            _doneChannelId.Value = null;
        });
    }

    private void SendShare(IReadOnlyList<ShareSheetPerson> people, ShareSheetAccess? access)
    {
        if (_selectedIds.Count == 0)
        {
            _hintMessage.Value = "Select at least one person to send.";
            return;
        }
        var picked = new List<ShareSheetPerson>(_selectedIds.Count);
        for (int i = 0; i < _selectedIds.Count; i++)
        {
            for (int j = 0; j < people.Count; j++)
            {
                if (string.Equals(people[j].Id, _selectedIds[i], StringComparison.Ordinal))
                {
                    picked.Add(people[j]);
                    break;
                }
            }
        }
        _lastSubmission = new ShareSheetSubmission(picked, access);
        _isConfirmed.Value = true;
        OnSent?.Invoke(_lastSubmission);
    }

    private void UndoShare()
    {
        if (_lastSubmission is { } sub)
        {
            OnSendUndone?.Invoke(sub);
        }
        _isConfirmed.Value = false;
    }

    private void CloseSheet()
    {
        _isOpen.Value = false;
        _isConfirmed.Value = false;
        _selectedIds.Clear();
        _hintMessage.Value = null;
        _selectionTick.Update(v => v + 1);
    }
}
