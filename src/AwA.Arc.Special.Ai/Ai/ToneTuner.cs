using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Special.Ai;

/// <summary>Voice style selected inside <see cref="ToneTuner"/>.</summary>
public enum ToneVoice
{
    Neutral,
    Friendly,
    Confident,
    Empathetic,
}

/// <summary>Multi-axis tone configuration for <see cref="ToneTuner"/>.</summary>
public sealed record ToneSettings(int Formality, int Detail, ToneVoice Voice)
{
    public static ToneSettings Default { get; } = new(1, 1, ToneVoice.Neutral);
}

/// <summary>Quick-apply voice preset chip for <see cref="ToneTuner"/>.</summary>
public sealed record TonePreset(ToneVoice Voice, string Label, int Formality, int Detail);

/// <summary>
/// Interactive writing tone tuner with voice preset chips, 3-step Formality and Detail sliders,
/// live diff-highlight toggle, changed-word counter, reset, and copy confirmation.
/// </summary>
public sealed partial class ToneTuner : Component
{
    private static readonly TonePreset[] s_defaultPresets =
    [
        new(ToneVoice.Friendly, "Friendly", 0, 1),
        new(ToneVoice.Confident, "Confident", 1, 0),
        new(ToneVoice.Empathetic, "Empathetic", 1, 2),
    ];

    private static readonly string[] s_formalityLabels = ["Casual", "Balanced", "Formal"];
    private static readonly string[] s_detailLabels = ["Brief", "Standard", "Detailed"];

    private readonly State<ToneSettings> _settings = new(ToneSettings.Default);
    private readonly State<bool> _showChanges = new(true);
    private readonly State<bool> _copied = new(false);
    private IDisposable? _timer;

