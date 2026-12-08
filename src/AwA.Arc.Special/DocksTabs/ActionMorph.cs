using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Corner anchor for <see cref="ActionMorph"/>.</summary>
public enum ActionMorphCorner
{
    End,
    Start,
}

/// <summary>Current face shown by <see cref="ActionMorph"/>.</summary>
public enum ActionMorphView
{
    Button,
    Menu,
    Composer,
}

/// <summary>One quick action row and its inline composer configuration in <see cref="ActionMorph"/>.</summary>
public sealed class ActionMorphAction
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public string? Description { get; set; }
    public SvgDocument? Glyph { get; set; }
    public string? Shortcut { get; set; }
    public string? Title { get; set; }
    public string? Placeholder { get; set; }
    public string? ChoicesLabel { get; set; }
    public IReadOnlyList<string> Choices { get; set; } = Array.Empty<string>();
    public string? DefaultChoice { get; set; }
    public string SubmitLabel { get; set; } = "Save";
    public string SuccessLabel { get; set; } = "Saved";
}

/// <summary>Payload emitted when an <see cref="ActionMorph"/> composer submits.</summary>
public sealed record ActionMorphSubmission(ActionMorphAction Action, string Text, string? Choice);

/// <summary>
/// A corner quick-entry button that morphs on a spring into an action menu, reshapes into an inline composer
/// with preserved drafts per action, and collapses back with check-mark confirmation on submit.
/// </summary>
public sealed partial class ActionMorph : Component
{
    private static readonly IReadOnlyList<ActionMorphAction> s_defaultActions =
    [
        new ActionMorphAction
        {
            Id = "task",
            Label = "New task",
            Description = "Capture a follow-up with priority",
            Glyph = ArcIcons.ListTodo,
            Shortcut = "T",
            Title = "Create task",
            Placeholder = "Ship v2 motion tokens...",
            ChoicesLabel = "Priority",
            Choices = ["Low", "Normal", "High"],
            DefaultChoice = "Normal",
            SubmitLabel = "Add task",
            SuccessLabel = "Task added",
        },
        new ActionMorphAction
        {
            Id = "note",
            Label = "Quick note",
            Description = "Jot a thought into the scratchpad",
            Glyph = ArcIcons.PenLine,
            Shortcut = "N",
            Title = "Quick note",
            Placeholder = "Remember to check contrast in dark mode...",
            ChoicesLabel = "Channel",
            Choices = ["Personal", "Design", "Team"],
            DefaultChoice = "Design",
            SubmitLabel = "Save note",
            SuccessLabel = "Note saved",
        },
        new ActionMorphAction
        {
            Id = "bug",
            Label = "Report issue",
            Description = "Log a defect or visual regression",
            Glyph = ArcIcons.Bug,
            Shortcut = "B",
            Title = "Report issue",
            Placeholder = "Describe what went wrong...",
            ChoicesLabel = "Severity",
            Choices = ["Minor", "Major", "Blocker"],
            DefaultChoice = "Major",
            SubmitLabel = "File issue",
            SuccessLabel = "Issue filed",
        },
    ];

    private readonly State<ActionMorphView> _view = new(ActionMorphView.Button);
    private readonly State<int> _actionIndex = new(-1);
    private readonly State<string?> _statusText = new((string?)null);
    private readonly State<string?> _errorText = new((string?)null);
    private readonly State<int> _draftTick = new(0);
    private readonly Ref<Element> _sheenRef = new();

    private readonly Dictionary<string, string> _draftTexts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string?> _draftChoices = new(StringComparer.Ordinal);

    private double _morphVal;
    private double _morphVel;
    private double _morphTarget;
    private IDisposable? _animTimer;
    private IDisposable? _resetTimer;

