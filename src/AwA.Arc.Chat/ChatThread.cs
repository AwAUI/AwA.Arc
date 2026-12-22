using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using StreamMark.AwAUI;
using StreamMark.AwAUI.Extensions;
using StreamMark.AwAUI.Plugins;
using StreamMark.AwAUI.Rendering;
using StreamMark.Core.Parsing;
using UIButton = AwAUI.UI.Button;
using UIComponent = AwAUI.UI.Component;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Arc conversation thread: grouped messages by author and time window, day separators, outgoing/incoming bubbles,
/// Markdown (with live incremental streaming via <see cref="AppendToMessage"/> / <see cref="CompleteMessage"/>) or
/// PlainText rendering, reactions with emoji picker, delivery status &amp; retry, read receipts, typing indicator,
/// scroll pinning with unread jump pill, and integrated <see cref="ChatComposer"/>.
/// </summary>
public class ChatThread : UIComponent
{
    private static readonly IReadOnlyList<string> s_defaultReactions = ["👍", "❤️", "😂", "🎉", "👀", "🙏"];

    private readonly State<int> _version = new(0);
    private readonly State<string?> _openPickerMessageId = new((string?)null);
    private readonly ScrollController _scrollController = new();
    private readonly ObservableCollection<ChatMessage> _internalMessages = [];
    private readonly Dictionary<string, MarkdownStream> _activeStreams = new(StringComparer.Ordinal);
    private readonly HashSet<string> _completingStreams = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ChatParticipant> _participantMap = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<ChatParticipant>> _readByMap = new(StringComparer.Ordinal);
    private readonly HashSet<ChatMessage> _watchedMessages = [];

    private INotifyCollectionChanged? _subscribedCollection;
    private IReadOnlyList<ChatMessage>? _lastSource;
    private ChatComposer? _composer;
    private bool _isPinned = true;
    private int _unreadCount;
    private int _lastMessageCount;
    private bool _attached;
    private int _generatedId;

    public static IReadOnlyList<string> DefaultReactions => s_defaultReactions;

    /// <summary>
    /// Default Markdown services for chat bubbles: Arc syntax highlighting plus chat-style single-newline line breaks.
    /// </summary>
    public static MarkdownServices DefaultMarkdownServices { get; } = new()
    {
        Plugins = [new MarkdownHighlightPlugin(), new ChatThreadLineBreakPlugin()],
    };

    public ChatThread()
    {
        _scrollController.Scrolled += OnScrolled;
    }

    public IReadOnlyList<ChatMessage>? Messages { get; set; }
    public IEnumerable<ChatParticipant>? Participants { get; set; }
    public string? CurrentUserId { get; set; }
    public IEnumerable<string>? TypingParticipantIds { get; set; }
    public IReadOnlyDictionary<string, string>? ReadBy { get; set; }
    public IReadOnlyList<string> Reactions { get; set; } = s_defaultReactions;
    public string? Placeholder { get; set; } = "Message";
    public bool IsComposerVisible { get; set; } = true;
    public bool IsAttachmentEnabled { get; set; } = true;
    public IReadOnlyList<FilePickerFileType>? AcceptedFileTypes { get; set; }
    public TimeSpan GroupWindow { get; set; } = TimeSpan.FromMinutes(5);
    public CultureInfo? Culture { get; set; }
    public TimeZoneInfo? TimeZone { get; set; }
    public string Label { get; set; } = "Conversation";
    private ChatThreadLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ChatThreadLabels Labels
    {
        get => _labelsOverride ?? ChatThreadLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }
    private ChatThreadLabels EffectiveLabels =>
        _labelsOverride ?? ChatThreadLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    public ChatMessageFormat MessageFormat { get; set; } = ChatMessageFormat.Markdown;
    public MarkdownServices? MarkdownServices { get; set; }
    public StreamRevealOptions? StreamReveal { get; set; }
    public bool ShowStreamCaret { get; set; } = true;
    public string? Class { get; set; }
    public string? InlineStyle { get; set; }

    public Action<ChatThread>? OnReady { get; set; }
    public Action<ChatSendEventArgs>? OnSendRequested { get; set; }
    public Action<ChatReactionToggledEventArgs>? OnReactionToggled { get; set; }
    public Action<ChatRetryEventArgs>? OnRetryRequested { get; set; }
    public Action<ChatAttachmentEventArgs>? OnAttachmentClicked { get; set; }

