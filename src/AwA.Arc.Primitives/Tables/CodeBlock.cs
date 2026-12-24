using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Framed code display surface with optional filename/language header bar, line number gutter,
/// and copy action button with timed check-mark confirmation.
/// </summary>
public sealed partial class CodeBlock : Component
{
    private State<bool> _copied => field ??= new(false);
    private IDisposable? _resetTimer;
    private ICodeSyntaxSession? _session;
    private string? _sessionLanguage;
    private ICodeSyntaxHighlighter? _sessionProvider;

    public string Code { get; set; } = "";
    public string? Language { get; set; }
    public string? FileName { get; set; }
    public bool ShowLineNumbers { get; set; } = true;
    public bool ShowCopyButton { get; set; } = true;
    public Action<string>? OnCopy { get; set; }
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _resetTimer?.Dispose();
        _resetTimer = null;
        _session?.Dispose();
        _session = null;
    }

    protected override Node Build()
    {
        string code = Code ?? "";
        bool copied = _copied.Value;
        bool hasHeader = !string.IsNullOrEmpty(FileName) || !string.IsNullOrEmpty(Language) || ShowCopyButton;

        var containerChildren = new NodeList(2);

        if (hasHeader)
        {
            var leftItems = new NodeList(3);
            if (!string.IsNullOrEmpty(FileName))
            {
                leftItems.Add(ArcParts.Glyph(ArcIcons.FileCode, "size-4 text-muted shrink-0 pointer-events-none"));
                leftItems.Add(new UIText(FileName)
                {
                    Class = "text-xs font-medium text-foreground truncate",
                });
            }

            if (!string.IsNullOrEmpty(Language))
            {
                leftItems.Add(new UIText(Language)
                {
                    Class = "rounded-pill border border-border bg-surface px-2 py-0.5 text-[11px] font-medium text-secondary",
                });
            }

            var headerChildren = new NodeList(2);
            headerChildren.Add(new Div
            {
                Class = "flex items-center gap-2 min-w-0",
                Children = leftItems,
            });

            if (ShowCopyButton)
            {
                var copyBtn = new UIButton
                {
                    Class = ArcParts.Cn(
                        "inline-flex items-center gap-1.5 rounded-control px-2.5 py-1 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        copied
                            ? "bg-success-subtle text-success"
                            : "text-secondary hover:bg-surface hover:text-foreground"),
                    OnClick = _ => HandleCopy(code),
                    Children =
                    [
                        ArcParts.Glyph(copied ? ArcIcons.Check : ArcIcons.Copy, "size-3.5 shrink-0 pointer-events-none"),
                        new UIText(copied ? "Copied" : "Copy"),
                    ],
                };
                copyBtn.Attributes["type"] = "button";
                copyBtn.Attributes["aria-label"] = copied ? "Copied code" : "Copy code";
                headerChildren.Add(copyBtn);
            }

            var header = new Div
            {
                Class = "flex items-center justify-between gap-3 border-b border-border bg-surface-muted px-4 py-2",
                Children = headerChildren,
            };
            header.Attributes["data-slot"] = "arc-code-block-header";
            containerChildren.Add(header);
        }

        string normalized = code.Replace("\r\n", "\n", StringComparison.Ordinal);
        string[] lines = normalized.Split('\n');
        var highlighted = HighlightLines(normalized, Language);
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
        var lineNodes = new NodeList(lines.Length);

        for (int i = 0; i < lines.Length; i++)
        {
            var rowChildren = new NodeList(2);
            if (ShowLineNumbers)
            {
                rowChildren.Add(new UIText((i + 1).ToString(CultureInfo.InvariantCulture))
                {
                    Class = "w-10 shrink-0 pr-4 text-right text-xs text-muted select-none tabular-nums leading-6",
                });
            }

            rowChildren.Add(BuildCodeLine(lines[i], highlighted is not null && i < highlighted.Count ? highlighted[i] : default, isDark));

            lineNodes.Add(new Div
            {
                Class = "flex items-baseline px-4 hover:bg-surface-muted/60",
                Children = rowChildren,
            });
        }

        var body = new Div
        {
            Class = "flex flex-col overflow-x-auto bg-surface-muted/45 py-3 font-mono",
            Children = lineNodes,
        };
        body.Attributes["data-slot"] = "arc-code-block-body";
        containerChildren.Add(body);

        return ArcParts.Style(
            new Div { Children = containerChildren },
            "arc-code-block",
            "flex flex-col overflow-hidden rounded-panel border border-border bg-surface shadow-resting",
            Class,
            Rest);
    }

    private IReadOnlyList<ImmutableArray<CodeBlockSyntaxSpan>>? HighlightLines(string code, string? language)
    {
        var provider = CodeBlockHighlighter.Provider;
        if (provider is null || string.IsNullOrWhiteSpace(language))
        {
            if (_session is not null)
            {
                _session.Dispose();
                _session = null;
                _sessionLanguage = null;
                _sessionProvider = null;
            }
            return null;
        }
        if (!ReferenceEquals(_sessionProvider, provider) || !string.Equals(_sessionLanguage, language, StringComparison.Ordinal))
        {
            _session?.Dispose();
            _session = CodeBlockHighlighter.CreateSession(language);
            _sessionLanguage = language;
            _sessionProvider = provider;
        }
        return _session?.Update(code);
    }

    private static Node BuildCodeLine(string line, ImmutableArray<CodeBlockSyntaxSpan> spans, bool isDark)
    {
        if (line.Length == 0)
        {
            return new UIText(" ") { Class = "flex-1 font-mono text-[13px] leading-6 text-foreground whitespace-pre" };
        }
        if (spans.IsDefaultOrEmpty)
        {
            return new UIText(line) { Class = "flex-1 font-mono text-[13px] leading-6 text-foreground whitespace-pre" };
        }

        var parts = new NodeList(spans.Length * 2 + 1);
        int cursor = 0;
        foreach (var s in spans)
        {
            int start = Math.Clamp(s.Start, cursor, line.Length);
            int end = Math.Clamp(s.Start + s.Length, start, line.Length);
            if (start > cursor)
            {
                parts.Add(new Span { Children = { new TextNode(line.Substring(cursor, start - cursor)) } });
            }
            if (end > start)
            {
                var hex = Oklch.ToCssHex(CodeBlockSyntaxColors.Get(s.Kind, isDark));
                string style = s.Kind == CodeBlockSyntaxKind.Comment
                    ? $"color:{hex};font-style:italic;"
                    : $"color:{hex};";
                parts.Add(new Span
                {
                    Style = style,
                    Children = { new TextNode(line.Substring(start, end - start)) },
                });
            }
            cursor = end;
        }
        if (cursor < line.Length)
        {
            parts.Add(new Span { Children = { new TextNode(line.Substring(cursor)) } });
        }
        return new Div
        {
            Class = "flex-1 font-mono text-[13px] leading-6 text-foreground whitespace-pre",
            Children = parts,
        };
    }

    private void HandleCopy(string code)
    {
        if (Root?.Input.Clipboard is { } clipboard)
        {
            _ = clipboard.SetTextAsync(code);
        }

        OnCopy?.Invoke(code);
        _copied.Value = true;
        _resetTimer?.Dispose();
        _resetTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(1800), () =>
        {
            _resetTimer = null;
            _copied.Value = false;
        });
    }
}