    public IReadOnlyList<ActionMorphAction>? Actions { get; set; }
    public string Label { get; set; } = "Quick actions";
    public ActionMorphCorner Corner { get; set; } = ActionMorphCorner.End;
    public int ResetAfterMs { get; set; } = 2200;
    public Action<ActionMorphSubmission>? OnSubmit { get; set; }
    public Action<bool>? OnExpandedChange { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _resetTimer?.Dispose();
        _resetTimer = null;
    }

    protected override Node Build()
    {
        var actions = Actions is { Count: > 0 } custom ? custom : s_defaultActions;
        var view = _view.Value;
        int selectedIdx = _actionIndex.Value;
        string? status = _statusText.Value;
        string? error = _errorText.Value;
        _ = _draftTick.Value;

        if (view == ActionMorphView.Composer && (selectedIdx < 0 || selectedIdx >= actions.Count))
        {
            view = ActionMorphView.Menu;
        }

        string alignClass = Corner == ActionMorphCorner.Start ? "items-start" : "items-end";
        string viewName = view switch
        {
            ActionMorphView.Menu => "menu",
            ActionMorphView.Composer => "composer",
            _ => "button",
        };

        var sheen = new DrawingSurface(PaintSurfaceHighlight)
        {
            Ref = _sheenRef,
            Width = view == ActionMorphView.Button ? 48f : 312f,
            Height = 4f,
            Class = "block w-full pointer-events-none",
            Style = "height: 4px;",
        };

        Node body = view switch
        {
            ActionMorphView.Menu => BuildMenu(actions),
            ActionMorphView.Composer => BuildComposer(actions[selectedIdx], error),
            _ => BuildTrigger(status),
        };

        string shellWidth = view switch
        {
            ActionMorphView.Button => !string.IsNullOrEmpty(status) ? "min-w-[136px] rounded-pill" : "w-12 rounded-pill",
            ActionMorphView.Menu => "w-[288px] rounded-panel",
            _ => "w-[320px] rounded-panel",
        };

        var surface = new Div
        {
            Class = ArcSpecialParts.Cn(
                "relative overflow-hidden border border-border-strong bg-surface-raised shadow-floating transition-all",
                shellWidth),
            OnKeyDown = e => HandleKeyDown(e, view, actions),
            Children = view == ActionMorphView.Button ? [body] : [sheen, body],
        };
        surface.Attributes["data-slot"] = "arc-action-morph-surface";
        surface.Attributes["data-view"] = viewName;

        var root = new Div
        {
            Class = ArcSpecialParts.Cn("inline-flex flex-col", alignClass),
            Children = [surface],
        };

        var styled = ArcSpecialParts.Style(root, "arc-action-morph", "relative inline-flex", Class, Rest);
        styled.Attributes["data-view"] = viewName;
        styled.Attributes["data-corner"] = Corner == ActionMorphCorner.Start ? "start" : "end";
        return styled;
    }