    public event EventHandler<ChatSendEventArgs>? SendRequested;
    public event EventHandler<ChatReactionToggledEventArgs>? ReactionToggled;
    public event EventHandler<ChatRetryEventArgs>? RetryRequested;
    public event EventHandler<ChatAttachmentEventArgs>? AttachmentClicked;

    public bool IsPinned => _isPinned;
    public int UnreadCount => _unreadCount;
    public ChatComposer? Composer => _composer;

    private IReadOnlyList<ChatMessage> EffectiveMessages => Messages ?? _internalMessages;
    private MarkdownServices EffectiveMarkdownServices => MarkdownServices ?? DefaultMarkdownServices;
    private bool HasRetryHandler => OnRetryRequested is not null || RetryRequested is not null;

    /// <summary>
    /// Appends a streamed chunk directly into the message with <paramref name="messageId"/>, creating a paced
    /// <see cref="MarkdownStream"/> automatically so tokens reveal smoothly without full re-parsing.
    /// </summary>
    public bool AppendToMessage(string messageId, string chunk)
    {
        if (string.IsNullOrEmpty(messageId) || string.IsNullOrEmpty(chunk)) return false;
        var msg = FindMessage(messageId);
        if (msg is null) return false;

        if (!_activeStreams.TryGetValue(messageId, out var stream) || _completingStreams.Contains(messageId))
        {
            if (_completingStreams.Remove(messageId) && _activeStreams.Remove(messageId, out var oldStream))
            {
                oldStream.Dispose();
            }
            var services = EffectiveMarkdownServices;
            stream = new MarkdownStream(
                pacing: null,
                smooth: true,
                fadeDuration: TimeSpan.FromMilliseconds(220),
                profile: services.Profile,
                reveal: ResolveStreamReveal())
            {
                ShowCaret = ShowStreamCaret,
            };
            if (!string.IsNullOrEmpty(msg.Text))
            {
                stream.Push(msg.Text);
            }
            _activeStreams[messageId] = stream;
            Bump();
        }

        msg.AppendStreamed(chunk);
        stream.Push(chunk);
        if (_isPinned) ScrollToBottom();
        return true;
    }

    /// <summary>Completes an active incremental stream for <paramref name="messageId"/>.</summary>
    public bool CompleteMessage(string messageId)
    {
        var msg = FindMessage(messageId);
        msg?.SealStreamed();
        if (_activeStreams.TryGetValue(messageId, out var stream) && _completingStreams.Add(messageId))
        {
            void OnCompleted()
            {
                stream.Completed -= OnCompleted;
                if (_activeStreams.TryGetValue(messageId, out var current) && ReferenceEquals(current, stream))
                {
                    _activeStreams.Remove(messageId);
                    _completingStreams.Remove(messageId);
                    stream.Dispose();
                    if (_attached) Bump();
                }
            }

            stream.Completed += OnCompleted;
            stream.Complete();
            if (stream.Document.IsComplete)
            {
                OnCompleted();
            }
            return true;
        }
        return false;
    }

    /// <summary>Scrolls to the newest message and clears <see cref="UnreadCount"/>.</summary>
    public void ScrollToBottom()
    {
        _isPinned = true;
        _unreadCount = 0;
        var maxY = Math.Max(0, _scrollController.ContentSize.Height - _scrollController.ViewportSize.Height);
        _scrollController.JumpTo(_scrollController.OffsetX, maxY);
        Bump();
    }

    public void FocusComposer() => _composer?.FocusInput();

    private ChatMessage? FindMessage(string id)
    {
        var list = EffectiveMessages;
        for (var i = list.Count - 1; i >= 0; i--)
        {
            if (string.Equals(list[i].Id, id, StringComparison.Ordinal)) return list[i];
        }
        return null;
    }

