using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

namespace AwA.Arc;

/// <summary>Segment of a comment body: either plain text or a highlighted @mention.</summary>
public readonly record struct CommentBodySegment(string Text, bool IsMention);

/// <summary>
/// Immutable structural-sharing tree helpers for <see cref="CommentThread"/>
/// (1:1 with AtomUI.Arc's <c>CommentThreadTree</c>, plus sorting, relative timestamps, legacy bridging,
/// and zero-regex @mention parsing).
/// </summary>
public static class CommentThreadTree
{
    private static int s_serial;

    /// <summary>
    /// Replaces the comment <paramref name="id"/> with <paramref name="map"/>'s result (null removes it).
    /// Unchanged subtrees keep their exact object references for structural sharing.
    /// </summary>
    public static IReadOnlyList<ThreadComment> Map(
        IReadOnlyList<ThreadComment> list,
        string id,
        Func<ThreadComment, ThreadComment?> map)
    {
        bool changed = false;
        var next = new List<ThreadComment>(list.Count);
        for (int i = 0; i < list.Count; i++)
        {
            var comment = list[i];
            if (string.Equals(comment.Id, id, StringComparison.Ordinal))
            {
                changed = true;
                if (map(comment) is { } mapped)
                {
                    next.Add(mapped);
                }
                continue;
            }

            if (comment.Replies.Count > 0)
            {
                var nextReplies = Map(comment.Replies, id, map);
                if (!ReferenceEquals(nextReplies, comment.Replies))
                {
                    changed = true;
                    next.Add(comment with { Replies = nextReplies });
                    continue;
                }
            }

            next.Add(comment);
        }

        return changed ? next : list;
    }

    /// <summary>Counts non-deleted comments across the tree, replies included.</summary>
    public static int Count(IReadOnlyList<ThreadComment> list)
    {
        int count = 0;
        for (int i = 0; i < list.Count; i++)
        {
            var comment = list[i];
            if (!comment.IsDeleted)
            {
                count++;
            }
            if (comment.Replies.Count > 0)
            {
                count += Count(comment.Replies);
            }
        }
        return count;
    }

    /// <summary>Counts total reaction votes on a single comment.</summary>
    public static int CountReactions(ThreadComment comment)
    {
        int total = 0;
        var reactions = comment.Reactions;
        for (int i = 0; i < reactions.Count; i++)
        {
            total += reactions[i].UserIds.Count;
        }
        return total;
    }

    /// <summary>Returns unique authors of non-deleted comments in depth-first appearance order.</summary>
    public static List<CommentAuthor> Authors(IReadOnlyList<ThreadComment> list, CommentAuthor? first = null)
    {
        var order = new List<string>();
        var map = new Dictionary<string, CommentAuthor>(StringComparer.Ordinal);
        if (first is not null && !string.IsNullOrEmpty(first.Id))
        {
            order.Add(first.Id);
            map[first.Id] = first;
        }

        CollectAuthors(list, order, map);
        var result = new List<CommentAuthor>(order.Count);
        for (int i = 0; i < order.Count; i++)
        {
            result.Add(map[order[i]]);
        }
        return result;
    }

    private static void CollectAuthors(
        IReadOnlyList<ThreadComment> list,
        List<string> order,
        Dictionary<string, CommentAuthor> map)
    {
        for (int i = 0; i < list.Count; i++)
        {
            var comment = list[i];
            if (!comment.IsDeleted && !string.IsNullOrEmpty(comment.Author.Id))
            {
                if (!map.ContainsKey(comment.Author.Id))
                {
                    order.Add(comment.Author.Id);
                }
                map[comment.Author.Id] = comment.Author;
            }
            if (comment.Replies.Count > 0)
            {
                CollectAuthors(comment.Replies, order, map);
            }
        }
    }

    /// <summary>Returns comment ids from root to <paramref name="id"/>, or null when not found.</summary>
    public static List<string>? PathTo(IReadOnlyList<ThreadComment> list, string id)
    {
        for (int i = 0; i < list.Count; i++)
        {
            var comment = list[i];
            if (string.Equals(comment.Id, id, StringComparison.Ordinal))
            {
                return [id];
            }
            if (comment.Replies.Count > 0 && PathTo(comment.Replies, id) is { } found)
            {
                found.Insert(0, comment.Id);
                return found;
            }
        }
        return null;
    }

    /// <summary>Finds the comment with <paramref name="id"/> anywhere in the tree, or null.</summary>
    public static ThreadComment? Find(IReadOnlyList<ThreadComment> list, string id)
    {
        for (int i = 0; i < list.Count; i++)
        {
            var comment = list[i];
            if (string.Equals(comment.Id, id, StringComparison.Ordinal))
            {
                return comment;
            }
            if (comment.Replies.Count > 0 && Find(comment.Replies, id) is { } found)
            {
                return found;
            }
        }
        return null;
    }

