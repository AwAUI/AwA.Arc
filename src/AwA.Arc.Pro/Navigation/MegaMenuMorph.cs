using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Pro;

/// <summary>Single navigation link card inside a <see cref="MegaMenuMorph"/> section.</summary>
public sealed record MegaMenuLink(
    string Title,
    string Description,
    SvgDocument? Icon = null,
    string? Badge = null,
    Action? OnClick = null);

/// <summary>Top-level navigation section in <see cref="MegaMenuMorph"/>.</summary>
public sealed record MegaMenuSection(
    string Id,
    string Label,
    IReadOnlyList<MegaMenuLink> Links,
    int Columns = 2,
    double PanelWidth = 520,
    string? FeaturedTitle = null,
    string? FeaturedDescription = null,
    string? GroupHeading = null,
    string? FeaturedCta = null,
    string? FooterText = null);

/// <summary>Action button rendered at the trailing end of the <see cref="MegaMenuMorph"/> header bar.</summary>
public sealed record MegaMenuAction(
    string Label,
    bool Primary = false,
    Action? OnClick = null);

/// <summary>
/// Arc Pro site header whose menus share one floating morphing surface (matching official Arc UI &amp; AtomUI.Arc):
/// hovering any trigger glides the highlight pill on <see cref="ArcMotionPresets.Snappy"/>, floats the panel over
/// page content with 60fps <c>SpringSpec.FromVisual(0.38, 0)</c> morphing of <c>(X, Width, Height)</c> and caret,
/// simultaneously crossfade-slides the leaving and entering pages 36px from the arrival direction, and fades/lifts
/// cleanly on open and close.
/// </summary>
public sealed partial class MegaMenuMorph : Component
{
    private static readonly SpringSpec MorphSpring = SpringSpec.FromVisual(0.38, 0.0); // AtomUI.Arc MegaMenuMorphStage.MorphSpring
    private static readonly SpringSpec PillSpring = ArcMotionPresets.Snappy;           // visualDuration: 0.26, bounce: 0.12
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    private const double EnterDurationSec = 0.20;
    private const double ExitDurationSec = 0.15;
    private const double SwapDurationSec = 0.28;
    private const double SlideDistancePx = 36.0;

    private readonly State<int> _activeIndex = new(-1);
    private readonly State<int> _animTick = new(0);

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _barRef = new();
    private readonly Ref<Element> _activePageRef = new();
    private Dictionary<int, Ref<Element>>? _triggerRefs;
    private Dictionary<int, Ref<Element>>? _plainRefs;
    private readonly Dictionary<string, double> _measuredHeights = new(StringComparer.Ordinal);

    private IDisposable? _closeTimer;
    private IDisposable? _animTimer;
    private TimeSpan _lastAnimTime;
    private bool _hasLastAnimTime;

    // 60fps highlight pill spring state (tracks both section triggers and plain links)
    private double _pillX, _pillW, _pillVx, _pillVw;
    private double _pillTx, _pillTw;
    private double _pillOpacity;
    private bool _pillVisible;
    private bool _pillInitialized;

    // 60fps floating panel morph spring state (X, Width, Height, CaretX, Presence)
    private double _panelX, _panelW, _panelH, _caretX;
    private double _panelVx, _panelVw, _panelVh, _caretVx;
    private double _panelTx, _panelTw, _panelTh, _caretTx;
    private bool _panelInitialized;
    private double _presence; // 0..1 open/close presence

    // Simultaneous dual-page directional crossfade state
    private int _renderedIndex = -1; // held while fading out on close
    private int _leavingIndex = -1;
    private int _direction = 1;
    private double _swapProgress = 1.0; // 0..1

    public string? BrandName { get; set; }
    public IReadOnlyList<MegaMenuSection> Sections { get; set; } = Array.Empty<MegaMenuSection>();
    public IReadOnlyList<string>? PlainLinks { get; set; }
    public IReadOnlyList<MegaMenuAction>? Actions { get; set; }
    public string? CurrentSectionId { get; set; }
    public bool ShowSafeArea { get; set; }
    public Action<MegaMenuLink>? OnLinkSelect { get; set; }
    public Action<string>? OnNavigate { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _closeTimer?.Dispose();
        _closeTimer = null;
        _animTimer?.Dispose();
        _animTimer = null;
        _hasLastAnimTime = false;
        _triggerRefs?.Clear();
        _triggerRefs = null;
        _plainRefs?.Clear();
        _plainRefs = null;
    }

