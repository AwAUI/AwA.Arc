using System;
using System.Collections.Generic;
using AwAUI.UI;

namespace AwA.Arc.A2UI;

/// <summary>Describes a fallback node rendered when a component is pending, unknown, or cyclic.</summary>
public sealed record A2UIFallbackInfo(
    string ComponentId,
    string ComponentType,
    string? CatalogId,
    A2UINodeState State);

/// <summary>
/// The view of one A2UI component type: builds an AwAUI <see cref="Node"/> for an <see cref="A2UINode"/>
/// within an <see cref="A2UIBuildContext"/>.
/// </summary>
public interface IA2UIComponentView
{
    /// <summary>Builds the AwAUI node tree representing <paramref name="node"/>.</summary>
    Node Build(A2UINode node, A2UIBuildContext context);
}

/// <summary>Convenient delegate-backed implementation of <see cref="IA2UIComponentView"/>.</summary>
public sealed class A2UIDelegateComponentView : IA2UIComponentView
{
    private readonly Func<A2UINode, A2UIBuildContext, Node> _builder;

    public A2UIDelegateComponentView(Func<A2UINode, A2UIBuildContext, Node> builder)
    {
        _builder = builder ?? throw new ArgumentNullException(nameof(builder));
    }

    public Node Build(A2UINode node, A2UIBuildContext context) => _builder(node, context);
}

/// <summary>Base class for stateful or structured A2UI component views.</summary>
public abstract class A2UIComponentView : IA2UIComponentView
{
    public Node Build(A2UINode node, A2UIBuildContext context) => BuildCore(node, context);

    protected abstract Node BuildCore(A2UINode node, A2UIBuildContext context);
}

/// <summary>Creates component views by catalog id and component type.</summary>
public sealed class A2UIComponentRegistry
{
    private readonly Dictionary<(string Catalog, string Type), Func<IA2UIComponentView>> _byCatalog = new();
    private readonly Dictionary<string, Func<IA2UIComponentView>> _byType = new(StringComparer.Ordinal);

    /// <summary>The default registry with both the basic catalog and the Arc catalog views.</summary>
    public static A2UIComponentRegistry Default { get; } = CreateDefault();

    /// <summary>Creates a new registry pre-populated with basic and Arc catalog views.</summary>
    public static A2UIComponentRegistry CreateDefault()
    {
        var registry = new A2UIComponentRegistry();
        A2UIBasicViews.RegisterAll(registry);
        A2UIArcViews.RegisterAll(registry);
        return registry;
    }

    /// <summary>Registers a view factory for a component type in a catalog (or any catalog when <paramref name="catalogId"/> is null).</summary>
    public A2UIComponentRegistry Register(string? catalogId, string type, Func<IA2UIComponentView> factory)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(factory);
        if (catalogId is null)
        {
            _byType[type] = factory;
        }
        else
        {
            _byCatalog[(catalogId, type)] = factory;
        }

        return this;
    }

    /// <summary>Registers a delegate view builder for a component type.</summary>
    public A2UIComponentRegistry Register(string? catalogId, string type, Func<A2UINode, A2UIBuildContext, Node> builder)
        => Register(catalogId, type, () => new A2UIDelegateComponentView(builder));

    /// <summary>Creates a view for <paramref name="node"/>, or null when no matching view is registered.</summary>
    public IA2UIComponentView? Create(A2UINode node)
    {
        var catalog = node.Component?.Catalog?.Id;
        if (catalog is not null && _byCatalog.TryGetValue((catalog, node.Type), out var factory))
        {
            return factory();
        }

        return _byType.TryGetValue(node.Type, out factory) ? factory() : null;
    }
}

/// <summary>Context shared across an <see cref="A2UISurfaceView"/> render pass.</summary>
public sealed class A2UIBuildContext
{
    public A2UIBuildContext(
        A2UISurface surface,
        A2UIComponentRegistry registry,
        Func<A2UIFallbackInfo, Node?>? pendingTemplate = null,
        Func<A2UIFallbackInfo, Node?>? errorTemplate = null,
        bool showErrorPlaceholders = false)
    {
        Surface = surface ?? throw new ArgumentNullException(nameof(surface));
        Registry = registry ?? throw new ArgumentNullException(nameof(registry));
        PendingTemplate = pendingTemplate;
        ErrorTemplate = errorTemplate;
        ShowErrorPlaceholders = showErrorPlaceholders;
    }

    public A2UISurface Surface { get; }
    public A2UIRenderer Renderer => Surface.Renderer;
    public A2UIComponentRegistry Registry { get; }
    public Func<A2UIFallbackInfo, Node?>? PendingTemplate { get; }
    public Func<A2UIFallbackInfo, Node?>? ErrorTemplate { get; }
    public bool ShowErrorPlaceholders { get; }

    /// <summary>Wraps a child <see cref="A2UINode"/> in a reactive <see cref="A2UINodePresenter"/>.</summary>
    public Node BuildChild(A2UINode child)
    {
        return new A2UINodePresenter
        {
            Key = child.InstanceId,
            A2Node = child,
            BuildContext = this,
        };
    }

    /// <summary>Wraps a list of child nodes in order.</summary>
    public NodeList BuildChildren(IReadOnlyList<A2UINode> children)
    {
        var list = new NodeList(children.Count);
        foreach (var child in children)
        {
            list.Add(BuildChild(child));
        }

        return list;
    }
}
