using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Selectable image generation model option.</summary>
public sealed record ImageGenerationModel(string Id, string Name, string? Detail = null);

/// <summary>Selectable aspect ratio option.</summary>
public sealed record ImageGenerationAspect(string Id, string Label, float Ratio);

/// <summary>Generated artwork variant displayed in <see cref="ImageGeneration"/>.</summary>
public sealed record ImageGenerationImage(
    string Id,
    string Prompt,
    string ModelName,
    string AspectLabel,
    int Seed,
    bool IsUpscaled = false);

/// <summary>
/// AI image generation studio card with prompt composer, suggestion chips, model &amp; aspect selectors,
/// procedural vector artwork preview with progressive diffusion reveal, variation gallery, and upscale/download actions.
/// </summary>
public sealed partial class ImageGeneration : Component
{
    private static readonly IReadOnlyList<ImageGenerationModel> s_defaultModels =
    [
        new("flux-pro", "Flux 1.1 Pro", "Fast · Sharp"),
        new("gpt-image", "GPT Image 1", "Photoreal"),
        new("imagen-4", "Imagen 4", "Editorial"),
    ];

    private static readonly IReadOnlyList<ImageGenerationAspect> s_defaultAspects =
    [
        new("16:9", "16:9", 16f / 9f),
        new("4:3", "4:3", 4f / 3f),
        new("1:1", "1:1", 1f),
        new("3:4", "3:4", 3f / 4f),
    ];

    private static readonly IReadOnlyList<string> s_defaultSuggestions =
    [
        "Minimalist ceramic vase in warm morning studio light",
        "Glass conservatory at dusk with mist and botanical silhouettes",
        "Architectural concrete courtyard with geometric sunlight",
    ];

    private readonly State<string> _prompt = new("Minimalist ceramic vase in warm morning studio light");
    private readonly State<string> _selectedModelId = new("flux-pro");
    private readonly State<string> _selectedAspectId = new("16:9");
    private readonly State<bool> _isGenerating = new(false);
    private readonly State<float> _progress = new(1f);
    private readonly State<int> _selectedIndex = new(0);
    private readonly State<int> _revision = new(0);
    private readonly List<ImageGenerationImage> _gallery = new();
    private IDisposable? _timer;
    private bool _initialized;

    /// <summary>Initial prompt text.</summary>
    public string? Prompt { get; set; }

    /// <summary>Prompt input placeholder.</summary>
    public string Placeholder { get; set; } = "Describe the image you want to create...";

    /// <summary>Available models; defaults to 3 built-in models.</summary>
    public IReadOnlyList<ImageGenerationModel>? Models { get; set; }

    /// <summary>Available aspect ratios; defaults to 16:9, 4:3, 1:1, 3:4.</summary>
    public IReadOnlyList<ImageGenerationAspect>? AspectRatios { get; set; }

    /// <summary>Quick prompt suggestion chips.</summary>
    public IReadOnlyList<string>? Suggestions { get; set; }

    /// <summary>Automatically runs an initial generation pass on mount.</summary>
    public bool AutoGenerate { get; set; }

    /// <summary>Invoked when a new set of generated variations completes.</summary>
    public Action<ImageGenerationImage>? OnGenerated { get; set; }

    /// <summary>Invoked when the user selects a variation thumbnail.</summary>
    public Action<ImageGenerationImage>? OnSelectionChanged { get; set; }

