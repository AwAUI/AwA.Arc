using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;

namespace AwA.Arc.Special;

/// <summary>
/// Invented sample content for <see cref="StretchRefresh"/> (1:1 port of official TKCode.Arc StretchRefreshSamples):
/// seven entries from newest to oldest and three batches of new entries for the first three refreshes (3, 1 and 2; then none),
/// covering avatar rows, quote rows, status glyph rows, and 4:3 photo rows.
/// </summary>
public static class StretchRefreshSamples
{
    /// <summary>The sample feed's heading.</summary>
    public const string Title = "Northbeam activity";

    /// <summary>The subtitle before the first refresh.</summary>
    public const string InitialSubtitle = "Updated 12 min ago";

    /// <summary>The subtitle after a refresh.</summary>
    public const string RefreshedSubtitle = "Updated just now";

    /// <summary>The refresh button's accessible name in the samples.</summary>
    public const string RefreshLabel = "Refresh activity";

    /// <summary>The result when a refresh brings nothing new.</summary>
    public const string CaughtUp = "You’re all caught up";

    /// <summary>The seven entries the feed starts with, newest first (new instances on every call).</summary>
    public static IReadOnlyList<StretchRefreshActivity> CreateInitial() =>
    [
        new()
        {
            Id = "a1",
            Actor = "Priya Okafor",
            Action = "merged",
            Target = "Fix duplicate invoice emails",
            Meta = "Billing · 12 min ago",
            Tone = StretchRefreshActivityTone.Person,
            AvatarSeed = 1,
        },
        new()
        {
            Id = "a2",
            Actor = "Build 1307",
            Action = "passed on",
            Target = "preview",
            Meta = "Deploys · 25 min ago",
            Tone = StretchRefreshActivityTone.Success,
        },
        new()
        {
            Id = "a3",
            Actor = "Tomas Lindqvist",
            Action = "commented on",
            Target = "Onboarding v2",
            Quote = "Could the import step ship first? Teams keep asking.",
            Meta = "Planning · 41 min ago",
            Tone = StretchRefreshActivityTone.Person,
            AvatarSeed = 2,
        },
        new()
        {
            Id = "a4",
            Actor = "Pinecrest Labs",
            Action = "paid invoice",
            Target = "INV-3318",
            Meta = "$2,375.00 · 1 hr ago",
            Tone = StretchRefreshActivityTone.Neutral,
        },
        new()
        {
            Id = "a5",
            Actor = "Ada Moreau",
            Action = "added a photo to",
            Target = "Autumn moodboard",
            Meta = "Brand · 2 hr ago",
            Tone = StretchRefreshActivityTone.Person,
            AvatarSeed = 3,
            PhotoSeed = 4,
        },
        new()
        {
            Id = "a6",
            Actor = "Kenji Watanabe",
            Action = "closed",
            Target = "Tooltip flickers on scroll",
            Meta = "Web app · 3 hr ago",
            Tone = StretchRefreshActivityTone.Person,
            AvatarSeed = 4,
        },
        new()
        {
            Id = "a7",
            Actor = "Lena Fischer",
            Action = "published",
            Target = "October changelog",
            Meta = "Docs · Yesterday",
            Tone = StretchRefreshActivityTone.Person,
            AvatarSeed = 14,
        },
    ];

    /// <summary>The new entries of the first three refreshes (3, 1 and 2), newest first within each batch; unread.</summary>
    public static IReadOnlyList<IReadOnlyList<StretchRefreshActivity>> CreateBatches() =>
    [
        [
            new()
            {
                Id = "n1",
                Actor = "Kenji Watanabe",
                Action = "replied on",
                Target = "Fix duplicate invoice emails",
                Quote = "Merging after standup.",
                Meta = "Billing · Just now",
                Tone = StretchRefreshActivityTone.Person,
                AvatarSeed = 4,
                IsUnread = true,
            },
            new()
            {
                Id = "n2",
                Actor = "Build 1308",
                Action = "failed on",
                Target = "main",
                Meta = "3 billing tests · Just now",
                Tone = StretchRefreshActivityTone.Danger,
                IsUnread = true,
            },
            new()
            {
                Id = "n3",
                Actor = "Lena Fischer",
                Action = "requested your review on",
                Target = "Saved views",
                Meta = "Web app · Just now",
                Tone = StretchRefreshActivityTone.Person,
                AvatarSeed = 14,
                IsUnread = true,
            },
        ],
        [
            new()
            {
                Id = "n4",
                Actor = "Ada Moreau",
                Action = "added a photo to",
                Target = "Lisbon retreat",
                Meta = "Events · Just now",
                Tone = StretchRefreshActivityTone.Person,
                AvatarSeed = 3,
                PhotoSeed = 9,
                IsUnread = true,
            },
        ],
        [
            new()
            {
                Id = "n5",
                Actor = "Harbor & Finch",
                Action = "paid invoice",
                Target = "INV-3324",
                Meta = "$980.00 · Just now",
                Tone = StretchRefreshActivityTone.Neutral,
                IsUnread = true,
            },
            new()
            {
                Id = "n6",
                Actor = "Tomas Lindqvist",
                Action = "assigned you",
                Target = "Error page copy",
                Meta = "Planning · Just now",
                Tone = StretchRefreshActivityTone.Person,
                AvatarSeed = 2,
                IsUnread = true,
            },
        ],
    ];

