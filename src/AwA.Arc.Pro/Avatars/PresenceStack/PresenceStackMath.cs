using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc.Pro;

/// <summary>
/// Pure deterministic math, hashing, ordering, formatting, and motion curve helpers for <see cref="PresenceStack"/>
/// matching official <c>TKCode.Arc.PresenceStack</c> 1:1.
/// </summary>
public static class PresenceStackMath
{
    /// <summary>
    /// Stable FNV-1a series color index (0..3) derived from a viewer's name so a collaborator always keeps
    /// the same ring color across runs (1:1 with <c>TKCode.Arc.PresenceStack.SeriesIndexOf</c>).
    /// </summary>
    public static int SeriesIndexOf(string? name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return 0;
        }
        uint hash = 2166136261u;
        for (int i = 0; i < name.Length; i++)
        {
            hash = (hash ^ name[i]) * 16777619u;
        }
        return (int)(hash % 4u);
    }

    /// <summary>Clamps <paramref name="maxVisible"/> into the official [1, 12] range.</summary>
    public static int ClampMaxVisible(int maxVisible)
        => Math.Clamp(maxVisible, PresenceStackTokens.MaxVisibleMin, PresenceStackTokens.MaxVisibleMax);

    /// <summary>Appends <c>" (you)"</c> when <paramref name="user"/> matches <paramref name="selfId"/>.</summary>
    public static string FormatDisplayName(PresenceUser user, string? selfId)
    {
        ArgumentNullException.ThrowIfNull(user);
        return !string.IsNullOrEmpty(selfId) && string.Equals(user.Id, selfId, StringComparison.Ordinal)
            ? user.Name + " (you)"
            : user.Name;
    }

    /// <summary>Returns the human-readable activity label for the gliding pill and roster rows.</summary>
    public static string FormatActivityDetail(PresenceUser user, string idleText = "Idle")
    {
        ArgumentNullException.ThrowIfNull(user);
        if (!string.IsNullOrWhiteSpace(user.ActivityDetail))
        {
            return user.ActivityDetail!;
        }
        return user.Activity switch
        {
            PresenceActivity.Typing => "Typing\u2026",
            PresenceActivity.Editing => "Editing",
            PresenceActivity.Idle => string.IsNullOrWhiteSpace(idleText) ? "Idle" : idleText,
            _ => "Viewing",
        };
    }

    /// <summary>Returns the short status badge text shown on roster rows.</summary>
    public static string FormatActivityBadge(PresenceActivity activity, string idleText = "Idle") => activity switch
    {
        PresenceActivity.Typing => "Typing",
        PresenceActivity.Editing => "Editing",
        PresenceActivity.Viewing => "Viewing",
        _ => string.IsNullOrWhiteSpace(idleText) ? "Idle" : idleText,
    };

    /// <summary>Returns the lowercase <c>data-activity</c> attribute token.</summary>
    public static string ActivityToken(PresenceActivity activity) => activity switch
    {
        PresenceActivity.Editing => "editing",
        PresenceActivity.Typing => "typing",
        PresenceActivity.Viewing => "viewing",
        _ => "idle",
    };

    /// <summary>
    /// Accessible description for one collaborator: name (+ "(you)"), optional idle marker, and activity detail.
    /// Matches <c>TKCode.Arc.PresenceStack.Describe</c>.
    /// </summary>
    public static string Describe(PresenceUser user, string? selfId = null, string idleText = "Idle")
    {
        ArgumentNullException.ThrowIfNull(user);
        string name = FormatDisplayName(user, selfId);
        string effectiveIdle = string.IsNullOrWhiteSpace(idleText) ? "Idle" : idleText;
        if (user.Activity == PresenceActivity.Idle)
        {
            if (!string.IsNullOrWhiteSpace(user.ActivityDetail))
            {
                bool alreadyMentionsIdle = user.ActivityDetail!.Contains(effectiveIdle, StringComparison.OrdinalIgnoreCase);
                return alreadyMentionsIdle
                    ? $"{name} \u2014 {user.ActivityDetail}"
                    : $"{name}, {effectiveIdle.ToLowerInvariant()}, {user.ActivityDetail}";
            }
            return $"{name}, {effectiveIdle.ToLowerInvariant()}";
        }

        string detail = FormatActivityDetail(user, effectiveIdle);
        return $"{name} \u2014 {detail}";
    }

    /// <summary>Accessible name for the "+N" overflow chip.</summary>
    public static string FormatOverflowAriaLabel(int hidden)
        => hidden == 1
            ? "1 more collaborator"
            : FormattableString.Invariant($"{hidden} more collaborators");

    /// <summary>Accessible name for the stack root landmark.</summary>
    public static string FormatStackAriaLabel(string label, int count, string? countLabel)
    {
        string prefix = string.IsNullOrWhiteSpace(label) ? "Viewing now" : label;
        string suffix = string.IsNullOrWhiteSpace(countLabel) ? "here now" : countLabel;
        return FormattableString.Invariant($"{prefix}, {count} {suffix}");
    }

    /// <summary>
    /// Deduplicates <paramref name="source"/> by <see cref="PresenceUser.Id"/> and applies
    /// <paramref name="isNewestFirst"/> ordering into <paramref name="destination"/>.
    /// </summary>
    public static void BuildOrderedUsers(
        IReadOnlyList<PresenceUser>? source,
        bool isNewestFirst,
        List<PresenceUser> destination)
    {
        destination.Clear();
        if (source is null || source.Count == 0)
        {
            return;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        if (isNewestFirst)
        {
            for (int i = source.Count - 1; i >= 0; i--)
            {
                var u = source[i];
                if (u is not null && seen.Add(u.Id))
                {
                    destination.Add(u);
                }
            }
        }
        else
        {
            for (int i = 0; i < source.Count; i++)
            {
                var u = source[i];
                if (u is not null && seen.Add(u.Id))
                {
                    destination.Add(u);
                }
            }
        }
    }

    /// <summary>Priority rank for roster grouping/sorting: Typing &lt; Editing &lt; Viewing &lt; Idle.</summary>
    public static int ActivityRank(PresenceActivity activity) => activity switch
    {
        PresenceActivity.Typing => 0,
        PresenceActivity.Editing => 1,
        PresenceActivity.Viewing => 2,
        _ => 3,
    };

    /// <summary>
    /// Returns collaborators sorted/grouped for the expandable roster popover.
    /// When <paramref name="groupByActivity"/> is true, sorts stably by activity rank
    /// (Typing → Editing → Viewing → Idle) while preserving original order within each activity tier.
    /// </summary>
    public static List<PresenceUser> SortRoster(
        IReadOnlyList<PresenceUser> orderedUsers,
        bool groupByActivity)
    {
        var result = new List<PresenceUser>(orderedUsers.Count);
        if (!groupByActivity || orderedUsers.Count <= 1)
        {
            for (int i = 0; i < orderedUsers.Count; i++)
            {
                result.Add(orderedUsers[i]);
            }
            return result;
        }

        for (int rank = 0; rank <= 3; rank++)
        {
            for (int i = 0; i < orderedUsers.Count; i++)
            {
                if (ActivityRank(orderedUsers[i].Activity) == rank)
                {
                    result.Add(orderedUsers[i]);
                }
            }
        }
        return result;
    }

    /// <summary>Computes the nominal center X of avatar <paramref name="index"/> in stack coordinates.</summary>
    public static double AvatarCenterX(int index, ControlSize size)
    {
        double outerDiameter = PresenceStackTokens.AvatarDiameter(size) + 2.0 * PresenceStackTokens.RingWidth;
        double step = PresenceStackTokens.StepPx(size);
        return Math.Max(0, index) * step + outerDiameter * 0.5;
    }

    /// <summary>Fast deterministic initial pixel width estimate for the gliding name + activity pill.</summary>
    public static double EstimateLabelWidth(string displayName, string activityDetail)
    {
        int chars = (displayName?.Length ?? 0) + (activityDetail?.Length ?? 0) + 3;
        return Math.Clamp(chars * 6.4 + 30.0, 84.0, 340.0);
    }

    /// <summary>
    /// Evaluates entrance scale matching official <c>TKCode.Arc.PresenceStackSlot.ApplyMotion</c>:
    /// <c>0.55 + 0.45 * presence</c> under Full motion, <c>1.0</c> under Reduced/Off.
    /// </summary>
    public static double EvaluateEntranceScale(double presence, bool fullMotion)
    {
        if (!fullMotion)
        {
            return 1.0;
        }
        double clamped = Math.Clamp(presence, 0.0, 1.2);
        return 0.55 + 0.45 * clamped;
    }

    /// <summary>
    /// Evaluates a newcomer join pulse ring matching <c>TKCode.Arc.PresenceStackSlot.Render</c>:
    /// 80 ms delay, 720 ms <see cref="EaseExit"/> travel from 1.0x to 1.7x outer radius, fading <c>(1 - p) * 0.8</c>.
    /// </summary>
    public static (bool Active, double Progress, double RadiusScale, double Opacity) EvaluatePulseRing(double elapsedSeconds)
    {
        double delay = PresenceStackTokens.PulseDelay.TotalSeconds;
        double duration = PresenceStackTokens.PulseDuration.TotalSeconds;
        if (elapsedSeconds < 0.0 || elapsedSeconds >= delay + duration)
        {
            return (false, 1.0, 1.7, 0.0);
        }
        if (elapsedSeconds <= delay)
        {
            return (true, 0.0, 1.0, 0.0);
        }
        double raw = Math.Clamp((elapsedSeconds - delay) / duration, 0.0, 1.0);
        double p = EaseExit(raw);
        double radiusScale = 1.0 + 0.7 * p;
        double opacity = (1.0 - p) * 0.8;
        return (true, p, radiusScale, opacity);
    }

    /// <summary>
    /// Evaluates one dot (0, 1, 2) of the 3-dot animated typing indicator at <paramref name="phaseSeconds"/>.
    /// Matches the 1.1 s cycle with 160 ms per-dot stagger, rising -2.4 px at peak and breathing opacity 0.45..1.0.
    /// </summary>
    public static (double OffsetY, double Opacity) EvaluateTypingDot(double phaseSeconds, int dotIndex, bool fullMotion)
    {
        if (!fullMotion)
        {
            return (0.0, 0.85);
        }
        double cycle = PresenceStackTokens.TypingCycleSeconds;
        double offset = dotIndex * PresenceStackTokens.TypingDotStaggerSeconds;
        double local = (phaseSeconds - offset) % cycle;
        if (local < 0.0) local += cycle;
        double u = local / cycle; // 0..1

        // 0..0.30 rises to peak, 0.30..0.60 settles back, 0.60..1.0 rests
        double wave;
        if (u < 0.60)
        {
            wave = Math.Sin((u / 0.60) * Math.PI);
        }
        else
        {
            wave = 0.0;
        }
        return (-2.4 * wave, 0.45 + 0.55 * wave);
    }

    /// <summary>Standard Arc cubic ease-in-out approximation (0..1).</summary>
    public static double EaseStandard(double t)
    {
        double u = Math.Clamp(t, 0.0, 1.0);
        return u * u * (3.0 - 2.0 * u);
    }

    /// <summary>Arc enter ease-out cubic (fast start, soft landing).</summary>
    public static double EaseEnter(double t)
    {
        double u = Math.Clamp(t, 0.0, 1.0);
        double inv = 1.0 - u;
        return 1.0 - inv * inv * inv;
    }

    /// <summary>Arc exit ease-out quadratic/cubic matching expanding pulse travel.</summary>
    public static double EaseExit(double t)
    {
        double u = Math.Clamp(t, 0.0, 1.0);
        double inv = 1.0 - u;
        return 1.0 - inv * inv * inv;
    }
}