    /// <summary>Sorts top-level comments according to <paramref name="sort"/>.</summary>
    public static IReadOnlyList<ThreadComment> Sort(IReadOnlyList<ThreadComment> list, CommentThreadSort sort)
    {
        if (list.Count <= 1 || sort == CommentThreadSort.Oldest)
        {
            return list;
        }

        var copy = new List<ThreadComment>(list.Count);
        for (int i = 0; i < list.Count; i++)
        {
            copy.Add(list[i]);
        }

        if (sort == CommentThreadSort.Newest)
        {
            bool hasTimestamps = true;
            for (int i = 0; i < copy.Count; i++)
            {
                if (!copy[i].CreatedAtUtc.HasValue)
                {
                    hasTimestamps = false;
                    break;
                }
            }

            if (hasTimestamps)
            {
                copy.Sort(static (a, b) => Nullable.Compare(b.CreatedAtUtc, a.CreatedAtUtc));
            }
            else
            {
                copy.Reverse();
            }
            return copy;
        }

        // Top: rank by total reactions * 2 + reply count, preserving original order on ties.
        var indexed = new List<(ThreadComment Comment, int Score, int Index)>(list.Count);
        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            int score = CountReactions(c) * 2 + Count(c.Replies);
            indexed.Add((c, score, i));
        }
        indexed.Sort(static (a, b) =>
        {
            int cmp = b.Score.CompareTo(a.Score);
            return cmp != 0 ? cmp : a.Index.CompareTo(b.Index);
        });
        for (int i = 0; i < indexed.Count; i++)
        {
            copy[i] = indexed[i].Comment;
        }
        return copy;
    }

    /// <summary>Generates a fresh comment id (<c>c-{time base36}-{serial base36}</c>).</summary>
    public static string NewId()
    {
        int serial = Interlocked.Increment(ref s_serial) - 1;
        return $"c-{Base36(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())}-{Base36(serial)}";
    }

    private static string Base36(long value)
    {
        const string digits = "0123456789abcdefghijklmnopqrstuvwxyz";
        if (value <= 0)
        {
            return "0";
        }
        Span<char> buffer = stackalloc char[16];
        int at = buffer.Length;
        while (value > 0)
        {
            buffer[--at] = digits[(int)(value % 36)];
            value /= 36;
        }
        return new string(buffer[at..]);
    }

    /// <summary>Bridges legacy <see cref="CommentItem"/> trees to rich <see cref="ThreadComment"/> trees.</summary>
    public static IReadOnlyList<ThreadComment> FromLegacyItems(IReadOnlyList<CommentItem>? items)
    {
        if (items is null || items.Count == 0)
        {
            return Array.Empty<ThreadComment>();
        }

        var result = new ThreadComment[items.Count];
        for (int i = 0; i < items.Count; i++)
        {
            result[i] = FromLegacyItem(items[i]);
        }
        return result;
    }

    private static ThreadComment FromLegacyItem(CommentItem item)
    {
        string authorId = !string.IsNullOrEmpty(item.AuthorId) ? item.AuthorId! : item.Author;
        return new ThreadComment
        {
            Id = item.Id,
            Author = new CommentAuthor(authorId, item.Author, item.Avatar, item.AuthorRole),
            Body = item.Body,
            CreatedAt = item.Timestamp,
            CreatedAtUtc = item.CreatedAtUtc,
            IsEdited = item.IsEdited,
            IsDeleted = item.IsDeleted,
            IsResolved = item.IsResolved,
            Reactions = item.Reactions ?? Array.Empty<CommentReaction>(),
            Replies = FromLegacyItems(item.Replies),
        };
    }

    /// <summary>Extracts 1–2 uppercase initials from an author name.</summary>
    public static string ExtractInitials(string? author)
    {
        if (string.IsNullOrWhiteSpace(author))
        {
            return "?";
        }

        string trimmed = author.Trim();
        int firstSpace = trimmed.IndexOf(' ');
        if (firstSpace < 0)
        {
            return char.ToUpper(trimmed[0], CultureInfo.CurrentCulture).ToString();
        }

        int lastSpace = trimmed.LastIndexOf(' ');
        char first = char.ToUpper(trimmed[0], CultureInfo.CurrentCulture);
        char last = char.ToUpper(trimmed[lastSpace + 1], CultureInfo.CurrentCulture);
        return new string([first, last]);
    }

    /// <summary>Formats a UTC timestamp into a concise relative label ("Just now", "5m ago", "2h ago", "3d ago", or "Sep 18").</summary>
    public static string FormatRelativeTime(DateTimeOffset createdAtUtc, DateTimeOffset nowUtc, string nowLabel = "Just now")
    {
        var elapsed = nowUtc - createdAtUtc;
        if (elapsed.TotalSeconds < 45)
        {
            return nowLabel;
        }
        if (elapsed.TotalMinutes < 60)
        {
            return $"{Math.Max(1, (int)elapsed.TotalMinutes)}m ago";
        }
        if (elapsed.TotalHours < 24)
        {
            return $"{Math.Max(1, (int)elapsed.TotalHours)}h ago";
        }
        if (elapsed.TotalDays < 7)
        {
            return $"{Math.Max(1, (int)elapsed.TotalDays)}d ago";
        }
        return createdAtUtc.ToString("MMM d", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Zero-regex scanner that splits a comment body into plain text and highlighted <c>@Full Name</c> mentions
    /// of known people (longest name matches first, boundary-checked).
    /// </summary>
    public static List<CommentBodySegment> SplitMentions(string body, IReadOnlyList<CommentAuthor> people)
    {
        var segments = new List<CommentBodySegment>();
        if (string.IsNullOrEmpty(body))
        {
            return segments;
        }
        if (people.Count == 0 || body.IndexOf('@') < 0)
        {
            segments.Add(new CommentBodySegment(body, false));
            return segments;
        }

        // Collect unique non-empty names sorted longest-first so "@Mina Park" beats "@Mina".
        var names = new List<string>(people.Count);
        for (int i = 0; i < people.Count; i++)
        {
            string n = people[i].Name;
            if (!string.IsNullOrWhiteSpace(n) && !names.Contains(n))
            {
                names.Add(n);
            }
        }
        if (names.Count == 0)
        {
            segments.Add(new CommentBodySegment(body, false));
            return segments;
        }
        names.Sort(static (a, b) => b.Length.CompareTo(a.Length));

        int cursor = 0;
        int iPos = 0;
        while (iPos < body.Length)
        {
            int atIdx = body.IndexOf('@', iPos);
            if (atIdx < 0)
            {
                break;
            }

            // Must be at start of string or preceded by whitespace/opening punctuation.
            bool validStart = atIdx == 0 || char.IsWhiteSpace(body[atIdx - 1]) || body[atIdx - 1] is '(' or '[' or '"';
            string? matched = null;
            if (validStart)
            {
                for (int n = 0; n < names.Count; n++)
                {
                    string candidate = names[n];
                    int endIdx = atIdx + 1 + candidate.Length;
                    if (endIdx <= body.Length &&
                        string.Compare(body, atIdx + 1, candidate, 0, candidate.Length, StringComparison.OrdinalIgnoreCase) == 0 &&
                        (endIdx == body.Length || !char.IsLetterOrDigit(body[endIdx])))
                    {
                        matched = body.Substring(atIdx, 1 + candidate.Length);
                        break;
                    }
                }
            }

            if (matched is not null)
            {
                if (atIdx > cursor)
                {
                    segments.Add(new CommentBodySegment(body.Substring(cursor, atIdx - cursor), false));
                }
                segments.Add(new CommentBodySegment(matched, true));
                cursor = atIdx + matched.Length;
                iPos = cursor;
            }
            else
            {
                iPos = atIdx + 1;
            }
        }

        if (cursor < body.Length)
        {
            segments.Add(new CommentBodySegment(body.Substring(cursor), false));
        }

        return segments;
    }

    /// <summary>
    /// Detects an active <c>@term</c> mention query at the end of <paramref name="text"/> (or before <paramref name="caretIndex"/>).
    /// Returns the index of '@' and the query term, or null if no mention query is active.
    /// </summary>
    public static (int Start, string Term)? MatchMentionQuery(string? text, int caretIndex = -1)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }
        int caret = caretIndex < 0 ? text.Length : Math.Clamp(caretIndex, 0, text.Length);
        if (caret == 0)
        {
            return null;
        }

        int pos = caret - 1;
        while (pos >= 0 && char.IsLetter(text[pos]))
        {
            pos--;
        }

        if (pos >= 0 && text[pos] == '@' && (pos == 0 || char.IsWhiteSpace(text[pos - 1])))
        {
            string term = text.Substring(pos + 1, caret - (pos + 1));
            return (pos, term);
        }

        return null;
    }

    /// <summary>Filters up to <paramref name="maxCount"/> people whose full name or any word starts with <paramref name="term"/>.</summary>
    public static List<CommentAuthor> FilterSuggestions(
        IReadOnlyList<CommentAuthor> people,
        string term,
        int maxCount = 5)
    {
        var results = new List<CommentAuthor>(Math.Min(maxCount, people.Count));
        for (int i = 0; i < people.Count; i++)
        {
            var person = people[i];
            if (MatchesMentionTerm(person.Name, term))
            {
                results.Add(person);
                if (results.Count >= maxCount)
                {
                    break;
                }
            }
        }
        return results;
    }

    private static bool MatchesMentionTerm(string name, string term)
    {
        if (string.IsNullOrEmpty(term))
        {
            return true;
        }
        if (name.StartsWith(term, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        int idx = 0;
        while ((idx = name.IndexOf(' ', idx)) >= 0)
        {
            idx++;
            if (idx < name.Length && name.AsSpan(idx).StartsWith(term.AsSpan(), StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
}
