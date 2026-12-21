using System.Globalization;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>A file staged in the <see cref="ChatComposer"/> attachment tray.</summary>
public sealed class ChatComposerFile
{
    internal ChatComposerFile(string id, StorageFile file, long? size)
    {
        Id = id;
        File = file;
        Name = file.Name;
        Size = size;
        IsImage = ChatComposer.IsImageName(file.Name);
    }

    public string Id { get; }
    public StorageFile File { get; }
    public string Name { get; }
    public long? Size { get; }
    public bool IsImage { get; }
}

/// <summary>
/// Standalone Arc chat composer with auto-growing multiline input, attachment tray (up to 10 files per add),
/// Enter-to-send / Shift+Enter-for-newline keyboard handling, and accent-highlighted send button.
/// </summary>
public class ChatComposer : Component
{
    public const int MaxFilesPerAdd = 10;

    private static readonly string[] s_imageExtensions = [".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp", ".avif", ".heic", ".svg"];

    private readonly State<string> _text = new(string.Empty);
    private readonly State<int> _filesVersion = new(0);
    private readonly Ref<Element> _inputRef = new();
    private readonly List<ChatComposerFile> _files = [];
    private int _counter;
    private string? _lastControlledText;

    public string? Text { get; set; }
    public string? Placeholder { get; set; } = "Message";
    public bool IsEnabled { get; set; } = true;
    public bool IsAttachmentEnabled { get; set; } = true;
    public IReadOnlyList<FilePickerFileType>? AcceptedFileTypes { get; set; }
    private ChatComposerLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ChatComposerLabels Labels
    {
        get => _labelsOverride ?? ChatComposerLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }
    private ChatComposerLabels EffectiveLabels =>
        _labelsOverride ?? ChatComposerLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    public string? Class { get; set; }
    public string? InlineStyle { get; set; }

    public Action<ChatComposer>? OnReady { get; set; }
    public Action<string>? OnTextChanged { get; set; }
    public Action<ChatSendEventArgs>? OnSent { get; set; }
    public event EventHandler<ChatSendEventArgs>? Sent;

    public IReadOnlyList<ChatComposerFile> Files => _files;
    public bool HasFiles => _files.Count > 0;
    public bool IsReady => IsEnabled && (!string.IsNullOrWhiteSpace(CurrentText) || _files.Count > 0);

    private string CurrentText => Text ?? _text.Peek();

    internal static bool IsImageName(string name) =>
        s_imageExtensions.Any(ext => name.EndsWith(ext, StringComparison.OrdinalIgnoreCase));

    public void FocusInput() => _inputRef.Current?.Focus();

    public void SetText(string value)
    {
        _text.Value = value ?? string.Empty;
        OnTextChanged?.Invoke(_text.Peek());
    }

    public bool Send()
    {
        if (!IsReady) return false;

        var trimmed = CurrentText.Trim();
        var files = _files.Select(f => f.File).ToArray();
        var attachments = _files.Select(f => new ChatAttachment(f.Id, f.Name, f.IsImage ? ChatAttachmentKind.Image : ChatAttachmentKind.File)
        {
            File = f.File,
            Size = f.Size,
        }).ToArray();

        var args = new ChatSendEventArgs(new ChatDraft(trimmed, files, attachments));
        OnSent?.Invoke(args);
        Sent?.Invoke(this, args);

        _files.Clear();
        _filesVersion.Value = _filesVersion.Peek() + 1;
        _text.Value = string.Empty;
        if (Text is not null) OnTextChanged?.Invoke(string.Empty);
        FocusInput();
        return true;
    }

    public async Task BrowseAsync()
    {
        if (!IsAttachmentEnabled || Platform.Files is not { IsSupported: true } storage) return;

        var options = new FilePickerOptions
        {
            Title = EffectiveLabels.Attach,
            AllowMultiple = true,
        };
        if (AcceptedFileTypes is not null)
        {
            foreach (var ft in AcceptedFileTypes) options.FileTypes.Add(ft);
        }

        IReadOnlyList<StorageFile> picked;
        try
        {
            picked = await storage.OpenFilesAsync(options);
        }
        catch
        {
            return;
        }

        await AddFilesAsync(picked);
    }

    public async Task AddFilesAsync(IEnumerable<StorageFile> items)
    {
        if (!IsAttachmentEnabled) return;
        var added = false;
        foreach (var file in items.Take(MaxFilesPerAdd).ToArray())
        {
            long? size = null;
            try
            {
                var bytes = await file.GetSizeAsync();
                if (bytes >= 0) size = bytes;
            }
            catch
            {
            }
            _files.Add(new ChatComposerFile($"file-{++_counter}", file, size));
            added = true;
        }
        if (added) _filesVersion.Value = _filesVersion.Peek() + 1;
    }

    public void RemoveFile(ChatComposerFile file)
    {
        if (_files.Remove(file))
        {
            _filesVersion.Value = _filesVersion.Peek() + 1;
        }
    }

    protected override bool PropsEqual(Component other) => false;