    private Node BuildTrigger(string? status)
    {
        bool confirmed = !string.IsNullOrEmpty(status);
        var children = new NodeList(2);
        children.Add(ArcSpecialParts.Glyph(
            confirmed ? ArcIcons.Check : ArcIcons.Plus,
            ArcSpecialParts.Cn("size-5 shrink-0 pointer-events-none", confirmed ? "text-success" : "text-accent-foreground")));
        if (confirmed)
        {
            children.Add(new UIText(status!) { Class = "text-xs font-semibold text-foreground whitespace-nowrap" });
        }

        var btn = new UIButton
        {
            Class = ArcSpecialParts.Cn(
                "flex h-12 items-center justify-center gap-2 cursor-pointer outline-none transition-colors focus-visible:ring-2 focus-visible:ring-focus-ring",
                confirmed ? "px-4 bg-success-subtle text-success" : "w-12 bg-accent text-accent-foreground hover:bg-accent-strong"),
            OnClick = _ => OpenMenu(),
            Children = children,
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = confirmed ? status! : Label;
        btn.Attributes["data-slot"] = "arc-action-morph-trigger";
        return btn;
    }

    private Node BuildMenu(IReadOnlyList<ActionMorphAction> actions)
    {
        var header = new Div
        {
            Class = "flex items-center justify-between px-3.5 pt-3 pb-2 border-b border-border-subtle",
            Children =
            [
                new UIText(Label) { Class = "text-xs font-semibold tracking-wide text-secondary uppercase" },
                BuildIconButton(ArcIcons.X, "Close", "arc-action-morph-close", CloseAll),
            ],
        };

        var list = new Div { Class = "flex flex-col gap-1 p-2" };
        list.Attributes["data-slot"] = "arc-action-morph-menu";

        for (int i = 0; i < actions.Count; i++)
        {
            int idx = i;
            var action = actions[i];
            string key = ActionKey(action, i);
            bool hasDraft = _draftTexts.TryGetValue(key, out var draft) && !string.IsNullOrWhiteSpace(draft);

            var rowLeft = new NodeList(2);
            rowLeft.Add(new Div
            {
                Class = "flex size-8 shrink-0 items-center justify-center rounded-control bg-surface-muted text-foreground",
                Children = [ArcSpecialParts.Glyph(action.Glyph ?? ArcIcons.Sparkles, "size-4 pointer-events-none")],
            });

            var textCol = new NodeList(2);
            textCol.Add(new UIText(action.Label) { Class = "text-sm font-medium text-foreground truncate" });
            if (!string.IsNullOrEmpty(action.Description))
            {
                textCol.Add(new UIText(action.Description) { Class = "text-xs text-muted truncate" });
            }
            rowLeft.Add(new Div { Class = "flex flex-col min-w-0 text-left", Children = textCol });

            var trailing = new NodeList(2);
            if (hasDraft)
            {
                trailing.Add(new Div { Class = "size-1.5 rounded-pill bg-accent shrink-0" });
            }
            if (!string.IsNullOrEmpty(action.Shortcut))
            {
                trailing.Add(new Div
                {
                    Class = "flex size-5 items-center justify-center rounded border border-border bg-surface text-[11px] font-medium text-secondary",
                    Children = [new UIText(action.Shortcut)],
                });
            }

            var itemBtn = new UIButton
            {
                Class = "flex w-full items-center justify-between gap-2.5 rounded-control px-2.5 py-2 hover:bg-surface-muted/80 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => OpenComposer(idx, action),
                Children =
                [
                    new Div { Class = "flex items-center gap-2.5 min-w-0 flex-1", Children = rowLeft },
                    new Div { Class = "flex items-center gap-1.5 shrink-0", Children = trailing },
                ],
            };
            itemBtn.Attributes["type"] = "button";
            itemBtn.Attributes["data-slot"] = "arc-action-morph-action";
            list.Children.Add(itemBtn);
        }

        return new Div { Class = "flex flex-col", Children = [header, list] };
    }

    private Node BuildComposer(ActionMorphAction action, string? error)
    {
        string key = ActionKey(action, _actionIndex.Value);
        string text = _draftTexts.TryGetValue(key, out var existing) ? existing : "";
        string? choice = _draftChoices.TryGetValue(key, out var savedChoice)
            ? savedChoice
            : ResolveDefaultChoice(action);

        var header = new Div
        {
            Class = "flex items-center justify-between gap-2 px-3 pt-3 pb-2 border-b border-border-subtle",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5 min-w-0",
                    Children =
                    [
                        BuildIconButton(ArcIcons.ChevronLeft, "Back to menu", "arc-action-morph-back", BackToMenu),
                        new UIText(action.Title ?? action.Label) { Class = "text-sm font-semibold text-foreground truncate" },
                    ],
                },
                BuildIconButton(ArcIcons.X, "Close", "arc-action-morph-close", CloseAll),
            ],
        };

