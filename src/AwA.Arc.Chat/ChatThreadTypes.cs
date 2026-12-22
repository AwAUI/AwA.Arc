using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using AwAUI.Localization;
using AwAUI.Platform;

namespace AwA.Arc;

public enum ChatMessageStatus
{
    Sending,
    Sent,
    Delivered,
    Read,
    Failed
}

public enum ChatAttachmentKind
{
    Image,
    File
}

public enum ChatMessageFormat
{
    PlainText,
    Markdown
}

/// <summary>A participant in a <see cref="ChatThread"/>.</summary>
public sealed class ChatParticipant : INotifyPropertyChanged
{
    private string _id = string.Empty;
    private string _name = string.Empty;
    private string? _avatar;

    public ChatParticipant() { }

    public ChatParticipant(string id, string name, string? avatar = null)
    {
        _id = id;
        _name = name;
        _avatar = avatar;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Id { get => _id; set => Set(ref _id, value); }
    public string Name { get => _name; set => Set(ref _name, value); }
    public string? Avatar { get => _avatar; set => Set(ref _avatar, value); }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

/// <summary>An image or file attachment on a <see cref="ChatMessage"/>.</summary>
public sealed class ChatAttachment
{
    public ChatAttachment() { }

    public ChatAttachment(string id, string name, ChatAttachmentKind kind, string? url = null)
    {
        Id = id;
        Name = name;
        Kind = kind;
        Url = url;
    }

    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public ChatAttachmentKind Kind { get; set; }
    public string? Url { get; set; }
    public StorageFile? File { get; set; }
    public long? Size { get; set; }
    public double? Width { get; set; }
    public double? Height { get; set; }
    public string? Alt { get; set; }

    internal bool ShowsAsImage => Kind == ChatAttachmentKind.Image && (File is not null || !string.IsNullOrWhiteSpace(Url));
}

public sealed record ChatReaction(string Emoji, int Count, bool Mine = false);

/// <summary>
/// A message in a <see cref="ChatThread"/>. Supports zero-allocation incremental streaming via
/// <see cref="ChatThread.AppendToMessage"/> / <see cref="ChatThread.CompleteMessage"/> and live updates via
/// <see cref="INotifyPropertyChanged"/>.
/// </summary>
public class ChatMessage : INotifyPropertyChanged
{
    private static readonly PropertyChangedEventArgs s_textChanged = new(nameof(Text));

    private string _id = string.Empty;
    private string _authorId = string.Empty;
    private string? _text;
    private StringBuilder? _streamBuffer;
    private DateTimeOffset _createdAt;
    private IReadOnlyList<ChatAttachment>? _attachments;
    private IReadOnlyList<ChatReaction>? _reactions;
    private ChatMessageStatus? _status;
    private ChatMessageFormat? _format;

    public ChatMessage() { }

    public ChatMessage(string id, string authorId, string? text, DateTimeOffset createdAt)
    {
        _id = id;
        _authorId = authorId;
        _text = text;
        _createdAt = createdAt;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Id { get => _id; set => Set(ref _id, value); }
    public string AuthorId { get => _authorId; set => Set(ref _authorId, value); }

    public string? Text
    {
        get => _streamBuffer is not null ? (_text ??= _streamBuffer.ToString()) : _text;
        set
        {
            if (_streamBuffer is not null)
            {
                var current = _text ?? _streamBuffer.ToString();
                _streamBuffer = null;
                if (EqualityComparer<string?>.Default.Equals(current, value))
                {
                    _text = current;
                    return;
                }
                _text = value;
                PropertyChanged?.Invoke(this, s_textChanged);
                return;
            }
            Set(ref _text, value);
        }
    }

    internal bool HasText => _streamBuffer is { Length: > 0 } || !string.IsNullOrEmpty(_text);
    internal bool IsStreamBufferActive => _streamBuffer is not null;

    internal void AppendStreamed(string chunk)
    {
        if (string.IsNullOrEmpty(chunk)) return;
        if (_streamBuffer is null)
        {
            var initial = _text ?? string.Empty;
            _streamBuffer = new StringBuilder(initial, Math.Max(256, (initial.Length + chunk.Length) * 2));
        }
        _streamBuffer.Append(chunk);
        _text = null;
        PropertyChanged?.Invoke(this, s_textChanged);
    }

    internal string? SealStreamed()
    {
        if (_streamBuffer is not null)
        {
            _text ??= _streamBuffer.ToString();
            _streamBuffer = null;
        }
        return _text;
    }

    public DateTimeOffset CreatedAt { get => _createdAt; set => Set(ref _createdAt, value); }
    public IReadOnlyList<ChatAttachment>? Attachments { get => _attachments; set => Set(ref _attachments, value); }
    public IReadOnlyList<ChatReaction>? Reactions { get => _reactions; set => Set(ref _reactions, value); }
    public ChatMessageStatus? Status { get => _status; set => Set(ref _status, value); }
    public ChatMessageFormat? Format { get => _format; set => Set(ref _format, value); }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

public sealed class ChatDraft(string text, IReadOnlyList<StorageFile> files, IReadOnlyList<ChatAttachment> attachments)
{
    public string Text { get; } = text;
    public IReadOnlyList<StorageFile> Files { get; } = files;
    public IReadOnlyList<ChatAttachment> Attachments { get; } = attachments;
}

public sealed class ChatSendEventArgs(ChatDraft draft) : EventArgs
{
    public ChatDraft Draft { get; } = draft;
    public bool Handled { get; set; }
}

public sealed class ChatReactionToggledEventArgs(ChatMessage message, string emoji) : EventArgs
{
    public ChatMessage Message { get; } = message;
    public string Emoji { get; } = emoji;
    public bool Handled { get; set; }
}

public sealed class ChatRetryEventArgs(ChatMessage message) : EventArgs
{
    public ChatMessage Message { get; } = message;
    public bool Handled { get; set; }
}

public sealed class ChatAttachmentEventArgs(ChatMessage message, ChatAttachment attachment) : EventArgs
{
    public ChatMessage Message { get; } = message;
    public ChatAttachment Attachment { get; } = attachment;
    public bool Handled { get; set; }
}

public class ChatComposerLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static ChatComposerLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return CreateLocalized(localization);
    }

    internal static ChatComposerLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static ChatComposerLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new ChatComposerLabels();
        return new ChatComposerLabels
        {
            Send = ArcLocalization.Text(localization, "arc.ChatComposer.Send", d.Send),
            Attach = ArcLocalization.Text(localization, "arc.ChatComposer.Attach", d.Attach),
            Attachments = ArcLocalization.Text(localization, "arc.ChatComposer.Attachments", d.Attachments),
            RemoveFile = name => ArcLocalization.Text(localization, "arc.ChatComposer.RemoveFile", "Remove {0}", name),
        };
    }

    public string Send { get; set; } = "Send";
    public string Attach { get; set; } = "Attach files";
    public string Attachments { get; set; } = "Attachments";
    public Func<string, string> RemoveFile { get; set; } = static name => $"Remove {name}";
}

public sealed class ChatThreadLabels : ChatComposerLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static new ChatThreadLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return CreateLocalized(localization);
    }

    internal static new ChatThreadLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static ChatThreadLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new ChatThreadLabels();
        return new ChatThreadLabels
        {
            Send = ArcLocalization.Text(localization, "arc.ChatComposer.Send", d.Send),
            Attach = ArcLocalization.Text(localization, "arc.ChatComposer.Attach", d.Attach),
            Attachments = ArcLocalization.Text(localization, "arc.ChatComposer.Attachments", d.Attachments),
            RemoveFile = name => ArcLocalization.Text(localization, "arc.ChatComposer.RemoveFile", "Remove {0}", name),
            Sending = ArcLocalization.Text(localization, "arc.ChatThread.Sending", d.Sending),
            Sent = ArcLocalization.Text(localization, "arc.ChatThread.Sent", d.Sent),
            Delivered = ArcLocalization.Text(localization, "arc.ChatThread.Delivered", d.Delivered),
            Read = ArcLocalization.Text(localization, "arc.ChatThread.Read", d.Read),
            Failed = ArcLocalization.Text(localization, "arc.ChatThread.Failed", d.Failed),
            Retry = ArcLocalization.Text(localization, "arc.ChatThread.Retry", d.Retry),
            ReadBy = names => ArcLocalization.Text(
                localization, "arc.ChatThread.ReadBy", "Read by {0}", string.Join(", ", names)),
            Today = ArcLocalization.Text(localization, "arc.ChatThread.Today", d.Today),
            Yesterday = ArcLocalization.Text(localization, "arc.ChatThread.Yesterday", d.Yesterday),
            Typing = names => names.Count switch
            {
                1 => ArcLocalization.Text(localization, "arc.ChatThread.TypingOne", "{0} is typing", FirstName(names[0])),
                2 => ArcLocalization.Text(localization, "arc.ChatThread.TypingTwo", "{0} and {1} are typing",
                    FirstName(names[0]), FirstName(names[1])),
                _ => ArcLocalization.Text(localization, "arc.ChatThread.TypingMany", "Several people are typing"),
            },
            NewMessages = count => count == 1
                ? ArcLocalization.Text(localization, "arc.ChatThread.NewMessageOne", "1 new message")
                : ArcLocalization.Text(localization, "arc.ChatThread.NewMessages", "{0} new messages", count),
            JumpToLatest = ArcLocalization.Text(localization, "arc.ChatThread.JumpToLatest", d.JumpToLatest),
            UnknownAuthor = ArcLocalization.Text(localization, "arc.ChatThread.UnknownAuthor", d.UnknownAuthor),
            AddReaction = ArcLocalization.Text(localization, "arc.ChatThread.AddReaction", d.AddReaction),
            Reactions = ArcLocalization.Text(localization, "arc.ChatThread.Reactions", d.Reactions),
            ReactWith = emoji => ArcLocalization.Text(localization, "arc.ChatThread.ReactWith", "React with {0}", emoji),
            ReactionCount = (emoji, count, includesYou) => includesYou
                ? ArcLocalization.Text(localization, "arc.ChatThread.ReactionCountIncludingYou", "{0} {1}, including you", emoji, count)
                : ArcLocalization.Text(localization, "arc.ChatThread.ReactionCount", "{0} {1}", emoji, count),
        };
    }

    public string Sending { get; set; } = "Sending";
    public string Sent { get; set; } = "Sent";
    public string Delivered { get; set; } = "Delivered";
    public string Read { get; set; } = "Read";
    public string Failed { get; set; } = "Not delivered";
    public string Retry { get; set; } = "Retry";
    public Func<IReadOnlyList<string>, string> ReadBy { get; set; } = static names => $"Read by {string.Join(", ", names)}";
    public string Today { get; set; } = "Today";
    public string Yesterday { get; set; } = "Yesterday";
    public Func<IReadOnlyList<string>, string> Typing { get; set; } = static names => names.Count switch
    {
        1 => $"{FirstName(names[0])} is typing",
        2 => $"{FirstName(names[0])} and {FirstName(names[1])} are typing",
        _ => "Several people are typing"
    };
    public Func<int, string> NewMessages { get; set; } = static count => $"{count} new {(count == 1 ? "message" : "messages")}";
    public string JumpToLatest { get; set; } = "Jump to latest";
    public string UnknownAuthor { get; set; } = "Unknown";
    public string AddReaction { get; set; } = "Add reaction";
    public string Reactions { get; set; } = "Reactions";
    public Func<string, string> ReactWith { get; set; } = static emoji => $"React with {emoji}";
    public Func<string, int, bool, string> ReactionCount { get; set; } =
        static (emoji, count, includesYou) => $"{emoji} {count}{(includesYou ? ", including you" : string.Empty)}";

    private static string FirstName(string name)
    {
        var space = name.IndexOf(' ');
        return space < 0 ? name : name[..space];
    }
}