    private Ref<Element> GetTriggerRef(int index)
    {
        _triggerRefs ??= new Dictionary<int, Ref<Element>>();
        if (!_triggerRefs.TryGetValue(index, out var r))
        {
            r = new Ref<Element>();
            _triggerRefs[index] = r;
        }
        return r;
    }

    private Ref<Element> GetPlainRef(int index)
    {
        _plainRefs ??= new Dictionary<int, Ref<Element>>();
        if (!_plainRefs.TryGetValue(index, out var r))
        {
            r = new Ref<Element>();
            _plainRefs[index] = r;
        }
        return r;
    }

    protected override Node Build()
    {
        var sections = Sections ?? Array.Empty<MegaMenuSection>();
        int active = _activeIndex.Value;
        _ = _animTick.Value;
        bool open = active >= 0 && active < sections.Count;
        bool fullMotion = ArcThemeManager.MotionLevel == ArcMotionLevel.Full;

        if (open)
        {
            _renderedIndex = active;
        }

        // Capture live measured height of the active page if mounted so height morphing is exact!
        if (open && _activePageRef.Current is { IsAttached: true } pageEl)
        {
            var pr = pageEl.BoundingRect;
            if (pr.IsFinite && pr.Height > 40f)
            {
                string secId = sections[active].Id;
                double h = Math.Ceiling(pr.Height);
                if (!_measuredHeights.TryGetValue(secId, out double prevH) || Math.Abs(prevH - h) > 1.5)
                {
                    _measuredHeights[secId] = h;
                    if (Math.Abs(_panelTh - h) > 1.5)
                    {
                        _panelTh = h;
                        if (!fullMotion) _panelH = h;
                        else EnsureAnimLoop();
                    }
                }
            }
        }

        // Top trigger row with 60fps spring-gliding highlight pill
        var triggerRowChildren = new NodeList(sections.Count + 4);
        if (_pillInitialized && (_pillOpacity > 0.002 || _pillVisible))
        {
            var hl = new Span
            {
                Key = "__arc-mega-hl",
                Class = "pointer-events-none absolute top-1 left-0 z-0 h-9 rounded-control bg-surface-muted",
                Style = FormattableString.Invariant(
                    $"transform: translate3d({_pillX:0.##}px, 0, 0); width: {_pillW:0.##}px; opacity: {_pillOpacity:0.###};"),
            };
            hl.Attributes["aria-hidden"] = "true";
            hl.Attributes["data-slot"] = "arc-mega-menu-highlight";
            triggerRowChildren.Add(hl);
        }

        for (int i = 0; i < sections.Count; i++)
        {
            int idx = i;
            var sec = sections[i];
            bool isActive = active == idx;
            bool isCurrent = !string.IsNullOrEmpty(CurrentSectionId) && string.Equals(sec.Id, CurrentSectionId, StringComparison.Ordinal);
            var tRef = GetTriggerRef(idx);

            var chevron = ArcProParts.Glyph(
                ArcIcons.ChevronDown,
                ArcProParts.Cn("size-3.5 text-muted arc-chevron pointer-events-none", isActive ? "rotate-180 text-foreground" : null));

            var btnChildren = new NodeList { new UIText(sec.Label), chevron };
            if (isCurrent)
            {
                btnChildren.Add(new Span { Class = "pointer-events-none absolute bottom-1 left-3 right-3 h-[2px] rounded-pill bg-accent" });
            }

            var btn = new UIButton
            {
                Key = sec.Id,
                Ref = tRef,
                Class = ArcProParts.Cn(
                    "relative z-10 inline-flex h-9 items-center gap-1.5 rounded-control border-0 bg-transparent px-3 text-sm font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isActive ? "text-foreground" : "text-secondary hover:text-foreground"),
                OnPointerEnter = _ => ActivateSection(idx, sections),
                OnFocusIn = _ => ActivateSection(idx, sections),
                OnClick = _ =>
                {
                    if (_activeIndex.Peek() == idx) CloseNow();
                    else ActivateSection(idx, sections);
                },
                Children = btnChildren,
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-expanded"] = isActive ? "true" : "false";
            btn.Attributes["data-slot"] = "arc-mega-menu-trigger";
            btn.Attributes["data-state"] = isActive ? "open" : "closed";
            triggerRowChildren.Add(btn);
        }

        if (PlainLinks is { Count: > 0 } plainLinks)
        {
            for (int i = 0; i < plainLinks.Count; i++)
            {
                int pIdx = i;
                string lbl = plainLinks[i];
                var pRef = GetPlainRef(pIdx);
                var pl = new UIButton(lbl)
                {
                    Key = "plain-" + lbl,
                    Ref = pRef,
                    Class = "relative z-10 inline-flex h-9 items-center rounded-control border-0 bg-transparent px-3 text-sm font-medium text-secondary hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnPointerEnter = _ => HoverPlainLink(pIdx),
                    OnClick = _ =>
                    {
                        CloseNow();
                        OnNavigate?.Invoke(lbl);
                    },
                };
                pl.Attributes["type"] = "button";
                triggerRowChildren.Add(pl);
            }
        }

        var triggersHost = new Div
        {
            Ref = _barRef,
            Class = "relative inline-flex items-center gap-0.5 p-1",
            Children = triggerRowChildren,
        };

        var headerRowChildren = new NodeList();
        if (!string.IsNullOrEmpty(BrandName))
        {
            var brandBtn = new UIButton
            {
                Class = "inline-flex items-center gap-2 rounded-control border-0 bg-transparent px-2 py-1 text-sm font-semibold tracking-tight text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    CloseNow();
                    OnNavigate?.Invoke(BrandName);
                },
                Children =
                [
                    new Span
                    {
                        Class = "inline-flex size-6 items-center justify-center rounded-[7px] bg-foreground text-background",
                        Children = [ArcProParts.Glyph(ArcIcons.Sparkles, "size-3.5")],
                    },
                    new UIText(BrandName),
                ],
            };
            brandBtn.Attributes["type"] = "button";
            headerRowChildren.Add(brandBtn);
        }

        headerRowChildren.Add(triggersHost);

        if (Actions is { Count: > 0 } actions)
        {
            var actNodes = new NodeList(actions.Count);
            for (int i = 0; i < actions.Count; i++)
            {
                var act = actions[i];
                var ab = new UIButton(act.Label)
                {
                    Key = "act-" + act.Label,
                    Class = act.Primary
                        ? "inline-flex h-8 items-center rounded-pill border-0 bg-foreground px-3.5 text-xs font-medium text-background arc-press-96 hover:opacity-90 transition-opacity cursor-pointer"
                        : "inline-flex h-8 items-center rounded-control border-0 bg-transparent px-2.5 text-xs font-medium text-secondary hover:text-foreground transition-colors cursor-pointer",
                    OnClick = _ =>
                    {
                        CloseNow();
                        act.OnClick?.Invoke();
                        OnNavigate?.Invoke(act.Label);
                    },
                };
                ab.Attributes["type"] = "button";
                actNodes.Add(ab);
            }
            headerRowChildren.Add(new Div { Class = "ml-auto flex items-center gap-1.5", Children = actNodes });
        }

        bool isSiteHeader = !string.IsNullOrEmpty(BrandName) || Actions is { Count: > 0 };
        var bar = new Div
        {
            Class = isSiteHeader
                ? "relative z-20 flex w-full items-center justify-between gap-2 rounded-panel border border-border bg-surface px-3 py-1 shadow-resting"
                : "relative z-20 inline-flex items-center gap-0.5 rounded-panel border border-border bg-surface shadow-resting",
            Children = headerRowChildren,
        };
        bar.Attributes["data-slot"] = "arc-mega-menu-bar";

        var rootChildren = new NodeList { bar };

        // Shared floating morphing viewport panel (stays mounted during 150ms exit fade!)
        bool renderPanel = (open || _presence > 0.002) && _renderedIndex >= 0 && _renderedIndex < sections.Count;
        if (renderPanel)
        {
            int curIdx = open ? active : _renderedIndex;
            var curSec = sections[curIdx];
            double p = Math.Clamp(fullMotion ? _presence : (open ? 1.0 : 0.0), 0.0, 1.0);
            double easedP = 1.0 - Math.Pow(1.0 - p, 2.2);
            double scale = 0.96 + 0.04 * easedP;
            double liftY = (1.0 - easedP) * -6.0;

            double swapEase = 1.0 - Math.Pow(1.0 - Math.Clamp(_swapProgress, 0.0, 1.0), 3.0);
            bool showLeaving = fullMotion && _leavingIndex >= 0 && _leavingIndex < sections.Count && _leavingIndex != curIdx && _swapProgress < 0.995;

            var pageLayerChildren = new NodeList(2);
            if (showLeaving)
            {
                var leavingSec = sections[_leavingIndex];
                double leaveW = ClampPanelWidth(leavingSec);
                double leaveDx = -_direction * SlideDistancePx * swapEase;
                double leaveOpacity = Math.Clamp(1.0 - swapEase * 1.15, 0.0, 1.0);
                pageLayerChildren.Add(new Div
                {
                    Key = "leave-" + leavingSec.Id,
                    Class = "pointer-events-none absolute top-0 left-0",
                    Style = FormattableString.Invariant(
                        $"width: {leaveW:0.##}px; transform: translate3d({leaveDx:0.##}px, 0, 0); opacity: {leaveOpacity:0.###};"),
                    Children = [BuildSectionContent(leavingSec, interactive: false)],
                });
            }

            double curW = ClampPanelWidth(curSec);
            double enterDx = showLeaving ? (_direction * SlideDistancePx * (1.0 - swapEase)) : 0.0;
            double enterOpacity = showLeaving ? Math.Clamp(swapEase, 0.0, 1.0) : 1.0;

            pageLayerChildren.Add(new Div
            {
                Key = "active-" + curSec.Id,
                Ref = _activePageRef,
                Class = "relative",
                Style = FormattableString.Invariant(
                    $"width: {curW:0.##}px; transform: translate3d({enterDx:0.##}px, 0, 0); opacity: {enterOpacity:0.###};"),
                Children = [BuildSectionContent(curSec, interactive: open)],
            });

            double drawW = _panelInitialized ? Math.Max(220.0, _panelW) : curW;
            double drawH = _panelInitialized ? Math.Max(80.0, _panelH) : EstimateSectionHeight(curSec);
            double drawX = _panelInitialized ? _panelX : 0.0;
            double drawCaretX = Math.Clamp(_caretX - drawX, 24.0, Math.Max(24.0, drawW - 24.0));

            var caret = new Span
            {
                Key = "__arc-mega-caret",
                Class = "pointer-events-none absolute -top-[5px] left-0 z-10 size-2.5 border-t border-l border-border bg-surface-raised",
                Style = FormattableString.Invariant($"transform: translate3d({drawCaretX - 5.0:0.##}px, 0, 0) rotate(45deg);"),
            };

            var cardSurface = new Div
            {
                Key = "__arc-mega-surface",
                Class = "relative overflow-visible rounded-surface border border-border bg-surface-raised shadow-floating",
                Style = FormattableString.Invariant($"width: {drawW:0.##}px; height: {drawH:0.##}px;"),
                Children =
                [
                    caret,
                    new Div
                    {
                        Class = "relative h-full w-full overflow-hidden rounded-surface",
                        Children = pageLayerChildren,
                    },
                ],
            };

            // Floating bridge wrapper (pt-2.5 eliminates any pointer dead zone between bar and panel!)
            var viewport = new Div
            {
                Key = "__arc-mega-viewport",
                Class = ArcProParts.Cn(
                    "absolute top-full left-0 z-40 pt-2.5",
                    open ? "pointer-events-auto" : "pointer-events-none"),
                Style = FormattableString.Invariant(
                    $"transform: translate3d({drawX:0.##}px, {liftY:0.##}px, 0) scale({scale:0.####}); opacity: {easedP:0.###};"),
                OnPointerEnter = _ => CancelClose(),
                Children = [cardSurface],
            };
            viewport.Attributes["data-slot"] = "arc-mega-menu-viewport";
            viewport.Attributes["data-section"] = curSec.Id;
            viewport.Attributes["data-state"] = open ? "open" : "closed";
            rootChildren.Add(viewport);

            if (ShowSafeArea && open)
            {
                rootChildren.Add(new Div
                {
                    Class = "pointer-events-none absolute top-full right-2 z-50 mt-1 rounded-pill bg-accent-subtle px-2.5 py-0.5 text-[10px] font-medium text-accent shadow-resting",
                    Children = [new UIText("Safe triangle active")],
                });
            }
        }

        return ArcProParts.Style(
            new Div
            {
                Ref = _rootRef,
                Role = Role.Navigation,
                OnPointerEnter = _ => CancelClose(),
                OnPointerLeave = _ => ScheduleClose(),
                OnKeyDown = e =>
                {
                    if (string.Equals(e.Key, "Escape", StringComparison.Ordinal)) CloseNow();
                },
                Children = rootChildren,
            },
            "arc-mega-menu-morph",
            isSiteHeader ? "relative flex w-full flex-col items-center" : "relative inline-flex flex-col items-center",
            Class,
            Rest);
    }

    private Node BuildSectionContent(MegaMenuSection sec, bool interactive)
    {
        int cols = Math.Clamp(sec.Columns, 1, 3);
        string colsClass = cols switch
        {
            1 => "grid-cols-1",
            3 => "grid-cols-3",
            _ => "grid-cols-2",
        };

        var linkNodes = new NodeList(sec.Links.Count);
        for (int i = 0; i < sec.Links.Count; i++)
        {
            var link = sec.Links[i];
            var rowChildren = new NodeList(2);
            if (link.Icon is not null)
            {
                rowChildren.Add(new Div
                {
                    Class = "flex size-9 shrink-0 items-center justify-center rounded-[10px] border border-border-subtle bg-surface-muted text-foreground transition-colors group-hover/link:bg-surface group-hover/link:border-border",
                    Children = [ArcProParts.Glyph(link.Icon, "size-[18px] pointer-events-none")],
                });
            }

            var titleChildren = new NodeList { new UIText(link.Title) { Class = "text-sm font-medium text-foreground" } };
            if (!string.IsNullOrEmpty(link.Badge))
            {
                titleChildren.Add(new Span(link.Badge)
                {
                    Class = "rounded-pill bg-accent-subtle px-1.5 py-0.5 text-[10px] font-semibold text-accent",
                });
            }

            rowChildren.Add(new Div
            {
                Class = "flex min-w-0 flex-1 flex-col gap-0.5 text-left",
                Children =
                [
                    new Div { Class = "flex items-center gap-1.5", Children = titleChildren },
                    new UIText(link.Description) { Class = "whitespace-normal text-xs leading-snug text-secondary" },
                ],
            });

            var linkBtn = new UIButton
            {
                Key = link.Title,
                Class = "group/link flex w-full min-w-0 items-start gap-3 rounded-control border-0 bg-transparent p-2.5 text-left whitespace-normal hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ =>
                {
                    if (!interactive) return;
                    link.OnClick?.Invoke();
                    OnLinkSelect?.Invoke(link);
                    OnNavigate?.Invoke(link.Title);
                    CloseNow();
                },
                Children = rowChildren,
            };
            linkBtn.Attributes["type"] = "button";
            if (interactive)
            {
                linkBtn.Attributes["data-slot"] = "arc-mega-menu-link";
            }
            linkNodes.Add(linkBtn);
        }

        var mainColChildren = new NodeList();
        if (!string.IsNullOrEmpty(sec.GroupHeading))
        {
            mainColChildren.Add(new UIText(sec.GroupHeading)
            {
                Class = "px-2.5 pb-1 text-[11px] font-semibold uppercase tracking-wider text-muted",
            });
        }
        mainColChildren.Add(new Div
        {
            Class = ArcProParts.Cn("grid gap-1", colsClass),
            Children = linkNodes,
        });

        var stageChildren = new NodeList
        {
            new Div { Class = "flex flex-1 min-w-0 flex-col", Children = mainColChildren },
        };

        if (!string.IsNullOrEmpty(sec.FeaturedTitle))
        {
            stageChildren.Add(new UIButton
            {
                Class = "flex w-[196px] shrink-0 flex-col justify-between rounded-[14px] border border-border-subtle bg-surface-muted/75 p-3.5 text-left hover:bg-surface-muted transition-colors cursor-pointer",
                OnClick = _ =>
                {
                    if (!interactive) return;
                    OnNavigate?.Invoke(sec.FeaturedTitle);
                    CloseNow();
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-1",
                        Children =
                        [
                            new Span("Featured") { Class = "text-[10px] font-semibold uppercase tracking-wider text-accent" },
                            new UIText(sec.FeaturedTitle) { Class = "text-sm font-semibold text-foreground whitespace-normal" },
                            new UIText(sec.FeaturedDescription ?? "") { Class = "text-xs leading-relaxed text-secondary whitespace-normal" },
                        ],
                    },
                    new Span(sec.FeaturedCta ?? "Read more →") { Class = "mt-3 text-xs font-medium text-foreground" },
                ],
            });
        }

        var contentChildren = new NodeList
        {
            new Div { Class = "flex items-stretch gap-3 p-3", Children = stageChildren },
        };

        if (!string.IsNullOrEmpty(sec.FooterText))
        {
            contentChildren.Add(new Div
            {
                Class = "flex items-center gap-2 border-t border-border-subtle bg-surface-muted/60 px-4 py-2.5 text-xs text-secondary",
                Children =
                [
                    new Span { Class = "size-2 rounded-pill bg-success shrink-0" },
                    new UIText(sec.FooterText),
                ],
            });
        }

        return new Div { Class = "flex w-full flex-col", Children = contentChildren };
    }