        var input = new UIInput
        {
            Value = text,
            Placeholder = action.Placeholder ?? "Type here...",
            Class = "w-full rounded-control border border-border bg-surface px-3 py-2 text-sm text-foreground placeholder:text-muted outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnInput = e =>
            {
                _draftTexts[key] = e.Value;
                if (!string.IsNullOrEmpty(_errorText.Peek())) _errorText.Value = null;
                _draftTick.Update(v => v + 1);
            },
            OnSubmit = _ => SubmitComposer(action, key),
        };
        input.Attributes["data-slot"] = "arc-action-morph-input";

        var bodyChildren = new NodeList(4);
        bodyChildren.Add(input);

        if (action.Choices is { Count: > 0 } choices)
        {
            var choiceRow = new Div { Class = "flex flex-wrap gap-1.5" };
            for (int i = 0; i < choices.Count; i++)
            {
                string opt = choices[i];
                bool selected = string.Equals(opt, choice, StringComparison.Ordinal);
                var pill = new UIButton
                {
                    Class = ArcSpecialParts.Cn(
                        "rounded-pill border px-2.5 py-1 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        selected
                            ? "border-accent bg-accent text-accent-foreground"
                            : "border-border bg-surface text-secondary hover:bg-surface-muted"),
                    OnClick = _ =>
                    {
                        _draftChoices[key] = opt;
                        _draftTick.Update(v => v + 1);
                    },
                    Children = [new UIText(opt)],
                };
                pill.Attributes["type"] = "button";
                choiceRow.Children.Add(pill);
            }

            bodyChildren.Add(new Div
            {
                Class = "flex flex-col gap-1.5",
                Children =
                [
                    new UIText(action.ChoicesLabel ?? "Option") { Class = "text-[11px] font-medium text-muted uppercase tracking-wide" },
                    choiceRow,
                ],
            });
        }

        if (!string.IsNullOrEmpty(error))
        {
            bodyChildren.Add(new UIText(error) { Class = "text-xs text-danger" });
        }

        var submitBtn = new UIButton
        {
            Class = "w-full rounded-control bg-accent px-3 py-2 text-xs font-semibold text-accent-foreground hover:bg-accent-strong transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => SubmitComposer(action, key),
            Children = [new UIText(action.SubmitLabel)],
        };
        submitBtn.Attributes["type"] = "button";
        submitBtn.Attributes["data-slot"] = "arc-action-morph-submit";
        bodyChildren.Add(submitBtn);