    private StreamRevealOptions ResolveStreamReveal()
    {
        var configured = StreamReveal;
        return ArcThemeManager.Peek().MotionLevel switch
        {
            ArcMotionLevel.Off => configured is null
                ? StreamRevealOptions.None
                : StreamRevealOptions.None with { Unit = configured.Unit, CharsPerSecond = configured.CharsPerSecond },
            ArcMotionLevel.Reduced => configured?.Kind == StreamRevealKind.None
                ? configured
                : StreamRevealOptions.DefaultFade with
                {
                    Duration = TimeSpan.FromMilliseconds(140),
                    Unit = configured?.Unit ?? StreamMark.Core.Pacing.StreamRevealUnit.Letter,
                    CharsPerSecond = configured?.CharsPerSecond,
                },
            _ => configured ?? StreamRevealOptions.DefaultFade,
        };
    }

    protected override bool PropsEqual(UIComponent other) => false;

    protected override void AdoptProps(UIComponent other)
    {
        var o = (ChatThread)other;
        Messages = o.Messages;
        Participants = o.Participants;
        CurrentUserId = o.CurrentUserId;
        TypingParticipantIds = o.TypingParticipantIds;
        ReadBy = o.ReadBy;
        Reactions = o.Reactions ?? s_defaultReactions;
        Placeholder = o.Placeholder;
        IsComposerVisible = o.IsComposerVisible;
        IsAttachmentEnabled = o.IsAttachmentEnabled;
        AcceptedFileTypes = o.AcceptedFileTypes;
        GroupWindow = o.GroupWindow;
        Culture = o.Culture;
        TimeZone = o.TimeZone;
        Label = o.Label;
        Labels = o.Labels;
        MessageFormat = o.MessageFormat;
        MarkdownServices = o.MarkdownServices;
        StreamReveal = o.StreamReveal;
        ShowStreamCaret = o.ShowStreamCaret;
        Class = o.Class;
        InlineStyle = o.InlineStyle;
        OnReady = o.OnReady;
        OnSendRequested = o.OnSendRequested;
        OnReactionToggled = o.OnReactionToggled;
        OnRetryRequested = o.OnRetryRequested;
        OnAttachmentClicked = o.OnAttachmentClicked;
        SyncSubscriptions();
    }

    protected override void OnMount()
    {
        _attached = true;
        SyncSubscriptions();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        _attached = false;
        _scrollController.Scrolled -= OnScrolled;
        UnsubscribeAll();
        foreach (var stream in _activeStreams.Values) stream.Dispose();
        _activeStreams.Clear();
        _completingStreams.Clear();
    }

    private void SyncSubscriptions()
    {
        var source = EffectiveMessages;
        if (!ReferenceEquals(source, _lastSource))
        {
            if (_subscribedCollection is not null) _subscribedCollection.CollectionChanged -= OnCollectionChanged;
            _lastSource = source;
            _subscribedCollection = source as INotifyCollectionChanged;
            if (_subscribedCollection is not null) _subscribedCollection.CollectionChanged += OnCollectionChanged;
            _lastMessageCount = source.Count;
        }

        // Subscribe to INotifyPropertyChanged on all messages
        foreach (var m in source)
        {
            if (_watchedMessages.Add(m))
            {
                m.PropertyChanged += OnMessagePropertyChanged;
            }
        }
    }

    private void UnsubscribeAll()
    {
        if (_subscribedCollection is not null) _subscribedCollection.CollectionChanged -= OnCollectionChanged;
        _subscribedCollection = null;
        foreach (var m in _watchedMessages) m.PropertyChanged -= OnMessagePropertyChanged;
        _watchedMessages.Clear();
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        var list = EffectiveMessages;
        if (list.Count > _lastMessageCount && !_isPinned)
        {
            for (var i = _lastMessageCount; i < list.Count; i++)
            {
                if (!string.Equals(list[i].AuthorId, CurrentUserId, StringComparison.Ordinal))
                {
                    _unreadCount++;
                }
            }
        }
        _lastMessageCount = list.Count;
        SyncSubscriptions();
        Bump();
        if (_isPinned)
        {
            Root?.RequestAfterLayout(() =>
            {
                var maxY = Math.Max(0, _scrollController.ContentSize.Height - _scrollController.ViewportSize.Height);
                _scrollController.JumpTo(_scrollController.OffsetX, maxY);
            });
        }
    }

