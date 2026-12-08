using System;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIPortal = AwAUI.UI.Portal;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Presentation mode when <see cref="FullScreenPanel"/> enters full screen.</summary>
public enum FullScreenMode
{
    Overlay,
    Viewport,
}

/// <summary>
/// Container panel that expands its content seamlessly into a full-viewport overlay portal
/// with a built-in toggle button and Escape key exit.
/// </summary>
public sealed partial class FullScreenPanel : Component
{
    private readonly ControllableState<bool> _fullScreen = new();

    /// <summary>Controlled full-screen state.</summary>
    public bool? IsFullScreen { get; set; }

    /// <summary>Initial uncontrolled full-screen state.</summary>
    public bool DefaultFullScreen { get; set; }

    /// <summary>Invoked when full-screen mode changes.</summary>
    public Action<bool>? FullScreenChanged { get; set; }

    /// <summary>Optional panel title displayed in the header bar.</summary>
    public string? Title { get; set; }

    /// <summary>Full-screen display mode (default <see cref="FullScreenMode.Overlay"/>).</summary>
    public FullScreenMode Mode { get; set; } = FullScreenMode.Overlay;

    /// <summary>Shows the built-in Enter/Exit full-screen toggle button (default true).</summary>
    public bool ShowToggleButton { get; set; } = true;

    /// <summary>Allows pressing Escape to exit full-screen mode (default true).</summary>
    public bool ExitOnEscape { get; set; } = true;

    /// <summary>Content rendered inside the panel.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Additional Tailwind classes merged onto the panel container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool full = _fullScreen.Sync(IsFullScreen, DefaultFullScreen, FullScreenChanged);

        var headerChildren = new NodeList(2);
        if (!string.IsNullOrEmpty(Title))
        {
            headerChildren.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground truncate" });
        }
        else
        {
            headerChildren.Add(new Div { Class = "flex-1" });
        }

        if (ShowToggleButton)
        {
            var toggleBtn = new UIButton
            {
                Class = "inline-flex h-7 items-center gap-1.5 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => _fullScreen.Set(!full),
                Children =
                [
                    ArcParts.Glyph(full ? ArcIcons.Minimize2 : ArcIcons.Maximize2, "size-3.5 pointer-events-none"),
                    new UIText(full ? "Exit full screen" : "Full screen"),
                ],
            };
            toggleBtn.Attributes["type"] = "button";
            toggleBtn.Attributes["aria-pressed"] = full ? "true" : "false";
            toggleBtn.Attributes["data-slot"] = "arc-fullscreen-toggle";
            headerChildren.Add(toggleBtn);
        }

        var panelChildren = new NodeList(2);
        if (!string.IsNullOrEmpty(Title) || ShowToggleButton)
        {
            panelChildren.Add(new Div
            {
                Class = "flex items-center justify-between gap-2 border-b border-border-subtle px-3.5 py-2",
                Children = headerChildren,
            });
        }
        panelChildren.Add(new Div
        {
            Class = "min-h-0 flex-1 overflow-auto p-4",
            Children = Children ?? new NodeList(),
        });

        var surface = new Div
        {
            TabIndex = full ? 0 : -1,
            OnKeyDown = e =>
            {
                if (full && ExitOnEscape && e.Key == "Escape")
                {
                    e.PreventDefault();
                    _fullScreen.Set(false);
                }
            },
            Children = panelChildren,
        };
        surface.Attributes["data-fullscreen"] = full ? "true" : "false";
        surface.Attributes["data-mode"] = Mode.ToString().ToLowerInvariant();

        if (full)
        {
            var fullSurface = ArcParts.Style(
                surface,
                "arc-fullscreen-panel",
                "fixed inset-0 z-50 flex flex-col bg-surface text-foreground outline-none",
                Class,
                Rest);

            var placeholder = new Div
            {
                Class = "flex h-24 w-full items-center justify-center rounded-panel border border-dashed border-border text-xs text-muted",
                Children = [new UIText("Viewing in full screen")],
            };
            placeholder.Attributes["data-slot"] = "arc-fullscreen-placeholder";

            return new Fragment
            {
                Children =
                [
                    placeholder,
                    new UIPortal
                    {
                        ZOrder = OverlayZOrder.Toast - 10,
                        Children = [fullSurface],
                    },
                ],
            };
        }

        return ArcParts.Style(
            surface,
            "arc-fullscreen-panel",
            "flex w-full flex-col overflow-hidden rounded-panel border border-border bg-surface shadow-resting",
            Class,
            Rest);
    }
}
