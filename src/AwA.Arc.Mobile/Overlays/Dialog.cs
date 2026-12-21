using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>An action button descriptor for a mobile <see cref="Dialog"/>.</summary>
public sealed record DialogAction(
    string Label,
    ButtonVariant Variant = ButtonVariant.Filled,
    bool Destructive = false,
    bool Disabled = false,
    Action? OnClick = null);

/// <summary>
/// Centered mobile alert/confirmation dialog with title, message, custom body content,
/// adaptive side-by-side or stacked 44px+ actions, optional backdrop dismiss, and
/// <see cref="MobileBackNavigation"/> integration.
/// </summary>
public sealed partial class Dialog : Component
{
    private static int s_nextId;
    private readonly string _idBase = "arc-mobile-dialog-" + Interlocked.Increment(ref s_nextId).ToString(CultureInfo.InvariantCulture);
    private readonly ControllableState<bool> _open = new();
    private IDisposable? _backRegistration;

    public bool? Open { get; set; }
    public bool DefaultOpen { get; set; }
    public Action<bool>? OpenChanged { get; set; }
    public string? Title { get; set; }
    public string? Message { get; set; }
    public IReadOnlyList<DialogAction>? Actions { get; set; }
    public NodeList? Children { get; set; }
    public bool DismissOnBackdrop { get; set; }
    public bool CloseOnAction { get; set; } = true;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _backRegistration?.Dispose();
        _backRegistration = null;
    }

    protected override Node Build()
    {
        bool isOpen = _open.Sync(Open, DefaultOpen, OpenChanged);
        bool dismissible = DismissOnBackdrop;

        UseEffect(() =>
        {
            _backRegistration?.Dispose();
            _backRegistration = null;
            if (isOpen)
            {
                _backRegistration = MobileBackNavigation.Register(MobileBackPriority.Overlay, () =>
                {
                    if (!_open.Value) return false;
                    if (DismissOnBackdrop)
                    {
                        _open.Set(false);
                    }
                    // Open modal dialog absorbs back so navigation underneath does not pop.
                    return true;
                });
            }
            return () =>
            {
                _backRegistration?.Dispose();
                _backRegistration = null;
            };
        }, isOpen, dismissible);

        if (!isOpen)
        {
            return new Fragment();
        }

        string? titleId = null;
        string? descId = null;
        var panelChildren = new NodeList();
        if (!string.IsNullOrEmpty(Title))
        {
            titleId = _idBase + "-title";
            var titleNode = new UIText(Title)
            {
                Class = "text-center text-[17px] font-semibold leading-snug text-foreground",
            };
            titleNode.Attributes["id"] = titleId;
            titleNode.Attributes["data-slot"] = "arc-mobile-dialog-title";
            panelChildren.Add(titleNode);
        }

        if (!string.IsNullOrEmpty(Message))
        {
            descId = _idBase + "-desc";
            var msgNode = new UIText(Message)
            {
                Class = "text-center text-sm leading-relaxed text-secondary",
            };
            msgNode.Attributes["id"] = descId;
            msgNode.Attributes["data-slot"] = "arc-mobile-dialog-message";
            panelChildren.Add(msgNode);
        }

        if (Children is { Count: > 0 })
        {
            panelChildren.Add(new Div
            {
                Class = "flex flex-col gap-2",
                Children = Children,
            });
        }

        if (Actions is { Count: > 0 })
        {
            bool sideBySide = Actions.Count == 2;
            var actionNodes = new NodeList();
            for (int i = 0; i < Actions.Count; i++)
            {
                var action = Actions[i];
                var btn = new Button
                {
                    Key = "dialog-action-" + i.ToString(CultureInfo.InvariantCulture),
                    Label = action.Label,
                    Variant = action.Variant,
                    Destructive = action.Destructive,
                    Disabled = action.Disabled,
                    FullWidth = true,
                    OnClick = _ =>
                    {
                        action.OnClick?.Invoke();
                        if (CloseOnAction)
                        {
                            _open.Set(false);
                        }
                    },
                };
                actionNodes.Add(btn);
            }

            var actionsBar = new Div
            {
                Class = sideBySide
                    ? "mt-2 grid grid-cols-2 gap-2.5"
                    : "mt-2 flex flex-col gap-2",
                Children = actionNodes,
            };
            actionsBar.Attributes["data-slot"] = "arc-mobile-dialog-actions";
            panelChildren.Add(actionsBar);
        }

        var panel = new Div
        {
            Class = "relative z-10 flex w-full max-w-[340px] flex-col gap-3 rounded-[22px] border border-border bg-surface-raised p-5 text-foreground shadow-floating outline-none",
            Children = panelChildren,
        };
        panel.Attributes["data-slot"] = "arc-mobile-dialog-panel";
        panel.Attributes["role"] = "alertdialog";
        panel.Attributes["aria-modal"] = "true";
        if (titleId is not null)
        {
            panel.Attributes["aria-labelledby"] = titleId;
        }
        if (descId is not null)
        {
            panel.Attributes["aria-describedby"] = descId;
        }

        var scrim = new Div
        {
            Class = "absolute inset-0 bg-scrim",
            OnPointerDown = _ =>
            {
                if (dismissible)
                {
                    _open.Set(false);
                }
            },
        };
        scrim.Attributes["data-slot"] = "arc-mobile-dialog-scrim";

        var root = new Div
        {
            Children = [scrim, panel],
            OnKeyDown = e =>
            {
                if (e.Key == "Escape" && dismissible)
                {
                    e.PreventDefault();
                    _open.Set(false);
                }
            },
        };
        root.Attributes["data-state"] = "open";

        var styledRoot = MobileParts.Style(
            root,
            "arc-mobile-dialog",
            "fixed inset-0 z-50 flex items-center justify-center p-6",
            Class,
            Rest);

        return new FocusScope
        {
            Active = true,
            Loop = true,
            Trapped = true,
            Children = [styledRoot],
        };
    }
}