    /// <summary>Invoked when the user clicks Download.</summary>
    public Action<ImageGenerationImage>? OnDownloadRequested { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        EnsureSeeded();
        if (AutoGenerate)
        {
            TriggerGenerate();
        }
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private IReadOnlyList<ImageGenerationModel> EffectiveModels => Models is { Count: > 0 } ? Models : s_defaultModels;
    private IReadOnlyList<ImageGenerationAspect> EffectiveAspects => AspectRatios is { Count: > 0 } ? AspectRatios : s_defaultAspects;
    private IReadOnlyList<string> EffectiveSuggestions => Suggestions is { Count: > 0 } ? Suggestions : s_defaultSuggestions;

    private void EnsureSeeded()
    {
        if (_initialized) return;
        _initialized = true;
        if (!string.IsNullOrWhiteSpace(Prompt))
        {
            _prompt.Value = Prompt;
        }
        var models = EffectiveModels;
        var aspects = EffectiveAspects;
        _selectedModelId.Value = models[0].Id;
        _selectedAspectId.Value = aspects[0].Id;
        SeedGallery(_prompt.Peek(), models[0].Name, aspects[0].Label, 101);
    }

    private void PopulateGallery(string prompt, string modelName, string aspectLabel, int baseSeed)
    {
        _gallery.Clear();
        for (int i = 0; i < 4; i++)
        {
            _gallery.Add(new ImageGenerationImage(
                ArcSpecialAiParts.NextId("img"),
                prompt,
                modelName,
                aspectLabel,
                baseSeed + i * 37));
        }
    }

    private void SeedGallery(string prompt, string modelName, string aspectLabel, int baseSeed)
    {
        PopulateGallery(prompt, modelName, aspectLabel, baseSeed);
        _selectedIndex.Value = 0;
        _revision.Value = _revision.Peek() + 1;
    }

    private void TriggerGenerate()
    {
        string prompt = _prompt.Peek().Trim();
        if (prompt.Length == 0) return;

        _timer?.Dispose();
        _timer = null;
        _isGenerating.Value = true;
        _progress.Value = 0.04f;

        string modelName = FindModelName(_selectedModelId.Peek());
        string aspectLabel = FindAspect(_selectedAspectId.Peek()).Label;
        int seed = Math.Abs(HashPrompt(prompt)) % 900 + 100;
        SeedGallery(prompt, modelName, aspectLabel, seed);

        var clock = Root?.Clock;
        if (clock is null)
        {
            _progress.Value = 1f;
            _isGenerating.Value = false;
            OnGenerated?.Invoke(_gallery[0]);
            return;
        }

        void ScheduleStep() => _timer = clock.Schedule(TimeSpan.FromMilliseconds(45), OnTick);

        void OnTick()
        {
            _timer = null;
            if (!IsMounted) return;
            float next = _progress.Peek() + 0.08f;
            if (next >= 1f)
            {
                _progress.Value = 1f;
                _isGenerating.Value = false;
                if (_gallery.Count > 0) OnGenerated?.Invoke(_gallery[0]);
                return;
            }
            _progress.Value = next;
            ScheduleStep();
        }

        ScheduleStep();
    }

    private string FindModelName(string id)
    {
        foreach (var m in EffectiveModels)
        {
            if (string.Equals(m.Id, id, StringComparison.Ordinal)) return m.Name;
        }
        return EffectiveModels[0].Name;
    }

    private ImageGenerationAspect FindAspect(string id)
    {
        foreach (var a in EffectiveAspects)
        {
            if (string.Equals(a.Id, id, StringComparison.Ordinal)) return a;
        }
        return EffectiveAspects[0];
    }

    private static int HashPrompt(string text)
    {
        unchecked
        {
            int h = 17;
            for (int i = 0; i < text.Length; i++)
            {
                h = h * 31 + text[i];
            }
            return h;
        }
    }

    private static void DrawArtwork(DrawingContext dc, Rect rect, int seed, float progress, ArcDesignTokens tokens)
    {
        float w = rect.Width;
        float h = rect.Height;
        Color c1 = ArcSpecialAiParts.SeriesColor(tokens, seed % 6);
        Color c2 = ArcSpecialAiParts.SeriesColor(tokens, (seed + 2) % 6);
        Color c3 = ArcSpecialAiParts.SeriesColor(tokens, (seed + 4) % 6);

        var bgGrad = new LinearGradientBrush(
            new Point(0, 0),
            new Point(w, h),
            [
                new GradientStop(0f, ArcSpecialAiParts.WithAlpha(c1, 0.42f)),
                new GradientStop(0.55f, ArcSpecialAiParts.WithAlpha(c2, 0.34f)),
                new GradientStop(1f, ArcSpecialAiParts.WithAlpha(c3, 0.48f)),
            ]);
        dc.FillRect(rect, bgGrad);

        // Luminous sun / light orb
        float orbX = w * (0.28f + (seed % 5) * 0.11f);
        float orbY = h * (0.26f + ((seed / 3) % 4) * 0.08f);
        float orbR = MathF.Min(w, h) * 0.24f;
        var orbGrad = new RadialGradientBrush(
            new Point(orbX, orbY),
            orbR * 1.4f,
            [
                new GradientStop(0f, ArcSpecialAiParts.WithAlpha(tokens.Surface, 0.92f)),
                new GradientStop(0.5f, ArcSpecialAiParts.WithAlpha(c2, 0.55f)),
                new GradientStop(1f, ArcSpecialAiParts.WithAlpha(c2, 0f)),
            ]);
        dc.FillCircle(new Point(orbX, orbY), orbR * 1.4f, orbGrad);

        // Layered hills / architectural silhouettes
        for (int layer = 0; layer < 3; layer++)
        {
            float baseY = h * (0.56f + layer * 0.13f);
            float amp = h * (0.12f - layer * 0.02f);
            var pb = new PathBuilder();
            pb.MoveTo(0, h);
            pb.LineTo(0, baseY);
            const int steps = 10;
            for (int i = 1; i <= steps; i++)
            {
                float u = i / (float)steps;
                float y = baseY - MathF.Sin(u * MathF.PI * (1.2f + layer * 0.4f) + seed * 0.37f + layer) * amp;
                pb.LineTo(u * w, y);
            }
            pb.LineTo(w, h).Close();
            Color hill = layer == 0 ? c1 : (layer == 1 ? c2 : c3);
            dc.FillPath(pb.ToPath(), ArcSpecialAiParts.WithAlpha(hill, 0.35f + layer * 0.2f));
        }

        // Progressive diffusion veil below reveal line while generating
        if (progress < 0.999f)
        {
            float revealY = progress * h;
            dc.FillRect(new Rect(0, revealY, w, Math.Max(0, h - revealY)), ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, 0.82f));
            dc.DrawLine(new Point(0, revealY), new Point(w, revealY), tokens.Accent, new Stroke(2f));
        }
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        if (_gallery.Count == 0)
        {
            var defaultModels = EffectiveModels;
            var defaultAspects = EffectiveAspects;
            PopulateGallery(
                !string.IsNullOrWhiteSpace(Prompt) ? Prompt : _prompt.Peek(),
                defaultModels[0].Name,
                defaultAspects[0].Label,
                101);
        }
        string prompt = _prompt.Value;
        string modelId = _selectedModelId.Value;
        string aspectId = _selectedAspectId.Value;
        bool generating = _isGenerating.Value;
        float progress = _progress.Value;
        int selIdx = Math.Clamp(_selectedIndex.Value, 0, Math.Max(0, _gallery.Count - 1));
        _ = _revision.Value;

        var selectedImage = _gallery.Count > 0 ? _gallery[selIdx] : null;
        var activeAspect = FindAspect(aspectId);
        float previewH = Math.Clamp(320f / Math.Max(0.6f, activeAspect.Ratio), 160f, 260f);

        int previewSeed = selectedImage?.Seed ?? 101;
        var previewCanvas = new PaintSurface((dc, rect) =>
        {
            dc.Save();
            dc.ClipRoundRect(new RoundRect(rect, 12f));
            DrawArtwork(dc, rect, previewSeed, progress, tokens);
            dc.Restore();
        })
        {
            Width = 480f,
            Height = previewH,
            Class = "w-full rounded-panel",
        };
        previewCanvas.Attributes["data-slot"] = "arc-image-generation-canvas";

        // Model pills
        var modelPills = new NodeList();
        foreach (var m in EffectiveModels)
        {
            bool active = string.Equals(m.Id, modelId, StringComparison.Ordinal);
            modelPills.Add(new UIButton
            {
                Class = ArcSpecialAiParts.Cn(
                    "inline-flex h-7 items-center gap-1 rounded-pill px-2.5 text-xs font-medium transition-colors cursor-pointer",
                    active
                        ? "bg-accent text-accent-foreground"
                        : "border border-border-subtle bg-surface-muted text-secondary hover:text-foreground"),
                OnClick = _ => _selectedModelId.Value = m.Id,
                Children = [new UIText(m.Name)],
            });
        }

        // Aspect ratio pills
        var aspectPills = new NodeList();
        foreach (var a in EffectiveAspects)
        {
            bool active = string.Equals(a.Id, aspectId, StringComparison.Ordinal);
            aspectPills.Add(new UIButton
            {
                Class = ArcSpecialAiParts.Cn(
                    "inline-flex h-7 items-center rounded-pill px-2 text-[11px] font-medium tabular-nums cursor-pointer",
                    active
                        ? "border border-accent bg-accent-subtle text-accent"
                        : "border border-border-subtle bg-surface-muted text-muted hover:text-foreground"),
                OnClick = _ => _selectedAspectId.Value = a.Id,
                Children = [new UIText(a.Label)],
            });
        }

        var promptInput = new UIInput
        {
            Value = prompt,
            Placeholder = Placeholder,
            Class = "min-w-0 flex-1 bg-transparent text-sm text-foreground placeholder:text-muted outline-none",
            OnInput = e => _prompt.Value = e.Value,
            OnSubmit = _ => TriggerGenerate(),
        };
        promptInput.Attributes["data-slot"] = "arc-image-generation-prompt";

        var generateBtn = new UIButton
        {
            Disabled = generating || string.IsNullOrWhiteSpace(prompt),
            Class = "inline-flex h-9 items-center gap-1.5 rounded-pill bg-accent px-3.5 text-xs font-medium text-accent-foreground disabled:opacity-50 cursor-pointer",
            OnClick = _ => TriggerGenerate(),
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-3.5 shrink-0"),
                new UIText(generating ? FormattableString.Invariant($"{(int)(progress * 100)}%") : "Generate"),
            ],
        };
        generateBtn.Attributes["data-slot"] = "arc-image-generation-generate";

