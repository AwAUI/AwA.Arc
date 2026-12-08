using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Language supported by <see cref="AiTranslate"/>.</summary>
public enum AiTranslateLanguage
{
    English,
    German,
    French,
    Spanish,
    Japanese,
    Portuguese,
}

/// <summary>Translation display state of <see cref="AiTranslate"/>.</summary>
public enum AiTranslateState
{
    Original,
    Translating,
    Translated,
    Failed,
}

/// <summary>
/// Inline AI message translator: author byline with detected source language badge,
/// chunked streaming translation in place with per-language cache, Show original toggle, and model attribution.
/// </summary>
public sealed partial class AiTranslate : Component
{
    private static readonly TimeSpan ChunkInterval = TimeSpan.FromMilliseconds(55);

    private static readonly AiTranslateLanguage[] s_defaultLanguages =
    [
        AiTranslateLanguage.English,
        AiTranslateLanguage.German,
        AiTranslateLanguage.French,
        AiTranslateLanguage.Spanish,
        AiTranslateLanguage.Japanese,
        AiTranslateLanguage.Portuguese,
    ];

    private static readonly Dictionary<AiTranslateLanguage, string> s_defaultTranslations = new()
    {
        [AiTranslateLanguage.English] = "We moved the release window to Tuesday at 09:00 UTC so the Tokyo and Berlin teams can monitor the first canary cohort together.",
        [AiTranslateLanguage.German] = "Wir haben das Release-Fenster auf Dienstag um 09:00 UTC verschoben, damit die Teams in Tokio und Berlin die erste Canary-Kohorte gemeinsam überwachen können.",
        [AiTranslateLanguage.French] = "Nous avons déplacé la fenêtre de mise en production à mardi 09h00 UTC afin que les équipes de Tokyo et Berlin puissent surveiller ensemble la première cohorte canari.",
        [AiTranslateLanguage.Spanish] = "Movimos la ventana de lanzamiento al martes a las 09:00 UTC para que los equipos de Tokio y Berlín puedan supervisar juntos el primer grupo canario.",
        [AiTranslateLanguage.Japanese] = "東京とベルリンのチームが最初のカナリアコホートを一緒に監視できるよう、リリース時間を火曜日の09:00 UTCに変更しました。",
        [AiTranslateLanguage.Portuguese] = "Movemos a janela de lançamento para terça-feira às 09:00 UTC para que as equipes de Tóquio e Berlim possam monitorar juntas o primeiro grupo canário.",
    };

    private readonly State<AiTranslateLanguage?> _selectedLang = new((AiTranslateLanguage?)null);
    private readonly State<AiTranslateState> _state = new(AiTranslateState.Original);
    private readonly State<string> _streamed = new("");
    private readonly Dictionary<AiTranslateLanguage, string> _cache = new();

    private IDisposable? _timer;

