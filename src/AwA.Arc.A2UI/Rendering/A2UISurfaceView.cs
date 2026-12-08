using System;
using AwAUI.Tailwind;
using AwAUI.UI;

namespace AwA.Arc.A2UI;

/// <summary>
/// Shows one A2UI surface using AwA.Arc controls. Give it a <see cref="Renderer"/> and a <see cref="SurfaceId"/>
/// (it waits for the surface to be created and clears when deleted), or a <see cref="Surface"/> directly.
/// </summary>
public sealed partial class A2UISurfaceView : Component
{
    private readonly State<int> _revision = new(0);
    private A2UIRenderer? _listeningRenderer;
    private A2UISurface? _listeningSurface;

    /// <summary>The renderer that owns the surface (paired with <see cref="SurfaceId"/>).</summary>
    public A2UIRenderer? Renderer { get; set; }

    /// <summary>The id of the surface to show.</summary>
    public string? SurfaceId { get; set; }

    /// <summary>The surface to show directly; takes precedence over <see cref="SurfaceId"/>.</summary>
    public A2UISurface? Surface { get; set; }

    /// <summary>Component registry; null uses <see cref="A2UIComponentRegistry.Default"/>.</summary>
    public A2UIComponentRegistry? Registry { get; set; }

    /// <summary>Shown while the surface or its root component has not arrived; null shows a skeleton.</summary>
    public Node? PendingContent { get; set; }

    /// <summary>Builds a placeholder for a pending child node.</summary>
    public Func<A2UIFallbackInfo, Node?>? PendingTemplate { get; set; }

    /// <summary>Builds a placeholder for an unknown or cyclic node.</summary>
    public Func<A2UIFallbackInfo, Node?>? ErrorTemplate { get; set; }

    /// <summary>When true, unknown or cyclic components show a compact error strip.</summary>
    public bool ShowErrorPlaceholders { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>The surface currently resolved by this view, or null.</summary>
    public A2UISurface? ShownSurface => ResolveSurface();

    protected override void OnUnmount()
    {
        UnsubscribeRenderer();
        UnsubscribeSurface();
    }

    private A2UISurface? ResolveSurface()
    {
        var renderer = Surface?.Renderer ?? Renderer;
        var surface = Surface ?? (SurfaceId is { } id ? renderer?.GetSurface(id) : null);
        return surface is { IsDeleted: true } ? null : surface;
    }

    private void SyncRenderer(A2UIRenderer? renderer)
    {
        if (ReferenceEquals(_listeningRenderer, renderer))
        {
            return;
        }

        UnsubscribeRenderer();
        _listeningRenderer = renderer;
        if (renderer is not null)
        {
            renderer.SurfaceCreated += OnSurfacesChanged;
            renderer.SurfaceDeleted += OnSurfacesChanged;
        }
    }

    private void UnsubscribeRenderer()
    {
        if (_listeningRenderer is not null)
        {
            _listeningRenderer.SurfaceCreated -= OnSurfacesChanged;
            _listeningRenderer.SurfaceDeleted -= OnSurfacesChanged;
            _listeningRenderer = null;
        }
    }

    private void SyncSurface(A2UISurface? surface)
    {
        if (ReferenceEquals(_listeningSurface, surface))
        {
            return;
        }

        UnsubscribeSurface();
        _listeningSurface = surface;
        if (surface is not null)
        {
            surface.RootChanged += OnSurfaceChanged;
        }
    }

    private void UnsubscribeSurface()
    {
        if (_listeningSurface is not null)
        {
            _listeningSurface.RootChanged -= OnSurfaceChanged;
            _listeningSurface = null;
        }
    }

    private void OnSurfacesChanged(object? sender, A2UISurfaceEventArgs e)
    {
        if (e.Surface.Id == SurfaceId || ReferenceEquals(e.Surface, _listeningSurface))
        {
            _revision.Value = _revision.Peek() + 1;
        }
    }

    private void OnSurfaceChanged(object? sender, EventArgs e)
    {
        _revision.Value = _revision.Peek() + 1;
    }

    protected override Node Build()
    {
        _ = _revision.Value;
        var renderer = Surface?.Renderer ?? Renderer;
        SyncRenderer(renderer);
        var surface = ResolveSurface();
        SyncSurface(surface);

        Node body;
        if (surface?.Root is { } rootNode)
        {
            var registry = Registry ?? A2UIComponentRegistry.Default;
            var ctx = new A2UIBuildContext(surface, registry, PendingTemplate, ErrorTemplate, ShowErrorPlaceholders);
            body = ctx.BuildChild(rootNode);
        }
        else
        {
            body = PendingContent ?? BuildPendingSkeleton();
        }

        var container = new Div
        {
            Children = [body],
        };
        container.Attributes["data-slot"] = "a2ui-surface";
        if (surface is not null)
        {
            container.Attributes["data-surface-id"] = surface.Id;
        }
        if (Rest is { Count: > 0 })
        {
            container.MergeAttributes(Rest);
        }

        container.Class = TailwindMerge.Cn("block w-full min-w-0 text-foreground", container.Class.Text, Class);
        return container;
    }

    private static Node BuildPendingSkeleton()
    {
        var box = new Div
        {
            Class = "flex flex-col gap-2.5 p-3",
            Children =
            [
                new Skeleton { Class = "h-4 w-2/5 rounded-control" },
                new Skeleton { Class = "h-3 w-4/5 rounded-control" },
                new Skeleton { Class = "h-3 w-3/5 rounded-control" },
            ],
        };
        box.Attributes["data-slot"] = "a2ui-pending";
        return box;
    }
}
