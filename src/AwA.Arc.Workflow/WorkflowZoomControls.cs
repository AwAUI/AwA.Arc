using System;
using System.Globalization;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Workflow;

/// <summary>
/// Compact floating control bar for a <see cref="WorkflowCanvas"/> providing Zoom Out, Zoom % pill
/// (click to reset 100%), Zoom In, Fit to View, Auto-Arrange, Undo, Redo, and Lock toggle actions.
/// </summary>
public sealed partial class WorkflowZoomControls : Component
{
    private readonly State<int> _revision = new(0);
    private WorkflowCanvas? _observed;

    /// <summary>The <see cref="WorkflowCanvas"/> controlled by this toolbar.</summary>
    public WorkflowCanvas? Target { get; set; }

    /// <summary>Whether to show the Auto-Arrange button (default true).</summary>
    public bool ShowAutoArrange { get; set; } = true;

    /// <summary>Whether to show Undo and Redo buttons (default true).</summary>
    public bool ShowUndoRedo { get; set; } = true;

    /// <summary>Whether to show the Lock/Unlock toggle button (default true).</summary>
    public bool ShowLockToggle { get; set; } = true;

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount() => Observe(Target);

    protected override void OnUnmount() => Observe(null);

    private void Observe(WorkflowCanvas? canvas)
    {
        if (ReferenceEquals(_observed, canvas)) return;
        if (_observed is not null)
        {
            _observed.SceneChanged -= OnTargetChanged;
        }
        _observed = canvas;
        if (_observed is not null)
        {
            _observed.SceneChanged += OnTargetChanged;
        }
    }

    private void OnTargetChanged()
    {
        if (IsMounted)
        {
            _revision.Value = _revision.Peek() + 1;
        }
    }

    protected override Node Build()
    {
        var target = Target;
        UseEffect(() =>
        {
            Observe(target);
            return null;
        }, target);

        _ = _revision.Value;

        double zoom = target?.Zoom ?? 1.0;
        bool hasTarget = target is not null;
        bool locked = target?.EffectiveLocked ?? false;
        bool canZoomOut = hasTarget && zoom > (target!.MinZoom + 1e-4);
        bool canZoomIn = hasTarget && zoom < (target!.MaxZoom - 1e-4);
        bool canUndo = hasTarget && !locked && (target!.Graph?.History.CanUndo ?? false);
        bool canRedo = hasTarget && !locked && (target!.Graph?.History.CanRedo ?? false);
        bool canArrange = hasTarget && !locked && (target!.Graph?.Nodes.Count ?? 0) > 0;

        string percentText = ((int)Math.Round(zoom * 100.0)).ToString(CultureInfo.InvariantCulture) + "%";

        var items = new NodeList(12);

        // Zoom out / % pill / Zoom in / Fit to view
        items.Add(BuildIconButton(
            "zoom-out",
            ArcIcons.Minus,
            "Zoom out",
            canZoomOut,
            active: false,
            () => target?.ZoomOut()));

        var resetBtn = new UIButton
        {
            Disabled = !hasTarget,
            Class = WorkflowParts.Cn(
                "inline-flex h-7 min-w-[48px] items-center justify-center rounded-control px-1.5 text-xs font-medium tabular-nums transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                hasTarget
                    ? "text-foreground hover:bg-surface-muted cursor-pointer"
                    : "text-muted opacity-50 cursor-default"),
            AriaLabel = $"Reset zoom ({percentText})",
            OnClick = e =>
            {
                e.StopPropagation();
                target?.ResetZoom();
            },
            Children = [new UIText(percentText)],
        };
        resetBtn.Attributes["type"] = "button";
        resetBtn.Attributes["title"] = "Reset zoom to 100%";
        resetBtn.Attributes["data-action"] = "zoom-reset";
        items.Add(resetBtn);

        items.Add(BuildIconButton(
            "zoom-in",
            ArcIcons.Plus,
            "Zoom in",
            canZoomIn,
            active: false,
            () => target?.ZoomIn()));

        items.Add(BuildIconButton(
            "fit-to-view",
            ArcIcons.Maximize2,
            "Fit to view",
            hasTarget,
            active: false,
            () => target?.FitToView()));

        if (ShowAutoArrange)
        {
            items.Add(BuildDivider());
            items.Add(BuildIconButton(
                "auto-arrange",
                ArcIcons.LayoutGrid,
                "Auto-arrange",
                canArrange,
                active: false,
                () => target?.AutoArrange()));
        }

        if (ShowUndoRedo)
        {
            items.Add(BuildDivider());
            items.Add(BuildIconButton(
                "undo",
                ArcIcons.Undo2,
                "Undo",
                canUndo,
                active: false,
                () => target?.Undo()));
            items.Add(BuildIconButton(
                "redo",
                ArcIcons.Redo2,
                "Redo",
                canRedo,
                active: false,
                () => target?.Redo()));
        }

        if (ShowLockToggle)
        {
            items.Add(BuildDivider());
            items.Add(BuildIconButton(
                "toggle-lock",
                locked ? ArcIcons.Lock : ArcIcons.LockOpen,
                locked ? "Unlock canvas" : "Lock canvas",
                hasTarget,
                active: locked,
                () => target?.ToggleLock()));
        }

        var bar = new Div
        {
            Role = Role.Toolbar,
            AriaLabel = "Workflow canvas controls",
            Children = items,
        };

        return WorkflowParts.Style(
            bar,
            "arc-workflow-zoom-controls",
            "inline-flex items-center gap-0.5 rounded-pill border border-border bg-surface/95 p-1 shadow-floating select-none",
            Class,
            Rest);
    }

    private static Node BuildIconButton(
        string actionName,
        SvgDocument icon,
        string label,
        bool enabled,
        bool active,
        Action onClick)
    {
        var btn = new UIButton
        {
            Disabled = !enabled,
            Class = WorkflowParts.Cn(
                "inline-flex size-7 items-center justify-center rounded-pill transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                !enabled
                    ? "text-muted opacity-40 cursor-default"
                    : active
                        ? "bg-accent-subtle text-accent hover:bg-accent-subtle/80 cursor-pointer"
                        : "text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer"),
            AriaLabel = label,
            OnClick = e =>
            {
                e.StopPropagation();
                onClick();
            },
            Children = [WorkflowParts.Glyph(icon, "size-3.5 shrink-0 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["title"] = label;
        btn.Attributes["data-action"] = actionName;
        if (active)
        {
            btn.Attributes["aria-pressed"] = "true";
        }
        return btn;
    }

    private static Node BuildDivider()
        => new Div { Class = "mx-0.5 h-4 w-px bg-border-subtle shrink-0" };
}