    public string? Text { get; set; }
    public AiTranslateLanguage SourceLanguage { get; set; } = AiTranslateLanguage.English;
    public IReadOnlyList<AiTranslateLanguage>? Languages { get; set; }
    public IReadOnlyDictionary<AiTranslateLanguage, string>? Translations { get; set; }
    public string AuthorName { get; set; } = "Kenji Sato";
    public string AuthorRole { get; set; } = "Release Lead";
    public string Timestamp { get; set; } = "14:22";
    public string ModelName { get; set; } = "Arc Translate · Sonnet";
    public Action<AiTranslateLanguage, bool>? OnLanguageChanged { get; set; }
    public Action<AiTranslateLanguage, string>? OnTranslated { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void SelectLanguage(AiTranslateLanguage target)
    {
        StopTimer();
        if (target == SourceLanguage)
        {
            _selectedLang.Value = null;
            _state.Value = AiTranslateState.Original;
            _streamed.Value = "";
            OnLanguageChanged?.Invoke(SourceLanguage, true);
            return;
        }

        _selectedLang.Value = target;
        OnLanguageChanged?.Invoke(target, false);

        if (_cache.TryGetValue(target, out var cached))
        {
            _streamed.Value = cached;
            _state.Value = AiTranslateState.Translated;
            return;
        }

        string fullText = ResolveTranslation(target);
        _state.Value = AiTranslateState.Translating;
        _streamed.Value = "";

        if (Root?.Clock is not { } clock || ArcThemeManager.MotionLevel == ArcMotionLevel.Off)
        {
            _cache[target] = fullText;
            _streamed.Value = fullText;
            _state.Value = AiTranslateState.Translated;
            OnTranslated?.Invoke(target, fullText);
            return;
        }

        int pos = 0;
        int step = Math.Max(4, fullText.Length / 14);
        void ScheduleChunk()
        {
            _timer = clock.Schedule(ChunkInterval, () =>
            {
                _timer = null;
                if (!IsMounted) return;
                pos = Math.Min(fullText.Length, pos + step);
                _streamed.Value = fullText.Substring(0, pos);
                if (pos >= fullText.Length)
                {
                    _cache[target] = fullText;
                    _state.Value = AiTranslateState.Translated;
                    OnTranslated?.Invoke(target, fullText);
                }
                else
                {
                    ScheduleChunk();
                }
            });
        }

        ScheduleChunk();
    }

    private string ResolveTranslation(AiTranslateLanguage target)
    {
        if (Translations is not null && Translations.TryGetValue(target, out var custom)) return custom;
        if (s_defaultTranslations.TryGetValue(target, out var fallback)) return fallback;
        return Text ?? s_defaultTranslations[AiTranslateLanguage.English];
    }

    protected override Node Build()
    {
        string original = Text ?? s_defaultTranslations[SourceLanguage];
        var langs = Languages is { Count: > 0 } l ? l : s_defaultLanguages;
        var selected = _selectedLang.Value;
        var state = _state.Value;
        string streamed = _streamed.Value;

        string initials = InitialsFor(AuthorName);

        // Author byline & detected language chip
        var header = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2.5 min-w-0",
                    Children =
                    [
                        new Span(initials)
                        {
                            Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-pill bg-accent-subtle text-xs font-semibold text-accent",
                        },
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-1.5",
                                    Children =
                                    [
                                        new UIText(AuthorName) { Class = "text-xs font-semibold text-foreground" },
                                        new UIText(Timestamp) { Class = "text-[11px] text-muted" },
                                    ],
                                },
                                new UIText(AuthorRole) { Class = "text-[11px] text-muted" },
                            ],
                        },
                    ],
                },
                new Span
                {
                    Class = "inline-flex items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted px-2 py-0.5 text-[11px] font-medium text-secondary",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.Languages, "size-3 text-muted"),
                        new UIText(LanguageName(selected ?? SourceLanguage)),
                    ],
                },
            ],
        };

        // Paragraph body (original or streaming/translated)
        Node bodyText = state switch
        {
            AiTranslateState.Translating => new Div
            {
                Class = "flex flex-col gap-1",
                Children =
                [
                    new UIText(streamed + " ▍") { Class = "text-sm leading-relaxed text-foreground" },
                    new UIText(original) { Class = "text-xs leading-relaxed text-muted opacity-45" },
                ],
            },
            AiTranslateState.Translated => new UIText(streamed) { Class = "text-sm leading-relaxed text-foreground" },
            _ => new UIText(original) { Class = "text-sm leading-relaxed text-foreground" },
        };

        // Language picker pills
        var langButtons = new NodeList(langs.Count);
        for (int i = 0; i < langs.Count; i++)
        {
            var lang = langs[i];
            if (lang == SourceLanguage) continue;
            bool active = selected == lang;
            var btn = new UIButton(LanguageName(lang))
            {
                Key = lang.ToString(),
                Class = ArcSpecialAiParts.Cn(
                    "rounded-pill border px-2.5 py-1 text-[11px] font-medium transition-colors cursor-pointer",
                    active
                        ? "border-accent bg-accent-subtle text-accent"
                        : "border-border-subtle bg-surface-muted/50 text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => SelectLanguage(lang),
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-ai-translate-lang";
            langButtons.Add(btn);
        }

        if (selected.HasValue)
        {
            var origBtn = new UIButton("Show original")
            {
                Class = "rounded-pill border border-border bg-surface px-2.5 py-1 text-[11px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer",
                OnClick = _ => SelectLanguage(SourceLanguage),
            };
            origBtn.Attributes["type"] = "button";
            origBtn.Attributes["data-slot"] = "arc-ai-translate-original";
            langButtons.Add(origBtn);
        }

        string statusLine = state switch
        {
            AiTranslateState.Translating => FormattableString.Invariant($"Translating to {LanguageName(selected ?? SourceLanguage)}..."),
            AiTranslateState.Translated => FormattableString.Invariant($"Translated from {LanguageName(SourceLanguage)} · {ModelName}"),
            _ => FormattableString.Invariant($"Detected {LanguageName(SourceLanguage)} · Select a language to translate"),
        };

        return ArcSpecialAiParts.Style(
            new Div
            {
                Children =
                [
                    header,
                    new Div { Class = "py-1", Children = [bodyText] },
                    new Div { Class = "flex flex-wrap items-center gap-1.5 border-t border-border-subtle pt-3", Children = langButtons },
                    new Div
                    {
                        Class = "flex items-center gap-1.5 text-[11px] text-muted",
                        Children =
                        [
                            ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, ArcSpecialAiParts.Cn("size-3 text-accent", state == AiTranslateState.Translating ? "arc-ai-pulse" : null)),
                            new UIText(statusLine),
                        ],
                    },
                ],
            },
            "arc-ai-translate",
            "flex w-full flex-col gap-2.5 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground",
            Class,
            Rest);
    }

    private static string LanguageName(AiTranslateLanguage lang) => lang switch
    {
        AiTranslateLanguage.English => "English",
        AiTranslateLanguage.German => "Deutsch",
        AiTranslateLanguage.French => "Français",
        AiTranslateLanguage.Spanish => "Español",
        AiTranslateLanguage.Japanese => "日本語",
        AiTranslateLanguage.Portuguese => "Português",
        _ => "English",
    };

    private static string InitialsFor(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "AI";
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1) return parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpperInvariant();
        return string.Concat(char.ToUpperInvariant(parts[0][0]), char.ToUpperInvariant(parts[^1][0]));
    }
}
