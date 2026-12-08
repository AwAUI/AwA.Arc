using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Dock;

/// <summary>
/// IDE-style <c>Ctrl+Tab</c> quick pane switcher overlay listing panes in MRU activation order
/// with keyboard navigation (Up/Down/Tab/Enter/Escape) and pointer click selection.
/// </summary>
public sealed partial class DockPaneSwitcher : Component
{
    /// <summary>Whether the switcher modal is currently open.</summary>
    public bool IsOpen { get; set; }

    /// <summary>Panes listed in MRU order.</summary>
    public IReadOnlyList<DockPane> Panes { get; set; } = Array.Empty<DockPane>();

    /// <summary>Index of the currently highlighted row.</summary>
    public int SelectedIndex { get; set; }

    /// <summary>Optional heading caption (defaults to "Switch Pane").</summary>
    public string Title { get; set; } = "Switch Pane";

    /// <summary>Invoked when the user hovers or moves highlight to a row index.</summary>
    public Action<int>? OnHighlightIndex { get; set; }

    /// <summary>Invoked when the user confirms a pane selection.</summary>
    public Action<DockPane>? OnSelectPane { get; set; }

    /// <summary>Invoked when the user cancels or clicks outside the switcher.</summary>
    public Action? OnCancel { get; set; }

    /// <summary>Additional Tailwind classes merged onto the switcher card.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        if (!IsOpen)
        {
            return new Div { Class = "hidden" };
        }

        var panes = Panes ?? Array.Empty<DockPane>();
        int selected = panes.Count > 0 ? Math.Clamp(SelectedIndex, 0, panes.Count - 1) : -1;

        var rows = new NodeList(panes.Count);
        for (int i = 0; i < panes.Count; i++)
        {
            int idx = i;
            var pane = panes[i];
            bool isSelected = idx == selected;

            var left = new NodeList(3);
            if (pane.Icon is not null)
            {
                left.Add(ArcDockParts.Glyph(pane.Icon, "size-4 shrink-0 text-secondary pointer-events-none"));
            }
            else
            {
                left.Add(ArcDockParts.Glyph(ArcIcons.FileText, "size-4 shrink-0 text-muted pointer-events-none"));
            }
            left.Add(new UIText(pane.Title)
            {
                Class = "truncate text-xs font-medium text-foreground",
            });
            if (pane.IsDirty)
            {
                left.Add(new Span { Class = "size-1.5 shrink-0 rounded-pill bg-accent" });
            }

            string stateLabel = pane.State switch
            {
                DockPaneState.Floating => "Floating",
                DockPaneState.AutoHidden => "Auto-hidden",
                _ => pane.Group?.IsDocumentGroup == true ? "Document" : "Tool",
            };

            var rowBtn = new UIButton
            {
                Key = "sw-" + pane.Id,
                Class = ArcDockParts.Cn(
                    "flex w-full items-center justify-between gap-3 rounded-control border-0 px-2.5 py-2 text-left transition-colors cursor-pointer outline-none",
                    isSelected
                        ? "bg-accent-subtle text-foreground"
                        : "bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnPointerEnter = _ => OnHighlightIndex?.Invoke(idx),
                OnClick = e =>
                {
                    e.StopPropagation();
                    OnSelectPane?.Invoke(pane);
                },
                Children =
                [
                    new Div { Class = "flex min-w-0 flex-1 items-center gap-2", Children = left },
                    new Span(stateLabel) { Class = "shrink-0 rounded-pill bg-surface-muted px-2 py-0.5 text-[10px] font-medium text-muted" },
                ],
            };
            rowBtn.Attributes["type"] = "button";
            rowBtn.Attributes["role"] = "option";
            rowBtn.Attributes["aria-selected"] = isSelected ? "true" : "false";
            rowBtn.Attributes["data-slot"] = "arc-dock-switcher-item";
            rowBtn.Attributes["data-index"] = idx.ToString(CultureInfo.InvariantCulture);
            rowBtn.Attributes["data-pane-id"] = pane.Id;
            rows.Add(rowBtn);
        }

        if (rows.Count == 0)
        {
            rows.Add(new Div
            {
                Class = "px-3 py-4 text-center text-xs text-muted",
                Children = [new UIText("No open panes")],
            });
        }

        var card = ArcDockParts.Style(
            new Div
            {
                Role = Role.Dialog,
                TabIndex = 0,
                OnPointerDown = e => e.StopPropagation(),
                OnKeyDown = e => HandleKeyDown(e, panes, selected),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between border-b border-border px-3 py-2",
                        Children =
                        [
                            new UIText(Title) { Class = "text-xs font-semibold text-foreground" },
                            new UIText("Ctrl+Tab · Enter · Esc") { Class = "text-[10px] text-muted" },
                        ],
                    },
                    new Div
                    {
                        Role = Role.ListBox,
                        Class = "flex max-h-[320px] flex-col gap-0.5 overflow-y-auto p-1.5",
                        Children = rows,
                    },
                ],
            },
            "arc-dock-pane-switcher",
            "arc-dock-switcher-enter flex w-[340px] max-w-[90%] flex-col overflow-hidden rounded-surface border border-border-strong bg-surface-raised shadow-floating text-foreground outline-none",
            Class,
            Rest);

        var backdrop = new Div
        {
            Class = "absolute inset-0 z-50 flex items-center justify-center bg-scrim/30 p-4",
            OnPointerDown = _ => OnCancel?.Invoke(),
            Children = [card],
        };
        backdrop.Attributes["data-slot"] = "arc-dock-switcher-backdrop";
        return backdrop;
    }

    private void HandleKeyDown(KeyEvent e, IReadOnlyList<DockPane> panes, int selected)
    {
        if (e.Key == "Escape")
        {
            e.PreventDefault();
            e.StopPropagation();
            OnCancel?.Invoke();
            return;
        }
        if (panes.Count == 0)
        {
            return;
        }
        if (e.Key == "ArrowDown")
        {
            e.PreventDefault();
            e.StopPropagation();
            OnHighlightIndex?.Invoke((selected + 1) % panes.Count);
        }
        else if (e.Key == "ArrowUp")
        {
            e.PreventDefault();
            e.StopPropagation();
            OnHighlightIndex?.Invoke((selected - 1 + panes.Count) % panes.Count);
        }
        else if (e.Key == "Enter" && selected >= 0 && selected < panes.Count)
        {
            e.PreventDefault();
            e.StopPropagation();
            OnSelectPane?.Invoke(panes[selected]);
        }
    }
}