    /// <summary>The result line for <paramref name="count"/> new entries: "3 new updates", "1 new update", or <see cref="CaughtUp"/>.</summary>
    public static string FormatResult(int count) => count switch
    {
        <= 0 => CaughtUp,
        1 => "1 new update",
        _ => $"{count} new updates",
    };
}

/// <summary>
/// The simulated backend of the <see cref="StretchRefresh"/> samples (1:1 port of official StretchRefreshSampleFeed):
/// every refresh takes <see cref="Latency"/> (1150 ms), marks existing entries as read, prepends the next batch
/// (3, 1, 2, then nothing), updates <see cref="Subtitle"/>, and returns the formatted result string.
/// </summary>
public sealed class StretchRefreshSampleFeed : INotifyPropertyChanged
{
    private readonly TimeProvider _time;
    private IReadOnlyList<IReadOnlyList<StretchRefreshActivity>> _batches;
    private int _next;
    private string _subtitle = StretchRefreshSamples.InitialSubtitle;
    private bool _isChanged;

    public StretchRefreshSampleFeed(TimeProvider? timeProvider = null)
    {
        _time = timeProvider ?? TimeProvider.System;
        _batches = StretchRefreshSamples.CreateBatches();
        Items = new ObservableCollection<StretchRefreshActivity>(StretchRefreshSamples.CreateInitial());
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Raised whenever items, subtitle, or changed status update.</summary>
    public event EventHandler? Changed;

    /// <summary>The entries, newest first.</summary>
    public ObservableCollection<StretchRefreshActivity> Items { get; }

    /// <summary>"Updated 12 min ago" until the first refresh, then "Updated just now".</summary>
    public string Subtitle
    {
        get => _subtitle;
        private set
        {
            if (_subtitle != value)
            {
                _subtitle = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Subtitle)));
            }
        }
    }

    /// <summary>True once a refresh has changed the feed (the preview's Reset button is enabled then).</summary>
    public bool IsChanged
    {
        get => _isChanged;
        private set
        {
            if (_isChanged != value)
            {
                _isChanged = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsChanged)));
            }
        }
    }

    /// <summary>How long a simulated refresh takes (1150 ms, as measured on the reference preview).</summary>
    public TimeSpan Latency { get; set; } = TimeSpan.FromMilliseconds(1150);

    /// <summary>How many refreshes have completed.</summary>
    public int RefreshCount => _next;

    /// <summary>The simulated refresh; returns the result line ("3 new updates", "1 new update", "You’re all caught up").</summary>
    public async Task<string?> RefreshAsync(CancellationToken cancellationToken)
    {
        if (Latency > TimeSpan.Zero)
        {
            await Task.Delay(Latency, _time, cancellationToken);
        }
        return ApplyNextBatch();
    }

    /// <summary>Applies the next batch synchronously (used by synchronous clock-driven refreshes and tests).</summary>
    public string ApplyNextBatch()
    {
        var batch = _next < _batches.Count ? _batches[_next] : Array.Empty<StretchRefreshActivity>();
        _next++;
        for (int i = 0; i < Items.Count; i++)
        {
            if (Items[i].IsUnread)
            {
                Items[i] = Items[i] with { IsUnread = false };
            }
        }
        for (int i = batch.Count - 1; i >= 0; i--)
        {
            Items.Insert(0, batch[i]);
        }
        Subtitle = StretchRefreshSamples.RefreshedSubtitle;
        IsChanged = true;
        Changed?.Invoke(this, EventArgs.Empty);
        return StretchRefreshSamples.FormatResult(batch.Count);
    }

    /// <summary>Back to the seven initial entries and the first subtitle.</summary>
    public void Reset()
    {
        _batches = StretchRefreshSamples.CreateBatches();
        _next = 0;
        Items.Clear();
        foreach (var item in StretchRefreshSamples.CreateInitial())
        {
            Items.Add(item);
        }
        Subtitle = StretchRefreshSamples.InitialSubtitle;
        IsChanged = false;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
