using System;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Toolbar builder for <see cref="PageViewer"/> (1:1 port of <c>TKCode.Arc/Media/PageViewer/PageViewerToolbar.cs</c>
/// with full backward compatibility for AwA.Arc <c>data-slot</c> selectors, page jump input, zoom preset &amp; fit-mode
/// popover menu, layout cycle (Single / Continuous / TwoPage), rotation controls, and Pan/Select toggle).
/// </summary>
internal static class PageViewerToolbar
{
    public readonly record struct State(
        int CurrentPage,
        int PageCount,
        double Zoom,
        double MinZoom,
        double MaxZoom,
        PageLayoutMode LayoutMode,
        PageFitMode FitMode,
        PageInteractionMode InteractionMode,
        int RotationDegrees,
        bool IsZoomMenuOpen,
        bool IsNarrow,
        bool ShowRotationControls,
        string PageDraft,
        Node? ToolbarStart,
        Node? ToolbarEnd);

    public readonly record struct Callbacks(
        Action OnPrevious,
        Action OnNext,
        Action<string> OnPageDraftInput,
        Action OnPageDraftCommit,
        Action OnPageDraftRevert,
        Action OnZoomOut,
        Action OnZoomReset,
        Action OnZoomIn,
        Action OnToggleZoomMenu,
        Action<double> OnSelectZoomStep,
        Action<PageFitMode> OnSelectFitMode,
        Action OnCycleLayout,
        Action OnRotateCcw,
        Action OnRotateCw,
        Action OnToggleInteraction);

    public readonly record struct Refs(
        Ref<Element> PageTotalRef,
        Ref<Element> ZoomReadoutRef);

    public static Node Build(in State state, in Callbacks cb, in Refs refs)
    {
        bool empty = state.PageCount == 0;
        var s = state;
        var c = cb;

        // ---- Navigation group: Prev, Page jump input / Total, Next ----
        var prevBtn = ArcParts.IconButton(
            ArcIcons.ChevronLeft,
            "Previous page",
            _ => c.OnPrevious(),
            "size-7 rounded-control",
            disabled: empty || s.CurrentPage <= 0);
        prevBtn.Attributes["data-slot"] = "arc-page-viewer-prev";

        var pageInput = new UIInput
        {
            Value = empty ? "" : s.PageDraft,
            Disabled = empty,
            AriaLabel = "Page number",
            Class = "h-7 w-[56px] rounded-control border border-border bg-surface px-1.5 text-center text-xs font-medium tabular-nums text-foreground outline-none focus:border-accent focus:ring-2 focus:ring-focus-ring disabled:opacity-45",
            OnInput = e => c.OnPageDraftInput(e.Value),
            OnBlur = _ => c.OnPageDraftRevert(),
            OnKeyDown = e =>
            {
                if (e.Key == "Enter")
                {
                    e.PreventDefault();
                    c.OnPageDraftCommit();
                }
                else if (e.Key == "Escape")
                {
                    e.PreventDefault();
                    c.OnPageDraftRevert();
                }
            },
        };
        pageInput.Attributes["data-slot"] = "arc-page-viewer-page-input";

        var pageTotal = new UIText("/ " + s.PageCount.ToString(CultureInfo.InvariantCulture))
        {
            Ref = refs.PageTotalRef,
            Class = "min-w-[2.2rem] text-xs font-medium tabular-nums text-muted select-none",
        };
        pageTotal.Attributes["data-slot"] = "arc-page-viewer-page-total";

        var nextBtn = ArcParts.IconButton(
            ArcIcons.ChevronRight,
            "Next page",
            _ => c.OnNext(),
            "size-7 rounded-control",
            disabled: empty || s.CurrentPage >= s.PageCount - 1);
        nextBtn.Attributes["data-slot"] = "arc-page-viewer-next";

        var navGroup = new Div
        {
            Class = "flex items-center gap-1",
            Children = [prevBtn, pageInput, pageTotal, nextBtn],
        };

        // ---- Zoom group: ZoomOut, Zoom% reset/menu, ZoomIn ----
        var zoomOutBtn = ArcParts.IconButton(
            ArcIcons.ZoomOut,
            "Zoom out",
            _ => c.OnZoomOut(),
            "size-7 rounded-control",
            disabled: empty || s.Zoom <= s.MinZoom + 1e-3);
        zoomOutBtn.Attributes["data-slot"] = "arc-page-viewer-zoom-out";

        string zoomPct = Math.Round(s.Zoom * 100.0).ToString("0", CultureInfo.InvariantCulture) + "%";
        var zoomReadoutSpan = new UIText(zoomPct)
        {
            Ref = refs.ZoomReadoutRef,
            Class = "tabular-nums",
        };

        var zoomResetBtn = new UIButton
        {
            Disabled = empty,
            AriaLabel = "Reset zoom to 100%",
            Class = "inline-flex h-7 min-w-[3.25rem] items-center justify-center rounded-control px-2 text-xs font-medium tabular-nums text-secondary hover:bg-surface-muted hover:text-foreground disabled:opacity-45 cursor-pointer",
            OnClick = _ => c.OnZoomReset(),
            Children = [zoomReadoutSpan],
        };
        zoomResetBtn.Attributes["type"] = "button";
        zoomResetBtn.Attributes["data-slot"] = "arc-page-viewer-zoom-reset";

        var zoomMenuTrigger = new UIButton
        {
            Disabled = empty,
            AriaLabel = "Zoom presets and fit modes",
            Class = ArcParts.Cn(
                "inline-flex h-7 items-center gap-1 rounded-control border px-2 text-xs font-medium transition-colors disabled:opacity-45 cursor-pointer",
                s.IsZoomMenuOpen || s.FitMode != PageFitMode.None
                    ? "border-accent bg-accent-subtle text-accent"
                    : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
            OnClick = _ => c.OnToggleZoomMenu(),
            Children =
            [
                new UIText(FitLabel(s.FitMode)) { Class = "text-[11px] font-medium" },
                ArcParts.Glyph(ArcIcons.ChevronDown, "size-3 pointer-events-none"),
            ],
        };
        zoomMenuTrigger.Attributes["type"] = "button";
        zoomMenuTrigger.Attributes["aria-expanded"] = s.IsZoomMenuOpen ? "true" : "false";
        zoomMenuTrigger.Attributes["data-slot"] = "arc-page-viewer-zoom-menu-trigger";

        var zoomInBtn = ArcParts.IconButton(
            ArcIcons.ZoomIn,
            "Zoom in",
            _ => c.OnZoomIn(),
            "size-7 rounded-control",
            disabled: empty || s.Zoom >= s.MaxZoom - 1e-3);
        zoomInBtn.Attributes["data-slot"] = "arc-page-viewer-zoom-in";

        var zoomMenuWrap = new Div
        {
            Class = "relative inline-flex items-center",
            Children = [zoomMenuTrigger],
        };

        var zoomGroup = new Div
        {
            Class = "flex items-center gap-1",
            Children = [zoomOutBtn, zoomResetBtn, zoomInBtn, zoomMenuWrap],
        };

        // ---- View controls group: Layout, Rotation, Pan/Select ----
        var viewChildren = new NodeList(5);

        if (!s.IsNarrow)
        {
            var layoutIcon = s.LayoutMode switch
            {
                PageLayoutMode.Single => ArcIcons.File,
                PageLayoutMode.TwoPage => ArcIcons.Columns2,
                _ => ArcIcons.Rows2,
            };
            string layoutText = s.LayoutMode switch
            {
                PageLayoutMode.Single => "Single",
                PageLayoutMode.TwoPage => "Two-page",
                _ => "Continuous",
            };

            var layoutBtn = new UIButton
            {
                Disabled = empty,
                AriaLabel = "Cycle page layout mode",
                Class = "inline-flex h-7 items-center gap-1.5 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground disabled:opacity-45 cursor-pointer",
                OnClick = _ => c.OnCycleLayout(),
                Children =
                [
                    ArcParts.Glyph(layoutIcon, "size-3.5 pointer-events-none"),
                    new UIText(layoutText),
                ],
            };
            layoutBtn.Attributes["type"] = "button";
            layoutBtn.Attributes["data-slot"] = "arc-page-viewer-layout";
            viewChildren.Add(layoutBtn);

            if (s.ShowRotationControls)
            {
                var rotCcw = ArcParts.IconButton(
                    ArcIcons.RotateCcw,
                    "Rotate counter-clockwise",
                    _ => c.OnRotateCcw(),
                    "size-7 rounded-control",
                    disabled: empty);
                rotCcw.Attributes["data-slot"] = "arc-page-viewer-rotate-ccw";

                var rotCw = ArcParts.IconButton(
                    ArcIcons.RotateCw,
                    "Rotate clockwise",
                    _ => c.OnRotateCw(),
                    "size-7 rounded-control",
                    disabled: empty);
                rotCw.Attributes["data-slot"] = "arc-page-viewer-rotate-cw";

                viewChildren.Add(rotCcw);
                viewChildren.Add(rotCw);
            }

            var modeBtn = new UIButton
            {
                Disabled = empty,
                AriaLabel = s.InteractionMode == PageInteractionMode.Pan ? "Switch to select mode" : "Switch to pan mode",
                Class = ArcParts.Cn(
                    "inline-flex h-7 items-center gap-1.5 rounded-control border px-2.5 text-xs font-medium transition-colors disabled:opacity-45 cursor-pointer",
                    s.InteractionMode == PageInteractionMode.Pan
                        ? "border-accent bg-accent-subtle text-accent"
                        : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => c.OnToggleInteraction(),
                Children =
                [
                    ArcParts.Glyph(PageViewerTokens.HandIcon, "size-3.5 pointer-events-none"),
                    new UIText(s.InteractionMode == PageInteractionMode.Pan ? "Pan" : "Select"),
                ],
            };
            modeBtn.Attributes["type"] = "button";
            modeBtn.Attributes["data-slot"] = "arc-page-viewer-mode";
            viewChildren.Add(modeBtn);
        }

        var leftGroup = new NodeList(2);
        if (s.ToolbarStart is not null)
        {
            leftGroup.Add(s.ToolbarStart);
        }
        leftGroup.Add(navGroup);

        var rightGroup = new NodeList(2);
        if (viewChildren.Count > 0)
        {
            rightGroup.Add(new Div { Class = "flex items-center gap-1.5", Children = viewChildren });
        }
        if (s.ToolbarEnd is not null)
        {
            rightGroup.Add(s.ToolbarEnd);
        }

        var toolbar = new Div
        {
            Role = Role.Toolbar,
            AriaLabel = "Page viewer toolbar",
            Class = "relative z-20 flex min-h-[48px] flex-wrap items-center justify-between gap-2 border-b border-border bg-surface-muted/50 px-2.5 py-1.5",
            Children =
            [
                new Div { Class = "flex items-center gap-2", Children = leftGroup },
                zoomGroup,
                new Div { Class = "flex items-center gap-2", Children = rightGroup },
            ],
        };
        toolbar.Attributes["data-slot"] = "arc-page-viewer-toolbar";
        toolbar.Attributes["data-narrow"] = s.IsNarrow ? "true" : "false";
        toolbar.Attributes["data-empty"] = empty ? "true" : "false";
        return toolbar;
    }

    internal static Node BuildZoomMenu(in State s, in Callbacks c)
    {
        var items = new NodeList(16);
        var cb = c;

        items.Add(BuildMenuRow(
            key: "fit-actual",
            label: "Actual size (100%)",
            slot: "arc-page-viewer-fit-actual",
            dataVal: "actual",
            selected: s.FitMode == PageFitMode.None && Math.Abs(s.Zoom - 1.0) < 1e-3,
            onClick: () => cb.OnZoomReset()));

        items.Add(BuildMenuRow(
            key: "fit-width",
            label: "Fit width",
            slot: "arc-page-viewer-fit-width",
            dataVal: "width",
            selected: s.FitMode == PageFitMode.Width,
            onClick: () => cb.OnSelectFitMode(PageFitMode.Width)));

        items.Add(BuildMenuRow(
            key: "fit-height",
            label: "Fit height",
            slot: "arc-page-viewer-fit-height",
            dataVal: "height",
            selected: s.FitMode == PageFitMode.Height,
            onClick: () => cb.OnSelectFitMode(PageFitMode.Height)));

        items.Add(BuildMenuRow(
            key: "fit-page",
            label: "Fit page",
            slot: "arc-page-viewer-fit-page",
            dataVal: "page",
            selected: s.FitMode == PageFitMode.Page,
            onClick: () => cb.OnSelectFitMode(PageFitMode.Page)));

        items.Add(new Div { Key = "zoom-sep", Class = "my-1 h-px bg-border" });

        foreach (double step in PageLayoutEngine.ZoomSteps)
        {
            if (step < s.MinZoom - 1e-3 || step > s.MaxZoom + 1e-3)
            {
                continue;
            }
            double captured = step;
            bool isSelected = s.FitMode == PageFitMode.None && Math.Abs(s.Zoom - step) < 1e-3;
            string label = Math.Round(step * 100.0).ToString("0", CultureInfo.InvariantCulture) + "%";
            items.Add(BuildMenuRow(
                key: "zoom-" + label,
                label: label,
                slot: "arc-page-viewer-zoom-option",
                dataVal: label,
                selected: isSelected,
                onClick: () => cb.OnSelectZoomStep(captured)));
        }

        var menu = new Div
        {
            Role = Role.Menu,
            AriaLabel = "Zoom presets",
            Class = "absolute right-3 top-12 z-50 mt-1 flex max-h-72 w-44 flex-col overflow-y-auto rounded-panel border border-border bg-surface p-1 shadow-raised",
            Children = items,
        };
        menu.Attributes["data-slot"] = "arc-page-viewer-zoom-menu";
        return menu;
    }

    private static Node BuildMenuRow(string key, string label, string slot, string dataVal, bool selected, Action onClick)
    {
        var btn = new UIButton
        {
            Key = key,
            Role = Role.MenuItem,
            Class = ArcParts.Cn(
                "flex w-full shrink-0 items-center justify-between rounded-control px-2.5 py-1.5 text-left text-xs transition-colors cursor-pointer",
                selected
                    ? "bg-accent-subtle font-medium text-accent"
                    : "text-foreground hover:bg-surface-muted"),
            OnClick = _ => onClick(),
            Children =
            [
                new UIText(label) { Class = "tabular-nums" },
                selected
                    ? ArcParts.Glyph(ArcIcons.Check, "size-3.5 text-accent pointer-events-none")
                    : new Div { Class = "size-3.5" },
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-checked"] = selected ? "true" : "false";
        btn.Attributes["data-slot"] = slot;
        btn.Attributes["data-value"] = dataVal;
        return btn;
    }

    private static string FitLabel(PageFitMode fit) => fit switch
    {
        PageFitMode.Width => "Fit W",
        PageFitMode.Height => "Fit H",
        PageFitMode.Page => "Fit",
        _ => "Zoom",
    };
}
