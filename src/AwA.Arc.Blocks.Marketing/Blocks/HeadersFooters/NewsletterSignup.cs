// Ported from Arc's free newsletter-signup block (MIT, Copyright (c) 2026 Elia Kuratli).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Presentation variant of <see cref="NewsletterSignup"/>.</summary>
public enum NewsletterVariant
{
    /// <summary>Two-column editorial band with form on the left and stacked Margins issues + readers on the right.</summary>
    Inline,
    /// <summary>Self-contained 460px card with a cropped issue-stack preview tray on top and form below.</summary>
    Card,
}

/// <summary>Submission lifecycle phase of <see cref="NewsletterSignup"/>.</summary>
public enum NewsletterPhase
{
    Idle,
    Sending,
    Done,
}

/// <summary>One story row inside a <see cref="NewsletterIssueData"/> card.</summary>
public sealed record NewsletterStory(string Title, int Minutes, string TileKey = "table-lamp");

/// <summary>One editorial issue in a <see cref="NewsletterPublication"/> stack.</summary>
public sealed record NewsletterIssueData(int Number, string Date, string Subject, IReadOnlyList<NewsletterStory> Stories);

/// <summary>A publication with an upcoming issue (addressed to the subscriber on signup) and recent issues.</summary>
public sealed record NewsletterPublication(string Name, NewsletterIssueData Upcoming, IReadOnlyList<NewsletterIssueData> Recent);

/// <summary>Legacy issue descriptor kept for backwards compatibility.</summary>
public sealed record NewsletterIssue(int Number, string Title, string Date, string Summary, string? AddressedTo = null);

/// <summary>
/// Faithful newsletter signup block matching official <c>uiarc.dev/components/blocks/newsletter-signup</c>:
/// <see cref="NewsletterVariant.Inline"/> and <see cref="NewsletterVariant.Card"/> layouts, the <c>"Margins"</c>
/// 3-card stacked issue deck (<c>Y = -12d</c>, <c>scale = 1 - 0.045d</c> on <c>Smooth 0.40s</c> springs) where
/// subscribing drops Issue 149 addressed to the subscriber from <c>Y +56px</c> onto the front of the stack,
/// capsule form with 360ms error shake (<c>0, -6, 5, -3, 1, 0</c>), 4-state pill button, async failure/retry flow,
/// reader counter increment (<c>12,480 → 12,481, including you</c>), and reset ("Use a different email").
/// </summary>
public sealed partial class NewsletterSignup : Component
{
    private readonly State<string> _email = new("");
    private readonly State<NewsletterPhase> _phase = new(NewsletterPhase.Idle);
    private readonly State<string?> _error = new((string?)null);
    private readonly State<string?> _subscribedEmail = new((string?)null);
    private readonly State<bool> _hasFailedOnce = new(false);
    private readonly State<bool> _submittedOnce = new(false);

    // Zero-rebuild motion overrides: capsule shake & 3-card issue stack spring drop-in
    private readonly Ref<Element> _capsuleRef = new();
    private readonly Ref<Element>[] _cardRefs = [new(), new(), new()];
    private double _shakeElapsed = -1;

    private readonly SiteSpringChannel[] _cardY = [new(0, 0.15, 0.8), new(-12, 0.15, 0.8), new(-24, 0.15, 0.8)];
    private readonly SiteSpringChannel[] _cardScale = [new(1.0, 0.001, 0.005), new(0.955, 0.001, 0.005), new(0.91, 0.001, 0.005)];
    private readonly SiteSpringChannel[] _cardAlpha = [new(1.0, 0.01, 0.05), new(1.0, 0.01, 0.05), new(1.0, 0.01, 0.05)];

    private IDisposable? _frameSchedule;
    private Action? _tickAction;
    private IDisposable? _sendTimer;
    private CancellationTokenSource? _sendCts;
    private bool _readyFired;

    internal int BuildCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;

