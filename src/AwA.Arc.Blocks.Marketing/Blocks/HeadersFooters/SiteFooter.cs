// Ported from Arc's free site-footer block (MIT, Copyright (c) 2026 Elia Kuratli).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Presentation variant of <see cref="SiteFooter"/>.</summary>
public enum SiteFooterVariant
{
    /// <summary>Link columns beside brand intro and inline newsletter signup, plus legal/status/social row.</summary>
    Columns,
    /// <summary>Quiet two-row layout: brand + single link row, then copyright + status + social.</summary>
    Minimal,
    /// <summary>Columns layout closing with an oversized, bottom-cropped, vertically fading Arc arch in brand gradient.</summary>
    Logo,
}

/// <summary>Status indicator dot tone in <see cref="SiteFooter"/>.</summary>
public enum SiteStatusTone
{
    Success,
    Warning,
    Danger,
}

/// <summary>Link origin kind in <see cref="SiteFooter"/>.</summary>
public enum SiteFooterNavigationKind
{
    Brand,
    Column,
    Legal,
    Social,
    Status,
}

/// <summary>One footer link.</summary>
public sealed record SiteFooterLink(string Label, string? Href = null, bool IsExternal = false);

/// <summary>One titled column of footer links.</summary>
public sealed record SiteFooterColumn(string Title, IReadOnlyList<SiteFooterLink> Links);

/// <summary>Navigation event payload emitted by <see cref="SiteFooter"/>.</summary>
public sealed record SiteFooterNavigateEventArgs(SiteFooterLink Link, SiteFooterNavigationKind Kind);

/// <summary>
/// Faithful marketing website footer matching official <c>uiarc.dev/components/blocks/site-footer</c>:
/// <see cref="SiteFooterVariant.Columns"/>, <see cref="SiteFooterVariant.Minimal"/>, and
/// <see cref="SiteFooterVariant.Logo"/> (with 900ms rising oversized fading brand-gradient arch mark),
/// inline validated newsletter signup with loading and confirmation morph, status dot with halo ring,
/// and outward-nudging external arrows.
/// </summary>
public sealed partial class SiteFooter : Component
{
    private enum SubscribePhase { Idle, Sending, Done }

    private readonly State<string> _email = new("");
    private readonly State<SubscribePhase> _phase = new(SubscribePhase.Idle);
    private readonly State<string?> _error = new((string?)null);
    private readonly State<string?> _confirmedEmail = new((string?)null);
    private readonly State<bool> _touched = new(false);

    // Oversized arch rise-in (900ms ease.enter: opacity 0->1, Y 40->0) on Logo variant
    private readonly Ref<Element> _archSurfaceRef = new();
    private Action<DrawingSurfacePaintContext>? _archPaintDelegate;
    private double _archElapsed;
    private bool _archRevealed;
    private IDisposable? _frameSchedule;
    private Action? _tickAction;

    // Async simulated delay timer
    private IDisposable? _sendTimer;
    private CancellationTokenSource? _sendCts;

    internal int BuildCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;

    public SiteFooterVariant Variant { get; set; } = SiteFooterVariant.Columns;
    public string BrandName { get; set; } = "Arc";
    public string? BrandHref { get; set; }
    public string? Tagline { get; set; } = "Interface components that move with intent.";
    public IReadOnlyList<SiteFooterColumn>? Columns { get; set; }
    public IReadOnlyList<SiteFooterLink>? Links { get; set; }
    public IReadOnlyList<SiteFooterLink>? LegalLinks { get; set; }
    public IReadOnlyList<SiteFooterLink>? SocialLinks { get; set; }
    public bool IsNewsletterVisible { get; set; } = true;
    public string NewsletterTitle { get; set; } = "Get the monthly release notes";
    public string NewsletterDescription { get; set; } = "One email a month. Unsubscribe anytime.";
    public string NewsletterPlaceholder { get; set; } = "you@example.com";
    public string NewsletterSubscribeLabel { get; set; } = "Subscribe";
    public string NewsletterSubscribedLabel { get; set; } = "Subscribed";
    public Func<string, CancellationToken, Task>? SubscribeAsync { get; set; }
    public bool IsStatusVisible { get; set; } = true;
    public string StatusLabel { get; set; } = "All systems normal";
    public SiteStatusTone StatusTone { get; set; } = SiteStatusTone.Success;
    public string? StatusHref { get; set; }
    public int? Year { get; set; }
    public bool ShowTopBorder { get; set; } = true;
    public bool CompactLayout { get; set; }
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<SiteFooterNavigateEventArgs>? OnNavigate { get; set; }
    public Action<string>? OnSubscribed { get; set; }
    public Action<SiteFooter>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;
    private bool Animates => EffectiveMotionLevel == ArcMotionLevel.Full;