    private double ClampPanelWidth(MegaMenuSection sec)
    {
        double desired = Math.Clamp(sec.PanelWidth, 300.0, 760.0);
        bool isSiteHeader = !string.IsNullOrEmpty(BrandName) || Actions is { Count: > 0 };
        if (isSiteHeader && _rootRef.Current is { IsAttached: true } r && r.BoundingRect.Width > 320f)
        {
            return Math.Min(desired, r.BoundingRect.Width);
        }
        return desired;
    }

    private double EstimateSectionHeight(MegaMenuSection sec)
    {
        if (_measuredHeights.TryGetValue(sec.Id, out double cached))
        {
            return cached;
        }
        int cols = Math.Clamp(sec.Columns, 1, 3);
        int rows = Math.Max(1, (sec.Links.Count + cols - 1) / cols);
        double h = 24.0 + (string.IsNullOrEmpty(sec.GroupHeading) ? 0.0 : 22.0) + rows * 68.0;
        if (!string.IsNullOrEmpty(sec.FeaturedTitle)) h = Math.Max(h, 198.0);
        if (!string.IsNullOrEmpty(sec.FooterText)) h += 38.0;
        return h;
    }

    private void ActivateSection(int index, IReadOnlyList<MegaMenuSection> sections)
    {
        if (index < 0 || index >= sections.Count) return;
        CancelClose();

        bool fullMotion = ArcThemeManager.MotionLevel == ArcMotionLevel.Full;
        int prev = _activeIndex.Peek();
        bool wasOpen = prev >= 0 && prev < sections.Count && _presence > 0.05;

        if (wasOpen && prev != index)
        {
            _leavingIndex = prev;
            _direction = index > prev ? 1 : -1;
            _swapProgress = fullMotion ? 0.0 : 1.0;
        }
        else if (!wasOpen)
        {
            _leavingIndex = -1;
            _swapProgress = 1.0;
        }

        _renderedIndex = index;
        _activeIndex.Value = index;

        // Update highlight pill & floating panel morph targets
        var sec = sections[index];
        double targetW = ClampPanelWidth(sec);
        double targetH = EstimateSectionHeight(sec);
        double hostW = _rootRef.Current is { IsAttached: true } rootEl && rootEl.BoundingRect.Width > 0f
            ? rootEl.BoundingRect.Width
            : targetW;
        double rootLeft = _rootRef.Current is { IsAttached: true } re ? re.BoundingRect.Left : 0.0;

        double triggerCenterInRoot = hostW * 0.5;
        if (_triggerRefs is not null && _triggerRefs.TryGetValue(index, out var tr) && tr.Current is { IsAttached: true } trigEl)
        {
            var tRect = trigEl.BoundingRect;
            if (tRect.IsFinite && tRect.Width > 0f)
            {
                if (_barRef.Current is { IsAttached: true } barEl)
                {
                    var bRect = barEl.BoundingRect;
                    if (bRect.IsFinite)
                    {
                        MovePill(tRect.Left - bRect.Left, tRect.Width, fullMotion);
                    }
                }
                triggerCenterInRoot = (tRect.Left + tRect.Width * 0.5) - rootLeft;
            }
        }

        double targetX = targetW <= hostW
            ? Math.Clamp(triggerCenterInRoot - targetW * 0.5, 0.0, hostW - targetW)
            : (hostW - targetW) * 0.5;
        bool jumpPanel = !wasOpen || !_panelInitialized || !fullMotion;

        _panelTx = targetX;
        _panelTw = targetW;
        _panelTh = targetH;
        _caretTx = triggerCenterInRoot;

        if (jumpPanel)
        {
            _panelX = targetX;
            _panelW = targetW;
            _panelH = targetH;
            _caretX = triggerCenterInRoot;
            _panelVx = _panelVw = _panelVh = _caretVx = 0.0;
            _panelInitialized = true;
        }

        if (!fullMotion)
        {
            _presence = 1.0;
            _swapProgress = 1.0;
            _leavingIndex = -1;
        }
        else
        {
            EnsureAnimLoop();
        }
    }