    public NewsletterVariant Variant { get; set; } = NewsletterVariant.Inline;
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string Placeholder { get; set; } = "you@company.com";
    public string ButtonLabel { get; set; } = "Subscribe";
    public string PrivacyNote { get; set; } = "No tracking pixels. Unsubscribe with one click.";
    public string PrivacyLinkLabel { get; set; } = "Privacy policy";
    public bool IsPrivacyLinkVisible { get; set; } = true;
    public int ReaderCount { get; set; } = 12480;
    public bool IsReadersVisible { get; set; } = true;
    public bool IsPublicationVisible { get; set; } = true;
    public NewsletterPublication? Publication { get; set; }
    public Func<string, CancellationToken, Task>? SubscribeAsync { get; set; }
    public bool CompactLayout { get; set; }
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<string>? OnSubscribed { get; set; }
    public Action<NewsletterSignup>? OnReady { get; set; }

    // Legacy compatibility aliases
    public string? Heading { get; set; }
    public string? Subheading { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public NewsletterPhase Phase => _phase.Peek();
    public string? SubscribedEmail => _subscribedEmail.Peek();

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;
    private bool Animates => EffectiveMotionLevel == ArcMotionLevel.Full;

    private NewsletterPublication EffectivePublication() => Publication ?? DefaultPublication;

    /// <summary>Resets a completed subscription back to Idle ("Use a different email") and glides issues back.</summary>
    public void Reset()
    {
        _sendTimer?.Dispose();
        _sendTimer = null;
        _sendCts?.Cancel();
        _phase.Value = NewsletterPhase.Idle;
        _subscribedEmail.Value = null;
        _email.Value = "";
        _error.Value = null;
        _submittedOnce.Value = false;
        _hasFailedOnce.Value = false;

        if (Animates)
        {
            // Animate existing deck springing gently back into resting positions
            _cardY[0].Jump(-12);
            _cardScale[0].Jump(0.955);
            _cardAlpha[0].Jump(0.85);
            _cardY[0].SpringTo(0, SiteMotion.Smooth, true);
            _cardScale[0].SpringTo(1.0, SiteMotion.Smooth, true);
            _cardAlpha[0].SpringTo(1.0, SiteMotion.Smooth, true);
            EnsureAnimationLoop();
        }
        else
        {
            JumpCardsToRest();
        }
    }

    protected override void OnMount()
    {
        base.OnMount();
        if (!_readyFired && OnReady is not null)
        {
            _readyFired = true;
            OnReady(this);
        }
    }

    protected override void OnUnmount()
    {
        StopAnimationLoop();
        _sendTimer?.Dispose();
        _sendTimer = null;
        _sendCts?.Cancel();
        _sendCts?.Dispose();
        _sendCts = null;
        base.OnUnmount();
    }

    private void JumpCardsToRest()
    {
        for (int d = 0; d < 3; d++)
        {
            _cardY[d].Jump(-12.0 * d);
            _cardScale[d].Jump(1.0 - 0.045 * d);
            _cardAlpha[d].Jump(1.0);
        }
    }

    private void TriggerShake()
    {
        if (!Animates) return;
        _shakeElapsed = 0;
        EnsureAnimationLoop();
    }

    private void TriggerIssueDropIn()
    {
        if (!Animates)
        {
            JumpCardsToRest();
            return;
        }
        // New upcoming issue drops from Y +56, opacity 0 -> Y 0, opacity 1
        _cardY[0].Jump(56.0);
        _cardScale[0].Jump(1.0);
        _cardAlpha[0].Jump(0.0);
        _cardY[0].SpringTo(0.0, SiteMotion.Smooth, true);
        _cardAlpha[0].SpringTo(1.0, SiteMotion.Snappy, true);

        // Previous depth 0 -> depth 1, depth 1 -> depth 2
        _cardY[1].Jump(0.0);
        _cardScale[1].Jump(1.0);
        _cardY[1].SpringTo(-12.0, SiteMotion.Smooth, true);
        _cardScale[1].SpringTo(0.955, SiteMotion.Smooth, true);

        _cardY[2].Jump(-12.0);
        _cardScale[2].Jump(0.955);
        _cardY[2].SpringTo(-24.0, SiteMotion.Smooth, true);
        _cardScale[2].SpringTo(0.91, SiteMotion.Smooth, true);

        EnsureAnimationLoop();
    }

    private void EnsureAnimationLoop()
    {
        if (_frameSchedule is not null || !IsMounted) return;
        var clock = Root?.Clock;
        if (clock is null) { ApplyOverrides(); return; }
        _tickAction ??= OnAnimationTick;
        _frameSchedule = clock.Schedule(SiteMotion.FrameStep, _tickAction);
    }

    private void StopAnimationLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
    }