    private void OnMessagePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is ChatMessage msg && e.PropertyName == nameof(ChatMessage.Text) && _activeStreams.ContainsKey(msg.Id))
        {
            // Streamed text updates are handled incrementally by MarkdownStream without forcing full thread rebuild.
            return;
        }
        Bump();
    }

    private void OnScrolled(ScrollEvent e)
    {
        var maxY = Math.Max(0, _scrollController.ContentSize.Height - _scrollController.ViewportSize.Height);
        var pinned = maxY <= 8 || e.Offset.Y >= maxY - 48;
        if (pinned != _isPinned || (pinned && _unreadCount > 0))
        {
            _isPinned = pinned;
            if (pinned) _unreadCount = 0;
            Bump();
        }
    }

    private void HandleComposerSent(ChatSendEventArgs e)
    {
        OnSendRequested?.Invoke(e);
        SendRequested?.Invoke(this, e);
        if (!e.Handled && Messages is null)
        {
            var id = $"msg-{++_generatedId}";
            var message = new ChatMessage(id, CurrentUserId ?? "me", e.Draft.Text, DateTimeOffset.Now)
            {
                Attachments = e.Draft.Attachments.Count > 0 ? e.Draft.Attachments : null,
                Status = ChatMessageStatus.Sent,
            };
            _internalMessages.Add(message);
            ScrollToBottom();
        }
    }

    private void HandleToggleReaction(ChatMessage message, string emoji)
    {
        _openPickerMessageId.Value = null;
        var args = new ChatReactionToggledEventArgs(message, emoji);
        OnReactionToggled?.Invoke(args);
        ReactionToggled?.Invoke(this, args);
        if (!args.Handled && Messages is null)
        {
            var list = message.Reactions is null ? new List<ChatReaction>() : new List<ChatReaction>(message.Reactions);
            var idx = list.FindIndex(r => string.Equals(r.Emoji, emoji, StringComparison.Ordinal));
            if (idx >= 0)
            {
                var cur = list[idx];
                if (cur.Mine)
                {
                    if (cur.Count <= 1) list.RemoveAt(idx);
                    else list[idx] = cur with { Count = cur.Count - 1, Mine = false };
                }
                else
                {
                    list[idx] = cur with { Count = cur.Count + 1, Mine = true };
                }
            }
            else
            {
                list.Add(new ChatReaction(emoji, 1, Mine: true));
            }
            message.Reactions = list;
        }
    }

    private void HandleRetry(ChatMessage message)
    {
        var args = new ChatRetryEventArgs(message);
        OnRetryRequested?.Invoke(args);
        RetryRequested?.Invoke(this, args);
    }

    private void HandleAttachmentClick(ChatMessage message, ChatAttachment attachment)
    {
        var args = new ChatAttachmentEventArgs(message, attachment);
        OnAttachmentClicked?.Invoke(args);
        AttachmentClicked?.Invoke(this, args);
        if (!args.Handled && !string.IsNullOrWhiteSpace(attachment.Url)
            && Uri.TryCreate(attachment.Url, UriKind.Absolute, out var uri)
            && uri.Scheme is "http" or "https" && Platform.Launcher is { IsSupported: true } launcher)
        {
            _ = launcher.LaunchUriAsync(uri);
        }
    }

    private void Bump()
    {
        if (_attached) _version.Value = _version.Peek() + 1;
    }

    protected override Node Build()
    {
        _ = _version.Value;
        var openPicker = _openPickerMessageId.Value;
        var tokens = ArcThemeManager.Tokens;
        _ = _labelsOverride is null ? ChatThreadLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var labels = EffectiveLabels;
        var culture = Culture ?? CultureInfo.InvariantCulture;
        var tz = TimeZone ?? TimeZoneInfo.Local;
        var participants = BuildParticipantMap();
        var messages = EffectiveMessages;
        var readByByMsg = BuildReadByMap(participants);
        var lastOwnIndex = FindLastOwnIndex(messages);

        var rowNodes = new NodeList(messages.Count + 4);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.Now, tz).DateTime);
        var ownBubbleStyle = MarkdownArcStyle.FromTokens(
            tokens, fontSize: 13.5, lineHeight: 19.6, blockSpacing: 8, foregroundOverride: tokens.AccentForeground);
        var otherBubbleStyle = MarkdownArcStyle.FromTokens(
            tokens, fontSize: 13.5, lineHeight: 19.6, blockSpacing: 8, foregroundOverride: tokens.Foreground);
        DateOnly? prevDay = null;
        ChatMessage? prevMsg = null;

        for (var i = 0; i < messages.Count; i++)
        {
            var msg = messages[i];
            var localTime = TimeZoneInfo.ConvertTime(msg.CreatedAt, tz);
            var day = DateOnly.FromDateTime(localTime.DateTime);

            if (prevDay != day)
            {
                rowNodes.Add(BuildDaySeparator(day, today, culture, labels));
                prevDay = day;
                prevMsg = null;
            }

            var isOwn = !string.IsNullOrEmpty(CurrentUserId) && string.Equals(msg.AuthorId, CurrentUserId, StringComparison.Ordinal);
            var groupedWithPrev = prevMsg is not null
                && string.Equals(prevMsg.AuthorId, msg.AuthorId, StringComparison.Ordinal)
                && (msg.CreatedAt - prevMsg.CreatedAt) <= GroupWindow;

            var nextSameGroup = i + 1 < messages.Count
                && string.Equals(messages[i + 1].AuthorId, msg.AuthorId, StringComparison.Ordinal)
                && TimeZoneInfo.ConvertTime(messages[i + 1].CreatedAt, tz).Date == localTime.Date
                && (messages[i + 1].CreatedAt - msg.CreatedAt) <= GroupWindow;

            participants.TryGetValue(msg.AuthorId, out var author);
            readByByMsg.TryGetValue(msg.Id, out var readers);

            rowNodes.Add(BuildMessageRow(
                msg,
                author,
                isOwn,
                isFirstInGroup: !groupedWithPrev,
                isLastInGroup: !nextSameGroup,
                isLastOwn: i == lastOwnIndex,
                localTime,
                culture,
                labels,
                readers,
                openPicker == msg.Id,
                isOwn ? ownBubbleStyle : otherBubbleStyle));

            prevMsg = msg;
        }

        // Typing indicator
        var typingNames = ResolveTypingNames(participants);
        if (typingNames.Count > 0)
        {
            rowNodes.Add(new Div
            {
                Key = "typing-indicator",
                Class = "flex items-center gap-2 px-3 py-1.5 text-xs text-muted",
                Children =
                [
                    new UIText("•••") { Class = "font-mono text-sm tracking-widest text-secondary" },
                    new UIText(labels.Typing(typingNames)) { Class = "text-xs text-muted" },
                ],
            });
        }

        var logDiv = new Div
        {
            ScrollController = _scrollController,
            Class = "flex-1 min-h-0 overflow-y-auto px-4 py-3 flex flex-col gap-1",
            Children = rowNodes,
        };
        logDiv.Attributes["role"] = "log";
        logDiv.Attributes["aria-label"] = Label;

        var containerChildren = new NodeList(3) { logDiv };

        if (!_isPinned)
        {
            var pillText = _unreadCount > 0 ? labels.NewMessages(_unreadCount) : labels.JumpToLatest;
            var pill = new UIButton
            {
                Class = "inline-flex items-center gap-1.5 rounded-pill border border-border bg-surface-raised px-3 py-1.5 text-xs font-medium text-foreground shadow-raised hover:bg-surface-muted cursor-pointer",
                OnClick = _ => ScrollToBottom(),
                Children =
                [
                    ArcParts.Glyph(ArcIcons.ChevronDown, "size-3.5 pointer-events-none"),
                    new UIText(pillText),
                ],
            };
            pill.Attributes["type"] = "button";
            containerChildren.Add(new Div
            {
                Key = "jump-pill",
                Class = "flex justify-center py-1",
                Children = [pill],
            });
        }

        if (IsComposerVisible)
        {
            containerChildren.Add(new Div
            {
                Key = "composer-wrap",
                Class = "shrink-0 border-t border-border px-3 py-2.5",
                Children =
                [
                    new ChatComposer
                    {
                        Placeholder = Placeholder,
                        IsAttachmentEnabled = IsAttachmentEnabled,
                        AcceptedFileTypes = AcceptedFileTypes,
                        Labels = labels,
                        OnReady = c => _composer = c,
                        OnSent = HandleComposerSent,
                    },
                ],
            });
        }

        var root = new Div
        {
            Class = ArcParts.Cn("flex flex-col h-full w-full min-h-0 bg-background text-foreground", Class),
            Style = InlineStyle,
            Children = containerChildren,
        };
        root.Attributes["data-slot"] = "arc-chat-thread";
        root.Attributes["data-pinned"] = _isPinned ? "true" : "false";
        return root;
    }

    private Node BuildDaySeparator(DateOnly day, DateOnly today, CultureInfo culture, ChatThreadLabels labels)
    {
        string text;
        if (day == today) text = labels.Today;
        else if (day == today.AddDays(-1)) text = labels.Yesterday;
        else text = day.ToString("MMM d, yyyy", culture);

        return new Div
        {
            Key = $"day-{day:yyyy-MM-dd}",
            Class = "my-3 flex items-center gap-3",
            Children =
            [
                new Div { Class = "h-px flex-1 bg-border" },
                new UIText(text) { Class = "text-[11px] font-medium text-muted" },
                new Div { Class = "h-px flex-1 bg-border" },
            ],
        };
    }

    private Node BuildMessageRow(
        ChatMessage msg,
        ChatParticipant? author,
        bool isOwn,
        bool isFirstInGroup,
        bool isLastInGroup,
        bool isLastOwn,
        DateTimeOffset localTime,
        CultureInfo culture,
        ChatThreadLabels labels,
        List<ChatParticipant>? readers,
        bool pickerOpen,
        MarkdownStyle bubbleStyle)
    {
        var stackChildren = new NodeList(5);
        var authorName = author?.Name ?? (string.IsNullOrEmpty(msg.AuthorId) ? labels.UnknownAuthor : msg.AuthorId);

        if (!isOwn && isFirstInGroup)
        {
            stackChildren.Add(new UIText(authorName)
            {
                Class = "mb-0.5 ml-1 text-[11px] font-medium text-secondary",
            });
        }

        // Message body bubble
        var bubbleChildren = new NodeList(2);
        var format = msg.Format ?? MessageFormat;
        if (msg.HasText || _activeStreams.ContainsKey(msg.Id))
        {
            if (format == ChatMessageFormat.Markdown)
            {
                _activeStreams.TryGetValue(msg.Id, out var activeStream);
                bubbleChildren.Add(new Markdown
                {
                    Key = $"md-{msg.Id}",
                    Stream = activeStream,
                    Text = activeStream is null ? msg.Text : null,
                    Services = EffectiveMarkdownServices,
                    StyleOverride = bubbleStyle,
                    FontSize = 13.5,
                    LineHeight = 19.6,
                    BlockSpacing = 8,
                });
            }
            else
            {
                bubbleChildren.Add(new UIText(msg.Text ?? string.Empty)
                {
                    Class = "text-[13.5px] leading-[19.6px] whitespace-pre-wrap break-words",
                });
            }
        }

        if (msg.Attachments is { Count: > 0 } attachments)
        {
            var attNodes = new NodeList(attachments.Count);
            foreach (var att in attachments)
            {
                var capturedAtt = att;
                var sizeLabel = att.Size is { } b ? $" · {ChatComposer.FormatBytes(b)}" : "";
                var attBtn = new UIButton
                {
                    Class = "inline-flex items-center gap-1.5 rounded-control border border-border/60 bg-background/15 px-2.5 py-1.5 text-xs hover:bg-background/25 cursor-pointer text-left",
                    OnClick = _ => HandleAttachmentClick(msg, capturedAtt),
                    Children =
                    [
                        new UIText(att.ShowsAsImage ? "🖼" : "📄") { Class = "text-xs" },
                        new UIText(att.Name + sizeLabel) { Class = "truncate max-w-[220px]" },
                    ],
                };
                attBtn.Attributes["type"] = "button";
                attNodes.Add(attBtn);
            }
            bubbleChildren.Add(new Div { Class = "mt-1.5 flex flex-wrap gap-1.5", Children = attNodes });
        }

        var isFailed = isOwn && msg.Status == ChatMessageStatus.Failed;
        var bubbleClass = isOwn
            ? ArcParts.Cn("rounded-panel bg-accent px-3.5 py-2 text-accent-foreground", isFailed ? "opacity-60" : null)
            : "rounded-panel border border-border bg-surface px-3.5 py-2 text-foreground";

        var bubbleDiv = new Div { Class = bubbleClass, Children = bubbleChildren };
        var bubbleRow = new NodeList(2);

        // Add-reaction button
        UIButton? reactBtn = null;
        if (Reactions.Count > 0)
        {
            reactBtn = new UIButton
            {
                Class = "inline-flex size-6 shrink-0 items-center justify-center rounded-pill text-xs text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => _openPickerMessageId.Value = pickerOpen ? null : msg.Id,
                Children = [new UIText("☺")],
            };
            reactBtn.Attributes["type"] = "button";
            reactBtn.Attributes["aria-label"] = labels.AddReaction;
        }
        if (isOwn && reactBtn is not null) bubbleRow.Add(reactBtn);
        bubbleRow.Add(bubbleDiv);
        if (!isOwn && reactBtn is not null) bubbleRow.Add(reactBtn);

        stackChildren.Add(new Div
        {
            Class = ArcParts.Cn("flex items-center gap-1.5", isOwn ? "justify-end" : "justify-start"),
            Children = bubbleRow,
        });

        // Emoji picker strip when open
        if (pickerOpen && Reactions.Count > 0)
        {
            var pickerBtns = new NodeList(Reactions.Count);
            foreach (var emoji in Reactions)
            {
                var capturedEmoji = emoji;
                var btn = new UIButton
                {
                    Class = "inline-flex size-7 items-center justify-center rounded-pill text-sm hover:bg-surface-muted cursor-pointer",
                    OnClick = _ => HandleToggleReaction(msg, capturedEmoji),
                    Children = [new UIText(emoji)],
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["aria-label"] = labels.ReactWith(emoji);
                pickerBtns.Add(btn);
            }
            stackChildren.Add(new Div
            {
                Class = "mt-1 inline-flex items-center gap-0.5 rounded-pill border border-border bg-surface-raised px-1.5 py-0.5 shadow-raised",
                Children = pickerBtns,
            });
        }

        // Existing reaction chips
        if (msg.Reactions is { Count: > 0 } reactions)
        {
            var chips = new NodeList(reactions.Count);
            foreach (var r in reactions)
            {
                var capturedEmoji = r.Emoji;
                var chip = new UIButton
                {
                    Class = ArcParts.Cn(
                        "inline-flex items-center gap-1 rounded-pill border px-2 py-0.5 text-[11px] cursor-pointer transition-colors",
                        r.Mine
                            ? "border-accent bg-accent-subtle text-accent-strong font-medium"
                            : "border-border bg-surface text-secondary hover:bg-surface-muted"),
                    OnClick = _ => HandleToggleReaction(msg, capturedEmoji),
                    Children = [new UIText($"{r.Emoji} {r.Count}")],
                };
                chip.Attributes["type"] = "button";
                chip.Attributes["aria-label"] = labels.ReactionCount(r.Emoji, r.Count, r.Mine);
                chips.Add(chip);
            }
            stackChildren.Add(new Div { Class = "mt-1 flex flex-wrap gap-1", Children = chips });
        }

        // Footer meta (timestamp, status/retry, read receipts)
        if (isLastInGroup || isFailed || (readers is { Count: > 0 }))
        {
            var metaChildren = new NodeList(4);
            metaChildren.Add(new UIText(localTime.ToString("t", culture)) { Class = "text-[11px] text-muted" });

            if (isOwn && isLastOwn)
            {
                var status = msg.Status ?? (readers is { Count: > 0 } ? ChatMessageStatus.Read : ChatMessageStatus.Sent);
                var statusText = status switch
                {
                    ChatMessageStatus.Sending => labels.Sending,
                    ChatMessageStatus.Delivered => labels.Delivered,
                    ChatMessageStatus.Read => labels.Read,
                    ChatMessageStatus.Failed => labels.Failed,
                    _ => labels.Sent,
                };
                metaChildren.Add(new UIText(statusText)
                {
                    Class = status == ChatMessageStatus.Failed ? "text-[11px] font-medium text-danger" : "text-[11px] text-muted",
                });
                if (status == ChatMessageStatus.Failed && HasRetryHandler)
                {
                    var retryBtn = new UIButton
                    {
                        Class = "text-[11px] font-medium text-accent-strong hover:underline cursor-pointer",
                        OnClick = _ => HandleRetry(msg),
                        Children = [new UIText(labels.Retry)],
                    };
                    retryBtn.Attributes["type"] = "button";
                    metaChildren.Add(retryBtn);
                }
            }

            if (readers is { Count: > 0 })
            {
                var names = readers.Select(p => p.Name).ToArray();
                var receipt = new UIText($"✓ {string.Join(", ", names.Select(InitialsOf))}")
                {
                    Class = "text-[11px] text-muted",
                };
                receipt.Attributes["aria-label"] = labels.ReadBy(names);
                metaChildren.Add(receipt);
            }

            stackChildren.Add(new Div
            {
                Class = ArcParts.Cn("mt-0.5 flex items-center gap-2 px-1", isOwn ? "justify-end" : "justify-start"),
                Children = metaChildren,
            });
        }

        var rowItems = new NodeList(2);
        if (!isOwn)
        {
            rowItems.Add(isLastInGroup
                ? new Div
                {
                    Class = "flex size-7 shrink-0 items-center justify-center rounded-pill bg-surface-muted border border-border text-[11px] font-semibold text-secondary self-end",
                    Children = [new UIText(InitialsOf(authorName))],
                }
                : new Div { Class = "size-7 shrink-0" });
        }

        rowItems.Add(new Div
        {
            Class = ArcParts.Cn("flex flex-col max-w-[78%] min-w-0", isOwn ? "items-end" : "items-start"),
            Children = stackChildren,
        });

        return new Div
        {
            Key = msg.Id,
            Class = ArcParts.Cn(
                "flex gap-2 w-full",
                isOwn ? "justify-end" : "justify-start",
                isFirstInGroup ? "mt-2" : "mt-0.5"),
            Children = rowItems,
        };
    }

    private Dictionary<string, ChatParticipant> BuildParticipantMap()
    {
        _participantMap.Clear();
        if (Participants is null) return _participantMap;
        foreach (var p in Participants)
        {
            if (!string.IsNullOrEmpty(p.Id)) _participantMap[p.Id] = p;
        }
        return _participantMap;
    }

    private Dictionary<string, List<ChatParticipant>> BuildReadByMap(Dictionary<string, ChatParticipant> participants)
    {
        _readByMap.Clear();
        if (ReadBy is null) return _readByMap;
        foreach (var (participantId, messageId) in ReadBy)
        {
            if (string.Equals(participantId, CurrentUserId, StringComparison.Ordinal)) continue;
            if (!_readByMap.TryGetValue(messageId, out var list))
            {
                list = [];
                _readByMap[messageId] = list;
            }
            list.Add(participants.TryGetValue(participantId, out var p) ? p : new ChatParticipant(participantId, participantId));
        }
        return _readByMap;
    }

    private List<string> ResolveTypingNames(Dictionary<string, ChatParticipant> participants)
    {
        var result = new List<string>();
        if (TypingParticipantIds is null) return result;
        foreach (var id in TypingParticipantIds)
        {
            if (string.Equals(id, CurrentUserId, StringComparison.Ordinal)) continue;
            result.Add(participants.TryGetValue(id, out var p) && !string.IsNullOrWhiteSpace(p.Name) ? p.Name : id);
        }
        return result;
    }

    private int FindLastOwnIndex(IReadOnlyList<ChatMessage> messages)
    {
        if (string.IsNullOrEmpty(CurrentUserId)) return -1;
        for (var i = messages.Count - 1; i >= 0; i--)
        {
            if (string.Equals(messages[i].AuthorId, CurrentUserId, StringComparison.Ordinal)) return i;
        }
        return -1;
    }

    private static string InitialsOf(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1) return parts[0].Length >= 2 ? parts[0][..2].ToUpperInvariant() : parts[0].ToUpperInvariant();
        return string.Concat(char.ToUpperInvariant(parts[0][0]), char.ToUpperInvariant(parts[^1][0]));
    }

    private sealed class ChatThreadLineBreakPlugin : IMarkdownPlugin
    {
        public string Name => "arc-chat-line-breaks";
        public void Configure(MarkdownPluginBuilder builder) =>
            builder.Profile.UseSoftlineBreakAsHardline();
    }
}