    private void HoverPlainLink(int plainIndex)
    {
        CancelClose();
        bool fullMotion = ArcThemeManager.MotionLevel == ArcMotionLevel.Full;
        if (_barRef.Current is { IsAttached: true } barEl &&
            _plainRefs is not null &&
            _plainRefs.TryGetValue(plainIndex, out var pr) &&
            pr.Current is { IsAttached: true } el)
        {
            var bRect = barEl.BoundingRect;
            var pRect = el.BoundingRect;
            if (bRect.IsFinite && pRect.IsFinite && pRect.Width > 0f)
            {
                MovePill(pRect.Left - bRect.Left, pRect.Width, fullMotion);
            }
        }

        // Smoothly close open panel while keeping the highlight pill gliding over the plain link
        if (_activeIndex.Peek() >= 0)
        {
            _activeIndex.Value = -1;
            if (fullMotion) EnsureAnimLoop();
            else { _presence = 0.0; _leavingIndex = -1; }
        }
    }

    private void MovePill(double left, double width, bool fullMotion)
    {
        bool jump = !_pillInitialized || (!_pillVisible && _pillOpacity <= 0.01) || !fullMotion;
        _pillTx = left;
        _pillTw = width;
        _pillVisible = true;
        if (jump)
        {
            _pillX = left;
            _pillW = width;
            _pillVx = _pillVw = 0.0;
            _pillInitialized = true;
        }
        if (!fullMotion)
        {
            _pillOpacity = 1.0;
        }
        else
        {
            EnsureAnimLoop();
        }
    }

