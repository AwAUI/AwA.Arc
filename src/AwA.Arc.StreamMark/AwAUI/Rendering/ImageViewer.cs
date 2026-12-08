using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using StreamMark.AwAUI.Extensions;
using StreamMark.AwAUI.Images;

namespace StreamMark.AwAUI.Rendering;

/// <summary>全屏图片查看器（以 Portal 覆盖层显示原图，点击遮罩或按 Esc 关闭）。</summary>
internal sealed class ImageViewerOverlay : Component
{
    private readonly State<ImageLease?> _fullLease = new((ImageLease?)null);
    private ImageLease? _previewLease;
    private CancellationTokenSource? _cts;

    public required ImagePipeline Pipeline { get; set; }
    public required string Url { get; set; }
    public string? Alt { get; set; }
    public ImageLease? InitialLease { get; set; }
    public required MarkdownStyle Style { get; set; }
    public required Action Close { get; set; }

    protected override void OnMount()
    {
        _previewLease = InitialLease;
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        var root = Root;
        _ = Task.Run(async () =>
        {
            try
            {
                var result = await Pipeline.LoadAsync(Url, 0, token).ConfigureAwait(false);
                if (result.Status == ImageLoadStatus.Loaded && result.Lease is { } lease)
                {
                    StreamUiDispatch.Post(root, () =>
                    {
                        if (token.IsCancellationRequested)
                        {
                            lease.Dispose();
                            return;
                        }
                        _fullLease.Value?.Dispose();
                        _fullLease.Value = lease;
                    });
                }
                else
                {
                    result.Dispose();
                }
            }
            catch (OperationCanceledException) { }
        }, token);
    }

    protected override void OnUnmount()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
        if (_fullLease.Peek() is { } full)
        {
            full.Evict();
            full.Dispose();
        }
        _previewLease?.Dispose();
        _previewLease = null;
    }

    protected override Node Build()
    {
        var active = _fullLease.Value ?? _previewLease;
        var closeBtn = MarkdownActionButton.Build(MarkdownIcons.Close, "Close", Color.White, Color.FromRgba(255, 255, 255, 48), false, Close);
        return new Portal
        {
            ZOrder = 900,
            Children =
            [
                new Div
                {
                    TabIndex = 0,
                    Style = "position:fixed;inset:0;background:rgba(0,0,0,0.82);display:flex;flex-direction:column;align-items:center;justify-content:center;padding:32px;",
                    OnClick = _ => Close(),
                    OnKeyDown = e => { if (e.Key == "Escape") { e.PreventDefault(); Close(); } },
                    Children =
                    [
                        new Div
                        {
                            Style = "position:fixed;top:16px;right:16px;",
                            Children = [closeBtn],
                        },
                        new DrawingSurface
                        {
                            Style = "width:100%;height:100%;max-width:90vw;max-height:85vh;",
                            AlwaysRepaint = true,
                            OnClick = e => e.StopPropagation(),
                            Draw = ctx =>
                            {
                                var img = active?.Image;
                                if (img is null) return;
                                var box = ctx.ContentBox;
                                var nat = img.Size;
                                if (nat.Width <= 0 || nat.Height <= 0) return;
                                var scale = MathF.Min(1f, MathF.Min(box.Width / nat.Width, box.Height / nat.Height));
                                var w = nat.Width * scale;
                                var h = nat.Height * scale;
                                var dst = new Rect(box.X + (box.Width - w) * 0.5f, box.Y + (box.Height - h) * 0.5f, w, h);
                                img.Draw(ctx.DrawingContext, dst);
                            },
                        },
                        string.IsNullOrEmpty(Alt)
                            ? new Div()
                            : new Text(Alt) { Style = "margin-top:12px;font-size:13px;color:rgba(255,255,255,0.85);" },
                    ],
                },
            ],
        };
    }
}

/// <summary>引用来源悬停卡片（&lt;Citation id&gt; 悬停时显示于 Portal 层）。</summary>
internal static class SourceCardOverlay
{
    public static Node Build(Rect anchorClientRect, CitationSource source, MarkdownStyle style, Action? open, Action close)
    {
        var bg = MarkdownStyle.ToCss(style.CodeBackgroundColor);
        var border = MarkdownStyle.ToCss(style.CodeBorderColor);
        var fg = MarkdownStyle.ToCss(style.ForegroundColor);
        var muted = MarkdownStyle.ToCss(style.SecondaryForegroundColor);
        var host = Uri.TryCreate(source.Url, UriKind.Absolute, out var uri) ? uri.Host : null;
        var site = string.Join(" · ", new[] { source.SiteName, host }.Where(s => !string.IsNullOrEmpty(s)).Distinct(StringComparer.OrdinalIgnoreCase));

        var x = MathF.Max(8f, anchorClientRect.X);
        var y = anchorClientRect.Bottom + 6f;

        var items = new NodeList(3);
        items.Add(new Text(source.Title) { Style = $"font-size:13px;font-weight:600;color:{fg};line-height:1.4;" });
        if (site.Length > 0)
        {
            items.Add(new Text(site) { Style = $"font-size:11px;color:{muted};margin-top:4px;" });
        }
        if (!string.IsNullOrWhiteSpace(source.Snippet))
        {
            items.Add(new Text(source.Snippet) { Style = $"font-size:12px;color:{muted};margin-top:6px;line-height:1.45;" });
        }

        return new Portal
        {
            ZOrder = 700,
            Children =
            [
                new Div
                {
                    Style = FormattableString.Invariant($"position:fixed;left:{x:F0}px;top:{y:F0}px;width:320px;padding:12px;border-radius:8px;background:{bg};border:1px solid {border};box-shadow:0 4px 16px rgba(0,0,0,0.25);cursor:{(open is not null ? "pointer" : "default")};display:flex;flex-direction:column;"),
                    OnPointerLeave = _ => close(),
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        open?.Invoke();
                        close();
                    },
                    Children = items,
                },
            ],
        };
    }
}
