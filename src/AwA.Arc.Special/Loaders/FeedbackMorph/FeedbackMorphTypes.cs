using System;
using System.Collections.Generic;

namespace AwA.Arc.Special;

/// <summary>Which way a <see cref="FeedbackMorph"/>'s panel grows from the button.</summary>
public enum FeedbackMorphSide
{
    /// <summary>The panel grows downward; the button's top edge stays where it is.</summary>
    Bottom,

    /// <summary>The panel grows upward; the button's bottom edge stays where it is (a button near the bottom of a page).</summary>
    Top,
}

/// <summary>Which horizontal point of the button a <see cref="FeedbackMorph"/>'s panel and thank-you pill stay anchored to.</summary>
public enum FeedbackMorphAlign
{
    /// <summary>The left edge: the panel grows to the right.</summary>
    Start,

    /// <summary>The centre: the panel grows to both sides.</summary>
    Center,

    /// <summary>The right edge: the panel grows to the left.</summary>
    End,
}

/// <summary>Where a <see cref="FeedbackMorph"/> is in its open, send and thank-you cycle.</summary>
#pragma warning disable CA1069
public enum FeedbackMorphState
{
    /// <summary>The compact trigger pill button.</summary>
    Closed = 0,

    /// <summary>The expanded panel with mood faces, note editor, and send button.</summary>
    Open = 1,

    /// <summary>The panel while <see cref="FeedbackMorph.SubmitHandler"/> runs.</summary>
    Sending = 2,

    /// <summary>Backwards-compatible alias for <see cref="Sending"/>.</summary>
    Submitting = Sending,

    /// <summary>The thank-you confirmation pill, until <see cref="FeedbackMorph.ResetAfter"/> folds it back.</summary>
    Sent = 3,

    /// <summary>Backwards-compatible alias for <see cref="Sent"/>.</summary>
    Submitted = Sent,
}
#pragma warning restore CA1069

/// <summary>The built-in face drawings of a <see cref="FeedbackMood"/>, from unhappy to delighted.</summary>
public enum FeedbackFace
{
    /// <summary>Lowered brows and a deep frown.</summary>
    Upset = 0,

    /// <summary>A gentle frown.</summary>
    Sad = 1,

    /// <summary>A straight mouth.</summary>
    Neutral = 2,

    /// <summary>A soft smile.</summary>
    Happy = 3,

    /// <summary>Smiling eyes and an open grin.</summary>
    Delighted = 4,
}

/// <summary>
/// One point of a <see cref="FeedbackMorph"/>'s mood scale: a face button with a name, and the question the note asks once
/// it is picked. Preserves backwards-compatible <c>(Id, Label, Value)</c> construction while supporting official Arc
/// <see cref="Face"/>, <see cref="Prompt"/>, <see cref="GlyphPath"/>, and <see cref="Tag"/> metadata.
/// </summary>
public sealed record FeedbackMood
{
    private FeedbackFace? _face;
    private int _value;

    public FeedbackMood()
    {
    }

    public FeedbackMood(string id, string label, int value)
        : this(id, label, value, prompt: null)
    {
    }

    public FeedbackMood(string id, string label, int value, string? prompt)
    {
        Id = id;
        Label = label;
        _value = Math.Clamp(value, 0, 4);
        _face = (FeedbackFace)_value;
        Prompt = prompt;
    }

    /// <summary>Identifier carried in <see cref="FeedbackMorphSubmission.Mood"/> (e.g. "happy").</summary>
    public string Id { get; init; } = "";

    /// <summary>The face's name: shown in the caption under the faces and used as the button's accessible name.</summary>
    public string Label { get; init; } = "";

    /// <summary>Numeric face index (0..4 matching <see cref="FeedbackFace"/>).</summary>
    public int Value
    {
        get => _value;
        init
        {
            _value = Math.Clamp(value, 0, 4);
            _face ??= (FeedbackFace)_value;
        }
    }

    /// <summary>The built-in drawing of the face.</summary>
    public FeedbackFace Face
    {
        get => _face ?? (FeedbackFace)Math.Clamp(_value, 0, 4);
        init
        {
            _face = value;
            _value = Math.Clamp((int)value, 0, 4);
        }
    }

    /// <summary>Replaces the note's placeholder while this face is picked; null keeps <see cref="FeedbackMorph.Placeholder"/>.</summary>
    public string? Prompt { get; init; }

    /// <summary>Optional custom 24 × 24 SVG stroke path data instead of <see cref="Face"/>; null draws the built-in face.</summary>
    public string? GlyphPath { get; init; }

    /// <summary>Arbitrary user data attached to this mood.</summary>
    public object? Tag { get; init; }

    /// <summary>Display name (falls back to <see cref="Id"/> when <see cref="Label"/> is blank).</summary>
    internal string DisplayLabel => !string.IsNullOrEmpty(Label) ? Label : Id;

    public override string ToString() => DisplayLabel;

    /// <summary>The five official Arc default moods, from Upset to Thrilled.</summary>
    public static IReadOnlyList<FeedbackMood> CreateDefaults() =>
    [
        new("upset", "Upset", 0, "What went wrong? Steps help us fix it"),
        new("meh", "Meh", 1, "Where did it slow you down?"),
        new("fine", "Fine", 2, "What one change would help most?"),
        new("happy", "Happy", 3, "What should we keep doing?"),
        new("thrilled", "Thrilled", 4, "Tell us what made your day"),
    ];
}

/// <summary>What a <see cref="FeedbackMorph"/> sends upon submission.</summary>
public sealed class FeedbackMorphSubmission
{
    public FeedbackMorphSubmission(FeedbackMood? mood, string message)
    {
        MoodItem = mood;
        Message = message ?? string.Empty;
    }

    /// <summary>The picked mood's <see cref="FeedbackMood.Id"/>, or null when no face was picked.</summary>
    public string? Mood => MoodItem?.Id;

    /// <summary>The picked mood, or null when no face was picked.</summary>
    public FeedbackMood? MoodItem { get; }

    /// <summary>The note with surrounding white space removed (may be empty when a face was picked).</summary>
    public string Message { get; }
}

/// <summary>What the status line at the bottom left of the panel shows.</summary>
internal enum FeedbackStatusKind
{
    /// <summary>Nothing (an empty note, no message).</summary>
    None,

    /// <summary>How many characters are left.</summary>
    Counter,

    /// <summary>The hint after an empty send.</summary>
    Hint,

    /// <summary>The error after a failed send.</summary>
    Error,
}