    public string RecipientName { get; set; } = "Alex Rivera";
    public string Subject { get; set; } = "Release timeline update";
    public string OriginalText { get; set; } = "We are moving the v2.4 launch to Thursday afternoon so QA can finish verifying the offline sync migration. All API endpoints remain backwards compatible.";
    public IReadOnlyList<TonePreset>? Presets { get; set; }
    public Func<string, ToneSettings, string>? Rewriter { get; set; }
    public Action<ToneSettings, string>? OnToneChanged { get; set; }
    public Action<string>? OnCopy { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        var settings = _settings.Value;
        bool showChanges = _showChanges.Value;
        bool copied = _copied.Value;
        var presets = Presets ?? s_defaultPresets;
        bool isOriginal = settings == ToneSettings.Default;
        string rewritten = isOriginal ? OriginalText : RewriteText(OriginalText, settings);
        int changedCount = CountChangedWords(OriginalText, rewritten);

        var header = new Div
        {
            Class = "flex items-center justify-between gap-2 border-b border-border-subtle pb-2.5",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2 min-w-0",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.SlidersHorizontal, "size-4 shrink-0 text-accent"),
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new UIText(Subject) { Class = "truncate text-xs font-semibold text-foreground" },
                                new UIText("To: " + RecipientName) { Class = "truncate text-[11px] text-muted" },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "rounded-pill bg-surface-muted px-2 py-0.5 text-[10px] font-medium tabular-nums text-secondary shrink-0",
                    Children = [new UIText(isOriginal ? "Original" : FormattableString.Invariant($"{changedCount} words tuned"))],
                },
            ],
        };

        var messageBox = BuildMessageView(OriginalText, rewritten, showChanges && !isOriginal);

        var presetRow = new Div { Class = "flex flex-wrap items-center gap-1.5" };
        presetRow.Attributes["data-slot"] = "arc-tone-tuner-presets";
        for (int i = 0; i < presets.Count; i++)
        {
            var preset = presets[i];
            bool active = settings.Voice == preset.Voice;
            var icon = preset.Voice switch
            {
                ToneVoice.Confident => ArcIcons.Zap,
                ToneVoice.Empathetic => ArcIcons.Star,
                _ => ArcIcons.Sparkles,
            };
            var chip = new UIButton
            {
                Class = ArcSpecialAiParts.Cn(
                    "inline-flex items-center gap-1 rounded-pill border px-2.5 py-1 text-xs font-medium transition-colors cursor-pointer",
                    active
                        ? "border-accent bg-accent-subtle text-accent"
                        : "border-border-subtle bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ =>
                {
                    var next = active
                        ? settings with { Voice = ToneVoice.Neutral }
                        : new ToneSettings(preset.Formality, preset.Detail, preset.Voice);
                    ApplySettings(next);
                },
                Children = [ArcSpecialAiParts.Glyph(icon, "size-3 shrink-0"), new UIText(preset.Label)],
            };
            chip.Attributes["type"] = "button";
            chip.Attributes["aria-pressed"] = active ? "true" : "false";
            presetRow.Children.Add(chip);
        }

        var sliders = new Div
        {
            Class = "flex flex-col gap-2 rounded-control border border-border-subtle bg-surface-muted/35 p-3",
            Children =
            [
                BuildAxisRow("Formality", s_formalityLabels, Math.Clamp(settings.Formality, 0, 2), v => ApplySettings(settings with { Formality = v })),
                BuildAxisRow("Detail", s_detailLabels, Math.Clamp(settings.Detail, 0, 2), v => ApplySettings(settings with { Detail = v })),
            ],
        };

        var diffBtn = new UIButton
        {
            Class = ArcSpecialAiParts.Cn(
                "rounded-control border px-2.5 py-1 text-[11px] font-medium transition-colors cursor-pointer",
                showChanges
                    ? "border-accent/50 bg-accent-subtle/60 text-accent"
                    : "border-border-subtle bg-surface text-muted hover:text-foreground"),
            OnClick = _ => _showChanges.Value = !_showChanges.Peek(),
            Children = [new UIText(showChanges ? "Highlights on" : "Show changes")],
        };
        diffBtn.Attributes["type"] = "button";
        diffBtn.Attributes["data-slot"] = "arc-tone-tuner-diff";

        var resetBtn = new UIButton
        {
            Class = ArcSpecialAiParts.Cn(
                "inline-flex items-center gap-1 rounded-control border border-border-subtle px-2.5 py-1 text-[11px] font-medium transition-colors",
                isOriginal ? "text-muted opacity-45 pointer-events-none" : "text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer"),
            OnClick = _ => ApplySettings(ToneSettings.Default),
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3"), new UIText("Reset")],
        };
        resetBtn.Attributes["type"] = "button";
        resetBtn.Attributes["data-slot"] = "arc-tone-tuner-reset";

        var copyBtn = new UIButton
        {
            Class = ArcSpecialAiParts.Cn(
                "inline-flex items-center gap-1 rounded-control px-3 py-1 text-xs font-medium transition-colors cursor-pointer",
                copied ? "bg-success-subtle text-success" : "bg-accent text-accent-foreground hover:bg-accent-strong"),
            OnClick = _ =>
            {
                _copied.Value = true;
                OnCopy?.Invoke(rewritten);
                _timer?.Dispose();
                _timer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(1600), () => _copied.Value = false);
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(copied ? ArcIcons.Check : ArcIcons.Copy, "size-3.5 shrink-0"),
                new UIText(copied ? "Copied" : "Copy text"),
            ],
        };
        copyBtn.Attributes["type"] = "button";
        copyBtn.Attributes["data-slot"] = "arc-tone-tuner-copy";

        var footer = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 pt-0.5",
            Children =
            [
                new Div { Class = "flex items-center gap-1.5", Children = [diffBtn, resetBtn] },
                copyBtn,
            ],
        };

        return ArcSpecialAiParts.Style(
            new Div { Children = [header, messageBox, presetRow, sliders, footer] },
            "arc-tone-tuner",
            "flex w-full max-w-[520px] flex-col gap-3 rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private void ApplySettings(ToneSettings next)
    {
        _settings.Value = next;
        string text = next == ToneSettings.Default ? OriginalText : RewriteText(OriginalText, next);
        OnToneChanged?.Invoke(next, text);
    }

    private string RewriteText(string original, ToneSettings settings)
    {
        if (Rewriter is not null) return Rewriter(original, settings);

        string lead = settings.Voice switch
        {
            ToneVoice.Friendly => "Hey! Quick heads-up — ",
            ToneVoice.Confident => "Update: ",
            ToneVoice.Empathetic => "Thanks for your patience with the schedule — ",
            _ => settings.Formality switch
            {
                0 => "Quick note: ",
                2 => "Please note that ",
                _ => "",
            },
        };

        string core = settings.Formality switch
        {
            0 => "we're shifting the v2.4 rollout to Thursday afternoon so QA can wrap up offline sync checks.",
            2 => "we have rescheduled the v2.4 release to Thursday afternoon to allow QA to complete offline synchronization verification.",
            _ => "we are moving the v2.4 launch to Thursday afternoon so QA can finish verifying the offline sync migration.",
        };

        string detail = settings.Detail switch
        {
            0 => "",
            2 => " All existing API endpoints remain fully backwards compatible, and we will share a green-light summary as soon as the final test pass completes.",
            _ => " All API endpoints remain backwards compatible.",
        };

        return lead + core + detail;
    }

    private static Div BuildMessageView(string original, string rewritten, bool highlightChanges)
    {
        if (!highlightChanges)
        {
            return new Div
            {
                Class = "rounded-control border border-border-subtle bg-surface-muted/40 p-3 text-xs leading-relaxed text-foreground",
                Children = [new UIText(rewritten)],
            };
        }

        var origWords = new HashSet<string>(
            original.Split(' ', StringSplitOptions.RemoveEmptyEntries),
            StringComparer.OrdinalIgnoreCase);
        string[] nextWords = rewritten.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var wrap = new Div
        {
            Class = "flex flex-wrap gap-x-1 gap-y-0.5 rounded-control border border-border-subtle bg-surface-muted/40 p-3 text-xs leading-relaxed",
        };
        wrap.Attributes["data-slot"] = "arc-tone-tuner-preview";

        for (int i = 0; i < nextWords.Length; i++)
        {
            bool changed = !origWords.Contains(nextWords[i]);
            wrap.Children.Add(new UIText(nextWords[i])
            {
                Class = changed ? "rounded bg-accent-subtle/80 px-0.5 text-accent font-medium" : "text-foreground",
            });
        }
        return wrap;
    }

    private static Div BuildAxisRow(string label, string[] stops, int current, Action<int> onPick)
    {
        var track = new Div { Class = "grid grid-cols-3 gap-1 flex-1" };
        for (int i = 0; i < stops.Length; i++)
        {
            int idx = i;
            bool active = idx == current;
            var btn = new UIButton
            {
                Class = ArcSpecialAiParts.Cn(
                    "rounded-control px-2 py-1 text-[11px] font-medium transition-colors cursor-pointer",
                    active ? "bg-surface text-foreground shadow-resting" : "text-muted hover:text-foreground"),
                OnClick = _ => onPick(idx),
                Children = [new UIText(stops[i])],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-pressed"] = active ? "true" : "false";
            track.Children.Add(btn);
        }

        return new Div
        {
            Class = "flex items-center gap-3",
            Children =
            [
                new UIText(label) { Class = "w-16 shrink-0 text-[11px] font-medium text-secondary" },
                track,
            ],
        };
    }

    private static int CountChangedWords(string a, string b)
    {
        var setA = new HashSet<string>(a.Split(' ', StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase);
        string[] wordsB = b.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int diff = 0;
        for (int i = 0; i < wordsB.Length; i++)
        {
            if (!setA.Contains(wordsB[i])) diff++;
        }
        return diff;
    }
}