    protected override void AdoptProps(Component other)
    {
        var o = (ChatComposer)other;
        if (o.Text is not null && o.Text != _lastControlledText)
        {
            _lastControlledText = o.Text;
            _text.Value = o.Text;
        }
        Text = o.Text;
        Placeholder = o.Placeholder;
        IsEnabled = o.IsEnabled;
        IsAttachmentEnabled = o.IsAttachmentEnabled;
        AcceptedFileTypes = o.AcceptedFileTypes;
        Labels = o.Labels;
        Class = o.Class;
        InlineStyle = o.InlineStyle;
        OnReady = o.OnReady;
        OnTextChanged = o.OnTextChanged;
        OnSent = o.OnSent;
    }

    protected override void OnMount()
    {
        if (Text is not null)
        {
            _lastControlledText = Text;
            _text.Value = Text;
        }
        OnReady?.Invoke(this);
    }

    protected override Node Build()
    {
        var text = Text ?? _text.Value;
        _ = _filesVersion.Value;
        var ready = IsEnabled && (!string.IsNullOrWhiteSpace(text) || _files.Count > 0);
        _ = _labelsOverride is null ? ChatComposerLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var labels = EffectiveLabels;

        var rootChildren = new NodeList(2);

        if (_files.Count > 0)
        {
            var trayItems = new NodeList(_files.Count);
            foreach (var file in _files)
            {
                var captured = file;
                var removeBtn = new UIButton
                {
                    Class = "inline-flex items-center justify-center rounded-pill px-1.5 py-0.5 text-[11px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => RemoveFile(captured),
                    Children = [new UIText("×")],
                };
                removeBtn.Attributes["type"] = "button";
                removeBtn.Attributes["aria-label"] = labels.RemoveFile(file.Name);

                var meta = file.Size is { } bytes ? $"{file.Name} ({FormatBytes(bytes)})" : file.Name;
                trayItems.Add(new Div
                {
                    Key = file.Id,
                    Class = "inline-flex items-center gap-1.5 rounded-control border border-border bg-surface-muted px-2.5 py-1 text-xs text-foreground",
                    Children =
                    [
                        new UIText(file.IsImage ? "🖼" : "📎") { Class = "text-xs" },
                        new UIText(meta) { Class = "max-w-[180px] truncate" },
                        removeBtn,
                    ],
                });
            }

            var tray = new Div
            {
                Class = "flex flex-wrap items-center gap-2 border-b border-border px-3 py-2",
                Children = trayItems,
            };
            tray.Attributes["aria-label"] = labels.Attachments;
            rootChildren.Add(tray);
        }

        var rowChildren = new NodeList(3);

        if (IsAttachmentEnabled)
        {
            var attachBtn = new UIButton
            {
                Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-control text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                Disabled = !IsEnabled,
                OnClick = e => { _ = BrowseAsync(); },
                Children = [ArcParts.Glyph(ArcIcons.Paperclip, "size-4 pointer-events-none")],
            };
            attachBtn.Attributes["type"] = "button";
            attachBtn.Attributes["aria-label"] = labels.Attach;
            rowChildren.Add(attachBtn);
        }

        var lines = Math.Clamp(CountLines(text), 1, 6);
        var textarea = new TextArea
        {
            Ref = _inputRef,
            Value = text,
            Placeholder = Placeholder ?? "Message",
            Disabled = !IsEnabled,
            Class = "flex-1 min-w-0 resize-none bg-transparent text-sm leading-5 text-foreground placeholder:text-muted outline-none py-1.5 px-1",
            Style = FormattableString.Invariant($"min-height:{lines * 20 + 12}px;max-height:132px;"),
            OnInput = e =>
            {
                _text.Value = e.Value;
                OnTextChanged?.Invoke(e.Value);
            },
            OnKeyDown = e =>
            {
                if (e.Key == "Enter" && (e.Modifiers & KeyModifiers.Shift) == 0 && !e.IsRepeat)
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    Send();
                }
            },
        };
        rowChildren.Add(textarea);

        var sendBtn = new UIButton
        {
            Class = ArcParts.Cn(
                "inline-flex size-8 shrink-0 items-center justify-center rounded-control transition-colors cursor-pointer",
                ready
                    ? "bg-accent text-accent-foreground hover:opacity-90"
                    : "bg-surface-muted text-muted cursor-default"),
            Disabled = !ready,
            OnClick = _ => Send(),
            Children = [ArcParts.Glyph(ArcIcons.ArrowUp, "size-4 pointer-events-none")],
        };
        sendBtn.Attributes["type"] = "button";
        sendBtn.Attributes["aria-label"] = labels.Send;
        rowChildren.Add(sendBtn);

        rootChildren.Add(new Div
        {
            Class = "flex items-end gap-2 px-2.5 py-2",
            Children = rowChildren,
        });

        var box = new Div
        {
            Class = ArcParts.Cn(
                "flex flex-col rounded-panel border border-border bg-surface shadow-resting transition-colors focus-within:border-accent",
                Class),
            Style = InlineStyle,
            Children = rootChildren,
        };
        box.Attributes["data-slot"] = "arc-chat-composer";
        box.Attributes["data-ready"] = ready ? "true" : "false";
        return box;
    }

    private static int CountLines(string text)
    {
        if (string.IsNullOrEmpty(text)) return 1;
        var count = 1;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\n') count++;
        }
        return count;
    }

    internal static string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return string.Create(CultureInfo.InvariantCulture, $"{bytes / 1024.0:F0} KB");
        return string.Create(CultureInfo.InvariantCulture, $"{bytes / (1024.0 * 1024.0):F1} MB");
    }
}