    private void OnAnimationTick()
    {
        _frameSchedule = null;
        if (!IsMounted) return;

        const double dt = 1.0 / 60.0;
        bool shakeMoved = false;
        bool moving = false;

        if (_shakeElapsed >= 0)
        {
            _shakeElapsed += dt;
            shakeMoved = true;
            if (_shakeElapsed >= 0.36) _shakeElapsed = -1;
            else moving = true;
        }

        int posMask = 0;
        int alphaMask = 0;
        for (int d = 0; d < 3; d++)
        {
            bool ym = _cardY[d].Step(dt);
            bool sm = _cardScale[d].Step(dt);
            bool am = _cardAlpha[d].Step(dt);
            if (ym || sm) { posMask |= 1 << d; moving = true; }
            if (am) { alphaMask |= 1 << d; moving = true; }
        }

        if (shakeMoved || posMask != 0 || alphaMask != 0)
            ApplyOverrides(shakeMoved, posMask, alphaMask);
        if (moving) EnsureAnimationLoop();
    }

    private void ApplyOverrides(bool shake = true, int posMask = 0b111, int alphaMask = 0b111)
    {
        if (shake && _capsuleRef.Current is { } cap)
        {
            double sx = _shakeElapsed >= 0 ? SiteMotion.EvalShakePx(_shakeElapsed) : 0;
            cap.SetStyleOverride("transform", string.Create(CultureInfo.InvariantCulture, $"translate3d({sx:0.##}px, 0, 0)"));
        }
        for (int d = 0; d < 3; d++)
        {
            bool pm = (posMask & (1 << d)) != 0;
            bool am = (alphaMask & (1 << d)) != 0;
            if ((pm || am) && _cardRefs[d].Current is { } card)
            {
                if (pm)
                {
                    card.SetStyleOverride("transform",
                        string.Create(CultureInfo.InvariantCulture, $"translate3d(0, {_cardY[d].Value:0.##}px, 0) scale({_cardScale[d].Value:0.####})"));
                }
                if (am)
                {
                    card.SetStyleOverride("opacity",
                        string.Create(CultureInfo.InvariantCulture, $"{Math.Clamp(_cardAlpha[d].Value, 0, 1):0.###}"));
                }
            }
        }
    }

    private string? Validate(string raw)
    {
        string trimmed = raw.Trim();
        if (trimmed.Length == 0) return "Enter your email address";
        if (!SiteEmail.IsValid(trimmed)) return "Enter an email like name@company.com";
        return null;
    }

    /// <summary>Sets the email address and submits the newsletter form.</summary>
    public void Submit(string email)
    {
        _email.Value = email ?? "";
        Submit();
    }