    protected override void OnMount()
    {
        base.OnMount();
        if (Variant == SiteFooterVariant.Logo) StartArchReveal();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopArchLoop();
        _sendTimer?.Dispose();
        _sendTimer = null;
        _sendCts?.Cancel();
        _sendCts?.Dispose();
        _sendCts = null;
        base.OnUnmount();
    }

    private void StartArchReveal()
    {
        if (!Animates)
        {
            _archElapsed = 0.9;
            _archRevealed = true;
            InvalidateArch();
            return;
        }
        _archElapsed = 0;
        _archRevealed = false;
        EnsureArchLoop();
    }

    private void EnsureArchLoop()
    {
        if (_frameSchedule is not null || !IsMounted) return;
        var clock = Root?.Clock;
        if (clock is null) { _archElapsed = 0.9; _archRevealed = true; InvalidateArch(); return; }
        _tickAction ??= OnArchTick;
        _frameSchedule = clock.Schedule(SiteMotion.FrameStep, _tickAction);
    }

    private void StopArchLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
    }

    private void OnArchTick()
    {
        _frameSchedule = null;
        if (!IsMounted) return;
        _archElapsed += 1.0 / 60.0;
        if (_archElapsed >= 0.9)
        {
            _archElapsed = 0.9;
            _archRevealed = true;
            InvalidateArch();
            return;
        }
        InvalidateArch();
        EnsureArchLoop();
    }

    private void InvalidateArch() => (_archSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void PaintArch(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        double p = Animates ? SiteMotion.EaseEnter(_archElapsed / 0.9) : 1.0;
        float alpha = (float)p;
        float offsetY = (float)((1.0 - p) * 40.0);
        SiteArtwork.PaintFooterLogoArch(ctx.DrawingContext, ctx.ContentBox, tokens, alpha, offsetY);
    }

    private IReadOnlyList<SiteFooterColumn> EffectiveColumns() =>
        Columns is { Count: > 0 } custom ? custom : DefaultColumns;

    private IReadOnlyList<SiteFooterLink> EffectiveLegal() =>
        LegalLinks is { Count: > 0 } custom ? custom : DefaultLegalLinks;

    private IReadOnlyList<SiteFooterLink> EffectiveSocial() =>
        SocialLinks is { Count: > 0 } custom ? custom : DefaultSocialLinks;

    private static SiteFooterLink[]? s_defaultMinimalLinks;

    private IReadOnlyList<SiteFooterLink> EffectiveMinimalLinks()
    {
        if (Links is { Count: > 0 } custom) return custom;
        if (Columns is not { Count: > 0 } && LegalLinks is not { Count: > 0 })
        {
            return s_defaultMinimalLinks ??=
            [
                DefaultColumns[0].Links[0],
                DefaultColumns[1].Links[0],
                DefaultColumns[2].Links[0],
                DefaultLegalLinks[0],
                DefaultLegalLinks[1],
            ];
        }
        var cols = EffectiveColumns();
        var legal = EffectiveLegal();
        var result = new List<SiteFooterLink>(cols.Count + 2);
        for (int i = 0; i < cols.Count; i++)
            if (cols[i].Links.Count > 0) result.Add(cols[i].Links[0]);
        for (int i = 0; i < Math.Min(2, legal.Count); i++)
            result.Add(legal[i]);
        return result;
    }

    private void ValidateEmail(string raw, bool force)
    {
        string trimmed = raw.Trim();
        if (trimmed.Length == 0)
            _error.Value = force ? "Enter your email address" : null;
        else if (!SiteEmail.IsValid(trimmed))
            _error.Value = "That email doesn't look right";
        else
            _error.Value = null;
    }

    private void SubmitNewsletter()
    {
        if (_phase.Peek() != SubscribePhase.Idle) return;
        _touched.Value = true;
        string trimmed = _email.Peek().Trim();
        ValidateEmail(trimmed, force: true);
        if (_error.Peek() is not null) return;

        _phase.Value = SubscribePhase.Sending;
        _error.Value = null;

        if (SubscribeAsync is { } handler)
        {
            _sendCts?.Cancel();
            _sendCts?.Dispose();
            _sendCts = new CancellationTokenSource();
            var ct = _sendCts.Token;
            _ = RunCustomSubscribeAsync(handler, trimmed, ct);
        }
        else if (Root?.Clock is { } clock)
        {
            _sendTimer?.Dispose();
            _sendTimer = clock.Schedule(TimeSpan.FromMilliseconds(900), () =>
            {
                _sendTimer = null;
                if (!IsMounted) return;
                CompleteSubscribe(trimmed);
            });
        }
        else
        {
            CompleteSubscribe(trimmed);
        }
    }

    private async Task RunCustomSubscribeAsync(Func<string, CancellationToken, Task> handler, string email, CancellationToken ct)
    {
        try
        {
            await handler(email, ct);
            if (ct.IsCancellationRequested || !IsMounted) return;
            CompleteSubscribe(email);
        }
        catch (OperationCanceledException)
        {
        }
        catch
        {
            if (!IsMounted) return;
            _phase.Value = SubscribePhase.Idle;
            _error.Value = "We couldn't subscribe you. Try again in a moment";
        }
    }

    private void CompleteSubscribe(string email)
    {
        _confirmedEmail.Value = email;
        _phase.Value = SubscribePhase.Done;
        _error.Value = null;
        OnSubscribed?.Invoke(email);
    }

    private void FireNavigate(SiteFooterLink link, SiteFooterNavigationKind kind) =>
        OnNavigate?.Invoke(new SiteFooterNavigateEventArgs(link, kind));

    private Node BuildLinkButton(SiteFooterLink link, SiteFooterNavigationKind kind, string extraClass = "")
    {
        var kids = new NodeList { new UIText(link.Label) };
        if (link.IsExternal)
        {
            kids.Add(BlockParts.Glyph(SiteArtwork.ArrowUpRightSvg, "size-[13px] text-muted shrink-0"));
        }
        var btn = new UIButton
        {
            Class = BlockParts.Cn(
                "border-0 bg-transparent inline-flex items-center gap-[3px] py-0.5 text-[13.5px] text-secondary hover:text-foreground cursor-pointer transition-colors",
                extraClass),
            OnClick = _ => FireNavigate(link, kind),
            Children = kids,
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    private Node BuildStatusBadge()
    {
        string dotBg = StatusTone switch
        {
            SiteStatusTone.Warning => "bg-warning",
            SiteStatusTone.Danger => "bg-danger",
            _ => "bg-success",
        };
        string haloBg = StatusTone switch
        {
            SiteStatusTone.Warning => "bg-warning/20",
            SiteStatusTone.Danger => "bg-danger/20",
            _ => "bg-success/20",
        };

        var btn = new UIButton
        {
            Class = "border-0 bg-transparent inline-flex items-center gap-2 text-[13.5px] text-secondary hover:text-foreground cursor-pointer transition-colors",
            OnClick = _ => FireNavigate(new SiteFooterLink(StatusLabel, StatusHref), SiteFooterNavigationKind.Status),
            Children =
            [
                new Div
                {
                    Class = $"flex items-center justify-center size-[13px] rounded-full {haloBg} shrink-0",
                    Children = [new Div { Class = $"size-[7px] rounded-full {dotBg}" }],
                },
                new UIText(StatusLabel),
            ],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    private Node BuildBrandButton()
    {
        var btn = new UIButton
        {
            Class = "border-0 bg-transparent inline-flex items-center gap-2 text-[15px] font-medium text-foreground hover:opacity-85 cursor-pointer transition-opacity w-fit",
            OnClick = _ => FireNavigate(new SiteFooterLink(BrandName, BrandHref), SiteFooterNavigationKind.Brand),
            Children =
            [
                BlockParts.Glyph(SiteArtwork.ArcMarkSvg, "size-[22px] text-foreground shrink-0"),
                new UIText(BrandName) { Class = "tracking-tight font-medium text-foreground" },
            ],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    private Node BuildNewsletterBox()
    {
        var phase = _phase.Value;
        string? err = _error.Value;
        string? confirmed = _confirmedEmail.Value;
        bool isDone = phase == SubscribePhase.Done;
        bool isSending = phase == SubscribePhase.Sending;

        string pillBorder = err is not null
            ? "border-danger"
            : isDone
                ? "border-success/50"
                : "border-border focus-within:border-border-strong";

        var submitBtn = new UIButton
        {
            Class = BlockParts.Cn(
                "border-0 inline-flex items-center justify-center gap-1.5 h-[34px] px-3.5 rounded-[11px] text-xs font-medium shrink-0 transition-colors",
                isDone
                    ? "bg-success/15 text-success cursor-default"
                    : "bg-foreground text-background hover:opacity-90 cursor-pointer"),
            OnClick = _ => SubmitNewsletter(),
            Children = isDone
                ? [BlockParts.Glyph(ArcIcons.Check, "size-3.5"), new UIText(NewsletterSubscribedLabel)]
                : isSending
                    ? [new UIText("Subscribing…")]
                    : [new UIText(NewsletterSubscribeLabel)],
        };
        submitBtn.Attributes["type"] = "button";

        string msgText = err is not null
            ? err
            : isDone && confirmed is not null
                ? $"Check {confirmed} to confirm"
                : NewsletterDescription;
        string msgTone = err is not null ? "text-danger" : isDone ? "text-success" : "text-muted";

        return new Div
        {
            Class = CompactLayout ? "flex flex-col gap-2 mt-5 w-full" : "flex flex-col gap-2 mt-5 max-w-[400px] w-full",
            Children =
            [
                new UIText(NewsletterTitle) { Class = "text-[13.5px] font-medium text-foreground" },
                new Div
                {
                    Class = $"flex items-center gap-2 h-10 rounded-[14px] border {pillBorder} bg-surface pl-4 pr-[3px] transition-colors",
                    Children =
                    [
                        new Input
                        {
                            Value = _email.Value,
                            ValueChanged = v =>
                            {
                                _email.Value = v;
                                if (_touched.Peek()) ValidateEmail(v, force: false);
                                else if (_error.Peek() is not null) _error.Value = null;
                            },
                            Placeholder = NewsletterPlaceholder,
                            InputType = "email",
                            Disabled = isSending || isDone,
                            Class = "flex-1 min-w-0 border-0 bg-transparent shadow-none h-full text-[13.5px]",
                        },
                        submitBtn,
                    ],
                },
                new UIText(msgText) { Class = $"min-h-[20px] text-xs leading-5 {msgTone}" },
            ],
        };
    }

    protected override Node Build()
    {
        BuildCount++;
        int year = Year ?? DateTime.Now.Year;
        string copyright = $"© {year} {BrandName}";
        var legal = EffectiveLegal();
        var social = EffectiveSocial();

        var socialRow = new NodeList();
        if (IsStatusVisible) socialRow.Add(BuildStatusBadge());
        var socialLinks = new NodeList();
        for (int i = 0; i < social.Count; i++)
            socialLinks.Add(BuildLinkButton(social[i], SiteFooterNavigationKind.Social));
        socialRow.Add(new Div { Class = "flex flex-wrap items-center gap-x-4 gap-y-1", Children = socialLinks });

        if (Variant == SiteFooterVariant.Minimal)
        {
            var mLinks = EffectiveMinimalLinks();
            var mLinkNodes = new NodeList(mLinks.Count);
            for (int i = 0; i < mLinks.Count; i++)
                mLinkNodes.Add(BuildLinkButton(mLinks[i], SiteFooterNavigationKind.Column));

            string minCopy = string.IsNullOrEmpty(Tagline) ? copyright : $"{copyright}. {Tagline}";

            var minRoot = new Div
            {
                Class = BlockParts.Cn(
                    "w-full bg-background px-6 pt-8 pb-6 flex flex-col overflow-hidden",
                    ShowTopBorder ? "border-t border-border" : "",
                    Class),
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-x-6 gap-y-3",
                        Children =
                        [
                            BuildBrandButton(),
                            new Div { Class = "flex flex-wrap items-center gap-x-5 gap-y-1.5", Children = mLinkNodes },
                        ],
                    },
                    new Div
                    {
                        Class = CompactLayout
                            ? "mt-6 pt-5 border-t border-border-subtle flex flex-col items-start gap-3"
                            : "mt-6 pt-5 border-t border-border-subtle flex flex-wrap items-center justify-between gap-x-6 gap-y-3",
                        Children =
                        [
                            new UIText(minCopy) { Class = "text-[13.5px] text-muted" },
                            new Div { Class = "flex flex-wrap items-center gap-x-5 gap-y-2", Children = socialRow },
                        ],
                    },
                ],
            };
            minRoot.Attributes["data-slot"] = "arc-block-site-footer";
            if (Rest is not null) foreach (var kv in Rest) minRoot.Attributes[kv.Key] = kv.Value?.ToString() ?? "";
            return minRoot;
        }

        // Columns & Logo layouts share the top brand+columns section and bottom legal bar
        var introKids = new NodeList { BuildBrandButton() };
        if (!string.IsNullOrEmpty(Tagline))
            introKids.Add(new UIText(Tagline) { Class = "max-w-[320px] text-[13.5px] leading-relaxed text-secondary" });
        if (Variant == SiteFooterVariant.Columns && IsNewsletterVisible)
            introKids.Add(BuildNewsletterBox());

        var cols = EffectiveColumns();
        var colNodes = new NodeList(cols.Count);
        for (int c = 0; c < cols.Count; c++)
        {
            var col = cols[c];
            var linkNodes = new NodeList(col.Links.Count);
            for (int li = 0; li < col.Links.Count; li++)
                linkNodes.Add(BuildLinkButton(col.Links[li], SiteFooterNavigationKind.Column));

            colNodes.Add(new Div
            {
                Class = "flex flex-col",
                Children =
                [
                    new UIText(col.Title) { Class = "text-[13.5px] font-medium text-foreground mb-3" },
                    new Div { Class = "flex flex-col gap-2 items-start", Children = linkNodes },
                ],
            });
        }

        var legalNodes = new NodeList(legal.Count);
        for (int i = 0; i < legal.Count; i++)
            legalNodes.Add(BuildLinkButton(legal[i], SiteFooterNavigationKind.Legal));

        var footerKids = new NodeList
        {
            new Div
            {
                Class = CompactLayout
                    ? "flex flex-col gap-10"
                    : "grid grid-cols-[minmax(0,360px)_1fr] gap-12 items-start",
                Children =
                [
                    new Div { Class = "flex flex-col gap-3", Children = introKids },
                    new Div
                    {
                        Class = CompactLayout ? "grid grid-cols-2 gap-x-4 gap-y-8" : "grid grid-cols-3 gap-6",
                        Children = colNodes,
                    },
                ],
            },
            new Div
            {
                Class = CompactLayout
                    ? "mt-12 pt-5 border-t border-border-subtle flex flex-col items-start gap-3"
                    : "mt-12 pt-5 border-t border-border-subtle flex flex-wrap items-center justify-between gap-x-6 gap-y-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-x-5 gap-y-2",
                        Children =
                        [
                            new UIText(copyright) { Class = "text-[13.5px] text-muted" },
                            new Div { Class = "flex flex-wrap items-center gap-x-4 gap-y-1", Children = legalNodes },
                        ],
                    },
                    new Div { Class = "flex flex-wrap items-center gap-x-5 gap-y-2", Children = socialRow },
                ],
            },
        };

        if (Variant == SiteFooterVariant.Logo)
        {
            UseEffect(() =>
            {
                if (!_archRevealed) StartArchReveal();
                return null;
            }, Variant);

            _archPaintDelegate ??= PaintArch;
            footerKids.Add(new Div
            {
                Class = "mt-8 -mx-6 h-[270px] overflow-hidden",
                Children =
                [
                    new DrawingSurface(_archPaintDelegate)
                    {
                        Ref = _archSurfaceRef,
                        ClipToBounds = true,
                        Class = "w-full h-full block",
                    },
                ],
            });
        }

        var root = new Div
        {
            Class = BlockParts.Cn(
                Variant == SiteFooterVariant.Logo
                    ? "w-full bg-background px-6 pt-12 pb-0 flex flex-col overflow-hidden"
                    : "w-full bg-background px-6 pt-12 pb-6 flex flex-col overflow-hidden",
                ShowTopBorder ? "border-t border-border" : "",
                Class),
            Children = footerKids,
        };
        root.Attributes["data-slot"] = "arc-block-site-footer";
        if (Rest is not null) foreach (var kv in Rest) root.Attributes[kv.Key] = kv.Value?.ToString() ?? "";
        return root;
    }

    public static IReadOnlyList<SiteFooterColumn> DefaultColumns { get; } =
    [
        new("Product", [new("Components"), new("Blocks"), new("Templates"), new("Pricing")]),
        new("Resources", [new("Documentation"), new("Changelog"), new("Guides"), new("Figma kit", IsExternal: true)]),
        new("Company", [new("About"), new("Customers"), new("Careers"), new("Contact")]),
    ];

    public static IReadOnlyList<SiteFooterLink> DefaultLegalLinks { get; } =
    [
        new("Privacy"),
        new("Terms"),
        new("Licenses"),
    ];

    public static IReadOnlyList<SiteFooterLink> DefaultSocialLinks { get; } =
    [
        new("X", IsExternal: true),
        new("GitHub", IsExternal: true),
        new("LinkedIn", IsExternal: true),
    ];
}
