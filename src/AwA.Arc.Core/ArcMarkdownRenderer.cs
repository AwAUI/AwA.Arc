using System;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Optional Markdown rendering bridge registered by <c>AwA.Arc.Markdown</c> so packages such as
/// <c>AwA.Arc.Editor.Controls</c> can render rich Markdown overlays when <c>AwA.Arc.Markdown</c> is present
/// without taking a hard package dependency on Markdown/StreamMark.
/// </summary>
public static class ArcMarkdownRenderer
{
    /// <summary>Custom factory producing a <see cref="Node"/> for the given Markdown text and CSS class.</summary>
    public static Func<string, string?, Node>? Factory { get; set; }

    /// <summary>Renders <paramref name="markdown"/> via <see cref="Factory"/>, or falls back to plain wrapped text.</summary>
    public static Node Render(string markdown, string? className = null)
    {
        if (Factory is { } factory)
        {
            return factory(markdown, className);
        }

        return new Div
        {
            Class = className ?? "text-xs text-foreground whitespace-pre-wrap",
            Children = [new Text(markdown)],
        };
    }
}