    public void Submit()
    {
        if (_phase.Peek() != NewsletterPhase.Idle) return;
        _submittedOnce.Value = true;
        string trimmed = _email.Peek().Trim();
        string? err = Validate(trimmed);
        if (err is not null)
        {
            _error.Value = err;
            TriggerShake();
            return;
        }

        _phase.Value = NewsletterPhase.Sending;
        _error.Value = null;

        if (SubscribeAsync is { } handler)
        {
            _sendCts?.Cancel();
            _sendCts?.Dispose();
            _sendCts = new CancellationTokenSource();
            _ = RunCustomSubscribeAsync(handler, trimmed, _sendCts.Token);
        }
        else if (Root?.Clock is { } clock)
        {
            _sendTimer?.Dispose();
            _sendTimer = clock.Schedule(TimeSpan.FromMilliseconds(1100), () =>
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
            _hasFailedOnce.Value = true;
            _phase.Value = NewsletterPhase.Idle;
            _error.Value = "That didn't go through. Your email is kept, so try again.";
            TriggerShake();
        }
    }

    private void CompleteSubscribe(string email)
    {
        _subscribedEmail.Value = email;
        _phase.Value = NewsletterPhase.Done;
        _error.Value = null;
        _hasFailedOnce.Value = false;
        TriggerIssueDropIn();
        OnSubscribed?.Invoke(email);
    }

    private Node BuildIssueCard(string pubName, NewsletterIssueData issue, int depth, string? recipient, bool inCardTray)
    {
        string bgCls = depth switch
        {
            0 => inCardTray ? "bg-surface border-border" : "bg-surface border-border shadow-raised",
            1 => "bg-surface-muted border-border",
            _ => "bg-surface-muted border-border",
        };
        int zIdx = 30 - depth * 10;

        var storyRows = new NodeList(Math.Min(3, issue.Stories.Count));
        for (int s = 0; s < Math.Min(3, issue.Stories.Count); s++)
        {
            var st = issue.Stories[s];
            string tileKey = st.TileKey;
            storyRows.Add(new Div
            {
                Class = "flex items-center gap-3 min-h-[44px]",
                Children =
                [
                    new Div
                    {
                        Class = "size-11 rounded-[10px] overflow-hidden bg-surface-muted shrink-0",
                        Children =
                        [
                            new DrawingSurface(ctx => SiteArtwork.PaintStoryTile(ctx.DrawingContext, ctx.ContentBox, tileKey))
                            {
                                Class = "w-full h-full block",
                            },
                        ],
                    },
                    new UIText(st.Title) { Class = "flex-1 min-w-0 text-[13px] leading-snug text-secondary line-clamp-2" },
                    CompactLayout
                        ? new Span()
                        : new UIText($"{st.Minutes} min") { Class = "text-[11.5px] text-muted tabular-nums shrink-0" },
                ],
            });
        }

        var metaKids = new NodeList();
        if (!string.IsNullOrEmpty(recipient))
        {
            if (!CompactLayout)
            {
                metaKids.Add(new UIText(issue.Date) { Class = "text-xs text-muted" });
                metaKids.Add(new UIText("·") { Class = "text-xs text-muted" });
            }
            metaKids.Add(new UIText("To") { Class = "text-xs text-secondary" });
            metaKids.Add(new UIText(recipient) { Class = "text-xs font-medium text-foreground truncate" });
        }
        else
        {
            metaKids.Add(new UIText(issue.Date) { Class = "text-xs text-muted" });
        }

        double yVal = _cardY[depth].Value;
        double sVal = _cardScale[depth].Value;
        double aVal = _cardAlpha[depth].Value;

        var card = new Div
        {
            Ref = _cardRefs[depth],
            Class = BlockParts.Cn(
                depth == 0 ? "relative w-full" : "absolute inset-x-0 top-6",
                "rounded-[22px] border p-[22px] pb-[18px] flex flex-col transition-colors duration-300",
                bgCls),
            Style = string.Create(CultureInfo.InvariantCulture,
                $"z-index: {zIdx}; transform: translate3d(0, {yVal:0.##}px, 0) scale({sVal:0.####}); opacity: {Math.Clamp(aVal, 0, 1):0.###};"),
            Children =
            [
                // Masthead
                new Div
                {
                    Class = "flex items-baseline justify-between gap-2",
                    Children =
                    [
                        new UIText(pubName) { Class = "text-[20px] font-medium tracking-[-0.02em] text-foreground" },
                        new UIText($"Issue {issue.Number}") { Class = "text-xs text-muted tabular-nums" },
                    ],
                },
                new Div { Class = "mt-1 flex items-center gap-1.5 min-w-0", Children = metaKids },
                // Subject
                new UIText(issue.Subject)
                {
                    Class = inCardTray || CompactLayout
                        ? "mt-4 mb-3.5 pt-4 border-t border-border text-[18px] leading-[1.2] font-medium tracking-[-0.02em] text-foreground min-h-[44px]"
                        : "mt-5 mb-4 pt-5 border-t border-border text-[22px] leading-[1.15] font-medium tracking-[-0.025em] text-foreground min-h-[52px]",
                },
                // Stories
                new Div { Class = "flex flex-col gap-2.5", Children = storyRows },
            ],
        };
        return card;
    }

    private Node BuildIssueStack(bool inCardTray)
    {
        var pub = EffectivePublication();
        bool done = _phase.Value == NewsletterPhase.Done;
        string? subEmail = _subscribedEmail.Value;

        var visible = new List<NewsletterIssueData>(3);
        if (done) visible.Add(pub.Upcoming);
        for (int i = 0; i < pub.Recent.Count && visible.Count < 3; i++)
            visible.Add(pub.Recent[i]);

        // Render back-to-front so depth 0 is on top
        var cards = new NodeList(visible.Count);
        for (int d = visible.Count - 1; d >= 0; d--)
        {
            string? recip = done && d == 0 ? subEmail : null;
            cards.Add(BuildIssueCard(pub.Name, visible[d], d, recip, inCardTray));
        }

        return new Div
        {
            Class = "relative w-full max-w-[440px] pt-6",
            Children = cards,
        };
    }

    private Node BuildReadersRow(bool inCard)
    {
        bool done = _phase.Value == NewsletterPhase.Done;
        int count = ReaderCount + (done ? 1 : 0);
        string formatted = count.ToString("N0", CultureInfo.InvariantCulture);

        return new Div
        {
            Class = inCard
                ? "mt-5 pt-5 border-t border-border-subtle flex items-center gap-3"
                : "flex items-center justify-center gap-3",
            Children =
            [
                SiteArtwork.BuildFaceStack(5, 3, 28, 6, inCard ? "ring-surface" : "ring-background"),
                new Div
                {
                    Class = "flex flex-wrap items-baseline gap-1 text-[13.5px] text-secondary",
                    Children =
                    [
                        new UIText(formatted) { Class = "font-medium text-foreground tabular-nums" },
                        new UIText(done ? "readers, including you" : "readers") { Class = "text-secondary" },
                    ],
                },
            ],
        };
    }

    private Node BuildForm()
    {
        var phase = _phase.Value;
        string? err = _error.Value;
        bool failed = _hasFailedOnce.Value;
        bool isDone = phase == NewsletterPhase.Done;
        bool isSending = phase == NewsletterPhase.Sending;

        string borderCls = err is not null
            ? "border-danger"
            : isDone
                ? "border-success/50"
                : "border-border-strong hover:border-foreground/50 focus-within:border-foreground";

        Node btnContent = isDone
            ? new Div
            {
                Class = "inline-flex items-center gap-1.5",
                Children = [BlockParts.Glyph(ArcIcons.Check, "size-4"), new UIText("Subscribed")],
            }
            : isSending
                ? new UIText("Subscribing…")
                : new Div
                {
                    Class = "inline-flex items-center gap-2",
                    Children = [new UIText(failed ? "Try again" : ButtonLabel), BlockParts.Glyph(ArcIcons.ArrowRight, "size-4")],
                };

        var submitBtn = new UIButton
        {
            Class = BlockParts.Cn(
                "border-0 inline-flex items-center justify-center rounded-full text-[13.5px] font-medium shrink-0 transition-colors",
                CompactLayout ? "h-12 w-full px-5" : "h-full min-w-[132px] px-5",
                isDone
                    ? "bg-success/15 text-success cursor-default"
                    : "bg-foreground text-background hover:opacity-90 cursor-pointer"),
            OnClick = _ => Submit(),
            Children = [btnContent],
        };
        submitBtn.Attributes["type"] = "button";

        var emailInput = new Input
        {
            Value = _email.Value,
            ValueChanged = v =>
            {
                _email.Value = v;
                if (_submittedOnce.Peek()) _error.Value = Validate(v);
                else if (_error.Peek() is not null) _error.Value = null;
            },
            Placeholder = Placeholder,
            InputType = "email",
            Disabled = isSending || isDone,
            Class = CompactLayout
                ? $"h-[52px] w-full rounded-full border {borderCls} bg-surface px-5 text-[15px]"
                : "flex-1 min-w-0 border-0 bg-transparent shadow-none h-full text-[15px]",
        };

        Node capsule = CompactLayout
            ? new Div
            {
                Ref = _capsuleRef,
                Class = "flex flex-col gap-2.5 w-full",
                Children = [emailInput, submitBtn],
            }
            : new Div
            {
                Ref = _capsuleRef,
                Class = $"flex items-center gap-1.5 h-[58px] w-full rounded-full border {borderCls} bg-surface pl-[22px] pr-[5px] py-[5px] transition-colors",
                Children = [emailInput, submitBtn],
            };

        Node messageLine;
        if (err is not null)
        {
            messageLine = new UIText(err) { Class = "text-[13px] text-danger leading-snug" };
        }
        else if (isDone)
        {
            var resetBtn = new UIButton
            {
                Class = "border-0 bg-transparent text-[13px] font-medium text-foreground underline underline-offset-4 cursor-pointer hover:opacity-80",
                OnClick = _ => Reset(),
                Children = [new UIText("Use a different email")],
            };
            resetBtn.Attributes["type"] = "button";
            messageLine = new Div
            {
                Class = "flex flex-wrap items-center gap-2 text-[13px] text-secondary",
                Children = [new UIText("Check your inbox to confirm."), resetBtn],
            };
        }
        else
        {
            var kids = new NodeList { new UIText(PrivacyNote) { Class = "text-[13px] text-muted" } };
            if (IsPrivacyLinkVisible && !string.IsNullOrEmpty(PrivacyLinkLabel))
            {
                var priv = new UIButton
                {
                    Class = "border-0 bg-transparent text-[13px] text-foreground underline underline-offset-4 cursor-pointer hover:opacity-80",
                    Children = [new UIText(PrivacyLinkLabel)],
                };
                priv.Attributes["type"] = "button";
                kids.Add(priv);
            }
            messageLine = new Div { Class = "flex flex-wrap items-center gap-1.5", Children = kids };
        }

        return new Div
        {
            Class = "flex flex-col gap-3 w-full",
            Children =
            [
                capsule,
                new Div { Class = CompactLayout ? "min-h-[22px] px-1" : "min-h-[22px] pl-[22px]", Children = [messageLine] },
            ],
        };
    }

    protected override Node Build()
    {
        BuildCount++;
        string title = (Title ?? Heading) ?? (Variant == NewsletterVariant.Card
            ? "Get the next issue on Friday"
            : "Five minutes on interface craft, every Friday");
        string desc = (Description ?? Subheading) ?? (Variant == NewsletterVariant.Card
            ? "Three links and one short essay on interface craft. Five minutes, once a week."
            : "Three links worth your time and one short essay on the details that make software feel right.");

        Node body;
        if (Variant == NewsletterVariant.Card)
        {
            var cardKids = new NodeList();
            if (IsPublicationVisible)
            {
                cardKids.Add(new Div
                {
                    Class = CompactLayout
                        ? "h-[220px] px-5 pt-4 bg-surface-muted border-b border-border overflow-hidden flex justify-center"
                        : "h-[248px] px-8 pt-5 bg-surface-muted border-b border-border overflow-hidden flex justify-center",
                    Children = [BuildIssueStack(inCardTray: true)],
                });
            }

            var contentKids = new NodeList
            {
                new UIText(title) { Class = "text-[24px] leading-[1.15] font-medium tracking-[-0.025em] text-foreground" },
                new UIText(desc) { Class = "mt-2 text-[14.5px] leading-relaxed text-secondary" },
                new Div { Class = "mt-6", Children = [BuildForm()] },
            };
            if (IsReadersVisible) contentKids.Add(BuildReadersRow(inCard: true));

            cardKids.Add(new Div
            {
                Class = CompactLayout ? "p-6 flex flex-col" : "p-8 flex flex-col",
                Children = contentKids,
            });

            body = new Div
            {
                Class = CompactLayout ? "w-full px-4 py-8 flex justify-center" : "w-full px-6 py-12 flex justify-center",
                Children =
                [
                    new Div
                    {
                        Class = "w-full max-w-[460px] rounded-[32px] border border-border bg-surface shadow-resting overflow-hidden flex flex-col",
                        Children = cardKids,
                    },
                ],
            };
        }
        else // Inline
        {
            bool hasRight = IsPublicationVisible || IsReadersVisible;
            var leftCol = new Div
            {
                Class = hasRight ? "flex flex-col max-w-[540px] w-full" : "flex flex-col max-w-[720px] w-full mx-auto",
                Children =
                [
                    new UIText(title)
                    {
                        Class = CompactLayout
                            ? "text-[30px] leading-[1.1] font-medium tracking-[-0.03em] text-foreground"
                            : "text-[42px] leading-[1.1] font-medium tracking-[-0.03em] text-foreground",
                    },
                    new UIText(desc) { Class = "mt-4 text-[16px] leading-relaxed text-secondary" },
                    new Div { Class = CompactLayout ? "mt-8" : "mt-10", Children = [BuildForm()] },
                ],
            };

            if (hasRight)
            {
                var rightKids = new NodeList();
                if (IsPublicationVisible) rightKids.Add(BuildIssueStack(inCardTray: false));
                if (IsReadersVisible) rightKids.Add(BuildReadersRow(inCard: false));

                body = new Div
                {
                    Class = CompactLayout
                        ? "mx-auto max-w-[1120px] px-4 py-12 flex flex-col gap-10 items-center"
                        : "mx-auto max-w-[1120px] px-8 py-14 grid grid-cols-[1fr_minmax(0,440px)] gap-14 items-center",
                    Children =
                    [
                        leftCol,
                        new Div { Class = "w-full flex flex-col items-center gap-6", Children = rightKids },
                    ],
                };
            }
            else
            {
                body = new Div
                {
                    Class = CompactLayout ? "mx-auto max-w-[1120px] px-4 py-12" : "mx-auto max-w-[1120px] px-8 py-16",
                    Children = [leftCol],
                };
            }
        }

        var root = new Div
        {
            Class = BlockParts.Cn("w-full bg-background", Class),
            Children = [body],
        };
        root.Attributes["data-slot"] = "arc-block-newsletter-signup";
        if (Rest is not null) foreach (var kv in Rest) root.Attributes[kv.Key] = kv.Value?.ToString() ?? "";
        return root;
    }

    /// <summary>Arc's official sample publication "Margins" (issues 146–149, 3 stories each).</summary>
    public static NewsletterPublication DefaultPublication { get; } = new(
        "Margins",
        new(149, "Friday, October 2", "Designing for the second visit, not the first",
        [
            new("Empty states that invite a first step", 5, "reading-chair"),
            new("Texture without noise, from a ceramics studio", 4, "stacked-bowls"),
            new("How a concert hall seats two thousand people", 7, "concert-hall"),
        ]),
        [
            new(148, "Friday, September 25", "Why the best settings pages feel quiet",
            [
                new("What a sunroom teaches about contrast", 4, "sunroom"),
                new("The case for a single accent color", 3, "ceramic-lamp"),
                new("Lisbon tram signs and wayfinding at scale", 6, "lisbon-tram"),
            ]),
            new(147, "Friday, September 18", "Springs that settle instead of bounce",
            [
                new("Reading the ridge line of an animation curve", 5, "mountain-ridges"),
                new("A table lamp and the warmth of dark mode", 3, "table-lamp"),
                new("Curves in architecture and in corners", 4, "curved-facade"),
            ]),
            new(146, "Friday, September 11", "Copy that sounds like a person",
            [
                new("Error messages that take the blame", 4, "glass-carafe"),
                new("Writing buttons as verbs", 3, "home-office"),
                new("Tone of voice at the dinner table", 5, "salmon-dinner"),
            ]),
        ]);
}