        // Variation thumbnails
        var thumbs = new NodeList();
        for (int i = 0; i < _gallery.Count; i++)
        {
            int idx = i;
            var img = _gallery[i];
            bool isSel = idx == selIdx;
            var thumbCanvas = new PaintSurface((dc, rect) =>
            {
                dc.Save();
                dc.ClipRoundRect(new RoundRect(rect, 8f));
                DrawArtwork(dc, rect, img.Seed, progress, tokens);
                dc.Restore();
            })
            {
                Width = 96f,
                Height = 58f,
                Class = "w-full",
            };
            var thumbBtn = new UIButton
            {
                Class = ArcSpecialAiParts.Cn(
                    "overflow-hidden rounded-control border-2 p-0 transition-all cursor-pointer",
                    isSel ? "border-accent shadow-resting" : "border-transparent opacity-80 hover:opacity-100"),
                OnClick = _ =>
                {
                    _selectedIndex.Value = idx;
                    OnSelectionChanged?.Invoke(img);
                },
                Children = [thumbCanvas],
            };
            thumbBtn.Attributes["data-slot"] = "arc-image-generation-thumb";
            thumbs.Add(thumbBtn);
        }

        // Suggestions
        var suggestionChips = new NodeList();
        foreach (var s in EffectiveSuggestions)
        {
            suggestionChips.Add(new UIButton
            {
                Class = "rounded-pill border border-border-subtle bg-surface-muted px-2.5 py-0.5 text-[11px] text-secondary hover:text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    _prompt.Value = s;
                    TriggerGenerate();
                },
                Children = [new UIText(s)],
            });
        }

        var upscaleBtn = new UIButton
        {
            Disabled = generating || selectedImage is null,
            Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted px-2.5 text-[11px] font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ =>
            {
                if (selectedImage is null) return;
                _gallery[selIdx] = selectedImage with { IsUpscaled = true };
                _revision.Value = _revision.Peek() + 1;
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Zap, "size-3 shrink-0"),
                new UIText(selectedImage?.IsUpscaled == true ? "2x HD" : "Upscale 2x"),
            ],
        };
        upscaleBtn.Attributes["data-slot"] = "arc-image-generation-upscale";

        var downloadBtn = new UIButton
        {
            Disabled = generating || selectedImage is null,
            Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted px-2.5 text-[11px] font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ =>
            {
                if (selectedImage is not null) OnDownloadRequested?.Invoke(selectedImage);
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Image, "size-3 shrink-0"),
                new UIText("Export"),
            ],
        };
        downloadBtn.Attributes["data-slot"] = "arc-image-generation-download";

        var root = new Div
        {
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2 rounded-control border border-border bg-background px-3 py-2",
                    Children = [promptInput, generateBtn],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2",
                    Children =
                    [
                        new Div { Class = "flex flex-wrap items-center gap-1.5", Children = modelPills },
                        new Div { Class = "flex items-center gap-1", Children = aspectPills },
                    ],
                },
                new Div
                {
                    Class = "relative overflow-hidden rounded-panel border border-border-subtle bg-surface-muted",
                    Children = [previewCanvas],
                },
                new Div
                {
                    Class = "grid grid-cols-4 gap-2",
                    Children = thumbs,
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle pt-2.5",
                    Children =
                    [
                        new UIText(selectedImage is not null
                            ? FormattableString.Invariant($"{selectedImage.ModelName} · {selectedImage.AspectLabel} · Seed {selectedImage.Seed}")
                            : "Ready")
                        {
                            Class = "text-[11px] text-muted tabular-nums",
                        },
                        new Div { Class = "flex items-center gap-1.5", Children = [upscaleBtn, downloadBtn] },
                    ],
                },
                new Div { Class = "flex flex-wrap items-center gap-1.5", Children = suggestionChips },
            ],
        };

        return ArcSpecialAiParts.Style(
            root,
            "arc-image-generation",
            "flex w-full max-w-xl flex-col gap-3 rounded-surface border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }
}
