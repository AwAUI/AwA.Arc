using System;
using System.Globalization;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.A2UI;

/// <summary>
/// Reactive presenter hosting a single <see cref="A2UINode"/>. Subscribes to <see cref="A2UINode.Changed"/>,
/// handles pending/unknown/cyclic states, applies flex <c>weight</c> and accessibility attributes,
/// and delegates rendering to the matched <see cref="IA2UIComponentView"/>.
/// </summary>
public sealed partial class A2UINodePresenter : Component
{
    private readonly State<int> _revision = new(0);
    private A2UINode? _subscribed;
    private IA2UIComponentView? _cachedView;
    private string? _cachedType;
    private string? _cachedCatalog;

    public A2UINode? A2Node { get; set; }
    public A2UIBuildContext? BuildContext { get; set; }

    protected override void OnUnmount()
    {
        Unsubscribe();
        _cachedView = null;
    }

    private void SyncSubscription(A2UINode? node)
    {
        if (ReferenceEquals(_subscribed, node))
        {
            return;
        }

        Unsubscribe();
        _subscribed = node;
        if (node is not null)
        {
            node.Changed += OnNodeChanged;
            node.Destroyed += OnNodeDestroyed;
        }
    }

    private void Unsubscribe()
    {
        if (_subscribed is not null)
        {
            _subscribed.Changed -= OnNodeChanged;
            _subscribed.Destroyed -= OnNodeDestroyed;
            _subscribed = null;
        }
    }

    private void OnNodeChanged(object? sender, A2UINodeChangedEventArgs e)
    {
        _revision.Value = _revision.Peek() + 1;
    }

    private void OnNodeDestroyed(object? sender, EventArgs e)
    {
        Unsubscribe();
        _revision.Value = _revision.Peek() + 1;
    }

    protected override Node Build()
    {
        _ = _revision.Value;
        var node = A2Node;
        var ctx = BuildContext;
        SyncSubscription(node);

        if (node is null || ctx is null)
        {
            return new Div { Class = "hidden" };
        }

        var fallback = new A2UIFallbackInfo(node.ComponentId, node.Type, node.Component?.Catalog?.Id, node.State);
        Node content;
        if (node.State == A2UINodeState.Pending)
        {
            content = ctx.PendingTemplate?.Invoke(fallback) ?? new Div { Class = "hidden" };
        }
        else if (node.State == A2UINodeState.Cyclic || node.State == A2UINodeState.UnknownType)
        {
            content = ctx.ErrorTemplate?.Invoke(fallback)
                ?? (ctx.ShowErrorPlaceholders ? A2UIBasicViews.ErrorStrip(fallback) : new Div { Class = "hidden" });
        }
        else
        {
            var catId = node.Component?.Catalog?.Id;
            if (_cachedView is null || _cachedType != node.Type || _cachedCatalog != catId)
            {
                _cachedView = ctx.Registry.Create(node);
                _cachedType = node.Type;
                _cachedCatalog = catId;
            }

            if (_cachedView is not null)
            {
                content = _cachedView.Build(node, ctx);
            }
            else
            {
                content = ctx.ErrorTemplate?.Invoke(fallback)
                    ?? (ctx.ShowErrorPlaceholders ? A2UIBasicViews.ErrorStrip(fallback) : new Div { Class = "hidden" });
            }
        }

        double? weight = node.GetNumber("weight");
        string? style = null;
        if (weight is { } w && double.IsFinite(w) && w > 0)
        {
            style = string.Format(CultureInfo.InvariantCulture, "flex-grow: {0:0.###}; flex-basis: 0px; min-width: 0px;", w);
        }

        var wrapper = new Div
        {
            Class = "min-w-0",
            Style = style,
            Children = [content],
        };
        wrapper.Attributes["data-slot"] = "a2ui-node";
        wrapper.Attributes["data-a2ui-id"] = node.ComponentId;
        wrapper.Attributes["data-a2ui-type"] = node.Type;

        if (!string.IsNullOrWhiteSpace(node.Accessibility.Label))
        {
            wrapper.Attributes["aria-label"] = node.Accessibility.Label;
        }
        if (!string.IsNullOrWhiteSpace(node.Accessibility.Description))
        {
            wrapper.Attributes["aria-description"] = node.Accessibility.Description;
        }
        if (node.Accessibility.Hidden)
        {
            wrapper.Attributes["aria-hidden"] = "true";
        }

        return wrapper;
    }
}