        var composerBody = new Div { Class = "flex flex-col gap-3 p-3", Children = bodyChildren };
        composerBody.Attributes["data-slot"] = "arc-action-morph-composer";
        return new Div { Class = "flex flex-col", Children = [header, composerBody] };
    }

    private static UIButton BuildIconButton(SvgDocument glyph, string ariaLabel, string slot, Action onClick)
    {
        var btn = new UIButton
        {
            Class = "flex size-7 items-center justify-center rounded-control text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => onClick(),
            Children = [ArcSpecialParts.Glyph(glyph, "size-4 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private void OpenMenu()
    {
        _resetTimer?.Dispose();
        _resetTimer = null;
        _statusText.Value = null;
        _errorText.Value = null;
        _view.Value = ActionMorphView.Menu;
        StartMorph(0.55);
        OnExpandedChange?.Invoke(true);
    }

    private void OpenComposer(int idx, ActionMorphAction action)
    {
        string key = ActionKey(action, idx);
        if (!_draftChoices.ContainsKey(key))
        {
            _draftChoices[key] = ResolveDefaultChoice(action);
        }
        _actionIndex.Value = idx;
        _errorText.Value = null;
        _view.Value = ActionMorphView.Composer;
        StartMorph(1.0);
    }

    private void BackToMenu()
    {
        _errorText.Value = null;
        _view.Value = ActionMorphView.Menu;
        StartMorph(0.55);
    }

    private void CloseAll()
    {
        _errorText.Value = null;
        _view.Value = ActionMorphView.Button;
        StartMorph(0.0);
        OnExpandedChange?.Invoke(false);
    }

    private void SubmitComposer(ActionMorphAction action, string key)
    {
        string raw = _draftTexts.TryGetValue(key, out var t) ? t.Trim() : "";
        if (raw.Length == 0)
        {
            _errorText.Value = "Enter a short message before saving.";
            return;
        }

        string? choice = _draftChoices.TryGetValue(key, out var c) ? c : ResolveDefaultChoice(action);
        _draftTexts.Remove(key);
        _errorText.Value = null;
        _view.Value = ActionMorphView.Button;
        _statusText.Value = action.SuccessLabel;
        StartMorph(0.0);
        OnExpandedChange?.Invoke(false);
        OnSubmit?.Invoke(new ActionMorphSubmission(action, raw, choice));

        _resetTimer?.Dispose();
        _resetTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(Math.Max(600, ResetAfterMs)), () =>
        {
            _statusText.Value = null;
        });
    }

    private void HandleKeyDown(KeyEvent e, ActionMorphView view, IReadOnlyList<ActionMorphAction> actions)
    {
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            e.PreventDefault();
            if (view == ActionMorphView.Composer) BackToMenu();
            else if (view == ActionMorphView.Menu) CloseAll();
            return;
        }

        if (view == ActionMorphView.Menu && e.Key.Length == 1)
        {
            for (int i = 0; i < actions.Count; i++)
            {
                if (!string.IsNullOrEmpty(actions[i].Shortcut)
                    && string.Equals(actions[i].Shortcut, e.Key, StringComparison.OrdinalIgnoreCase))
                {
                    e.PreventDefault();
                    OpenComposer(i, actions[i]);
                    return;
                }
            }
        }
    }

    private void InvalidateSheen() => (_sheenRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void StartMorph(double target)
    {
        _morphTarget = target;
        _animTimer?.Dispose();
        _animTimer = null;
        if (Root?.Clock is null || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _morphVal = target;
            _morphVel = 0;
            InvalidateSheen();
            return;
        }
        ScheduleMorphTick();
    }

    private void ScheduleMorphTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            bool moving = ArcSpecialParts.StepSpring(ref _morphVal, ref _morphVel, _morphTarget, 1.0 / 60.0, ArcMotionPresets.Morph);
            InvalidateSheen();
            if (moving) ScheduleMorphTick();
            else _animTimer = null;
        });
    }

    private static string ActionKey(ActionMorphAction action, int index)
        => !string.IsNullOrEmpty(action.Id) ? action.Id : index.ToString(CultureInfo.InvariantCulture);

    private static string? ResolveDefaultChoice(ActionMorphAction action)
    {
        if (action.Choices.Count == 0) return null;
        if (!string.IsNullOrEmpty(action.DefaultChoice))
        {
            for (int i = 0; i < action.Choices.Count; i++)
            {
                if (string.Equals(action.Choices[i], action.DefaultChoice, StringComparison.Ordinal))
                {
                    return action.DefaultChoice;
                }
            }
        }
        return action.Choices[0];
    }

    private void PaintSurfaceHighlight(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        if (rect.Width <= 0 || rect.Height <= 0) return;
        var tokens = ArcThemeManager.Tokens;
        double progress = Math.Clamp(_morphVal, 0.0, 1.0);
        bool confirmed = !string.IsNullOrEmpty(_statusText.Peek());
        Color lead = confirmed ? tokens.Success : tokens.Accent;
        var brush = new LinearGradientBrush(
            new Point(0f, 0f),
            new Point(rect.Width, 0f),
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(lead, 0.15f)),
                new GradientStop((float)Math.Clamp(0.25 + progress * 0.55, 0.15, 0.85), ArcSpecialParts.WithAlpha(lead, 0.85f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.Series2, 0.2f)),
            ]);
        dc.FillRect(rect, new Paint(brush));
    }
}