    private void CancelClose()
    {
        _closeTimer?.Dispose();
        _closeTimer = null;
    }

    private void ScheduleClose()
    {
        CancelClose();
        var clock = Root?.Clock;
        if (clock is null)
        {
            CloseNow();
            return;
        }
        _closeTimer = clock.Schedule(TimeSpan.FromMilliseconds(220), () =>
        {
            if (IsMounted) CloseNow();
        });
    }

    private void CloseNow()
    {
        CancelClose();
        _activeIndex.Value = -1;
        _pillVisible = false;
        if (ArcThemeManager.MotionLevel != ArcMotionLevel.Full)
        {
            _presence = 0.0;
            _pillOpacity = 0.0;
            _leavingIndex = -1;
            _panelInitialized = false;
            _pillInitialized = false;
        }
        else
        {
            EnsureAnimLoop();
        }
    }

    private void EnsureAnimLoop()
    {
        if (_animTimer is not null || !IsMounted || Root?.Clock is not { } clock) return;
        _lastAnimTime = clock.Now;
        _hasLastAnimTime = true;

        void ScheduleNext()
        {
            _animTimer = clock.Schedule(FrameInterval, OnFrame);
        }

        void OnFrame()
        {
            _animTimer = null;
            if (!IsMounted || Root?.Clock is not { } clk) return;

            double dt = _hasLastAnimTime ? (clk.Now - _lastAnimTime).TotalSeconds : 0.016;
            _lastAnimTime = clk.Now;
            _hasLastAnimTime = true;
            if (dt <= 0.0005 || dt > 0.08) dt = 0.016;

            bool moving = false;
            bool isOpen = _activeIndex.Peek() >= 0;

            // 1. Trigger highlight pill spring + opacity
            if (_pillInitialized)
            {
                moving |= StepSpring(ref _pillX, ref _pillVx, _pillTx, dt, PillSpring);
                moving |= StepSpring(ref _pillW, ref _pillVw, _pillTw, dt, PillSpring);
                double pillTargetOp = _pillVisible ? 1.0 : 0.0;
                double opStep = dt / 0.14;
                if (_pillOpacity < pillTargetOp) { _pillOpacity = Math.Min(pillTargetOp, _pillOpacity + opStep); moving = true; }
                else if (_pillOpacity > pillTargetOp) { _pillOpacity = Math.Max(pillTargetOp, _pillOpacity - opStep); moving = true; }
                if (!_pillVisible && _pillOpacity <= 0.002)
                {
                    _pillOpacity = 0.0;
                    _pillInitialized = false;
                }
            }

            // 2. Floating panel morph spring (X, W, H, CaretX) + presence fade/scale/lift
            if (_panelInitialized)
            {
                moving |= StepSpring(ref _panelX, ref _panelVx, _panelTx, dt, MorphSpring);
                moving |= StepSpring(ref _panelW, ref _panelVw, _panelTw, dt, MorphSpring);
                moving |= StepSpring(ref _panelH, ref _panelVh, _panelTh, dt, MorphSpring);
                moving |= StepSpring(ref _caretX, ref _caretVx, _caretTx, dt, MorphSpring);

                double targetPres = isOpen ? 1.0 : 0.0;
                double presStep = dt / (isOpen ? EnterDurationSec : ExitDurationSec);
                if (_presence < targetPres) { _presence = Math.Min(targetPres, _presence + presStep); moving = true; }
                else if (_presence > targetPres) { _presence = Math.Max(targetPres, _presence - presStep); moving = true; }

                if (!isOpen && _presence <= 0.002)
                {
                    _presence = 0.0;
                    _panelInitialized = false;
                    _leavingIndex = -1;
                    _renderedIndex = -1;
                }
            }

            // 3. Simultaneous 36px directional page crossfade
            if (_swapProgress < 1.0)
            {
                _swapProgress = Math.Min(1.0, _swapProgress + dt / SwapDurationSec);
                if (_swapProgress >= 1.0)
                {
                    _leavingIndex = -1;
                }
                else
                {
                    moving = true;
                }
            }

            _animTick.Value = _animTick.Peek() + 1;
            if (moving)
            {
                ScheduleNext();
            }
        }

        ScheduleNext();
    }

    private static bool StepSpring(ref double pos, ref double vel, double target, double dt, in SpringSpec spec)
    {
        double dx = pos - target;
        if (Math.Abs(dx) < 0.15 && Math.Abs(vel) < 0.4)
        {
            pos = target;
            vel = 0.0;
            return false;
        }
        var (disp, nextVel) = SpringSolver.Evaluate(spec, dx, vel, dt);
        pos = target + disp;
        vel = nextVel;
        return true;
    }
}
