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

/// <summary>Semantic kind of a field inside <see cref="SmartFormFill"/>.</summary>
public enum SmartFormFillFieldKind
{
    Text,
    Email,
    Phone,
    Url,
    Company,
}

/// <summary>Execution phase of <see cref="SmartFormFill"/>.</summary>
public enum SmartFormFillPhase
{
    Idle,
    Filling,
    Filled,
    Saved,
}

/// <summary>Field schema entry for <see cref="SmartFormFill"/>.</summary>
public sealed record SmartFormFillField(
    string Id,
    string Label,
    SmartFormFillFieldKind Kind = SmartFormFillFieldKind.Text,
    string? Placeholder = null,
    bool FullSpan = false);

/// <summary>Extracted field value with confidence score and optional review note.</summary>
public sealed record SmartFormFillValue(
    string Value,
    double Confidence,
    string? Note = null);

/// <summary>Preset unstructured text snippet users can load into <see cref="SmartFormFill"/>.</summary>
public sealed record SmartFormFillSample(
    string Id,
    string Label,
    string Text,
    IReadOnlyDictionary<string, SmartFormFillValue> Extracted);

/// <summary>
/// AI unstructured-text form filler with sample paste chips, sequential field population,
/// confidence review badges, undo snapshot restoration, and form submission.
/// </summary>
public sealed partial class SmartFormFill : Component
{
    private static readonly SmartFormFillField[] s_defaultFields =
    [
        new("name", "Name", SmartFormFillFieldKind.Text, "Full name"),
        new("title", "Job title", SmartFormFillFieldKind.Text, "Role"),
        new("company", "Company", SmartFormFillFieldKind.Company, "Company name", FullSpan: true),
        new("email", "Email", SmartFormFillFieldKind.Email, "name@company.com"),
        new("phone", "Phone", SmartFormFillFieldKind.Phone, "+1 555 000 0000"),
        new("address", "Address", SmartFormFillFieldKind.Text, "Street, city", FullSpan: true),
    ];

    private static readonly SmartFormFillSample[] s_defaultSamples =
    [
        new(
            "sig",
            "Email signature",
            "Jordan Alvarez — Staff Product Engineer at Northwind Labs\njordan.alvarez@northwind.io | +1 (415) 555-0194\n548 Market St, San Francisco, CA",
            new Dictionary<string, SmartFormFillValue>(StringComparer.Ordinal)
            {
                ["name"] = new("Jordan Alvarez", 0.99),
                ["title"] = new("Staff Product Engineer", 0.96),
                ["company"] = new("Northwind Labs", 0.98),
                ["email"] = new("jordan.alvarez@northwind.io", 0.99),
                ["phone"] = new("+1 (415) 555-0194", 0.94),
                ["address"] = new("548 Market St, San Francisco, CA", 0.72, "Verify suite or postal code"),
            }),
        new(
            "note",
            "CRM handoff note",
            "Intro from Hana Sato, VP of Operations @ Kestrel Cloud. Best email: hana@kestrel.cloud, direct line 212-555-0138, NYC office (350 Hudson St).",
            new Dictionary<string, SmartFormFillValue>(StringComparer.Ordinal)
            {
                ["name"] = new("Hana Sato", 0.98),
                ["title"] = new("VP of Operations", 0.95),
                ["company"] = new("Kestrel Cloud", 0.97),
                ["email"] = new("hana@kestrel.cloud", 0.99),
                ["phone"] = new("+1 (212) 555-0138", 0.88),
                ["address"] = new("350 Hudson St, New York, NY", 0.68, "Inferred state from NYC"),
            }),
    ];

    private readonly State<string> _sourceText = new(s_defaultSamples[0].Text);
    private readonly State<SmartFormFillPhase> _phase = new(SmartFormFillPhase.Idle);
    private readonly State<Dictionary<string, string>> _values = new(() => new Dictionary<string, string>(StringComparer.Ordinal));
    private readonly State<Dictionary<string, SmartFormFillValue>> _meta = new(() => new Dictionary<string, SmartFormFillValue>(StringComparer.Ordinal));
    private readonly State<Dictionary<string, string>?> _undoSnapshot = new((Dictionary<string, string>?)null);
    private IDisposable? _timer;

    public string Title { get; set; } = "New contact";
    public string Description { get; set; } = "Paste an email signature or note to extract structured fields.";
    public IReadOnlyList<SmartFormFillField>? Fields { get; set; }
    public IReadOnlyList<SmartFormFillSample>? Samples { get; set; }
    public double ReviewThreshold { get; set; } = 0.80;
    public string SubmitLabel { get; set; } = "Save contact";
    public Func<string, IReadOnlyDictionary<string, SmartFormFillValue>>? Extractor { get; set; }
    public Action<IReadOnlyDictionary<string, string>>? OnSubmitted { get; set; }
    public Action<IReadOnlyDictionary<string, string>>? OnFilled { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        var fields = Fields ?? s_defaultFields;
        var samples = Samples ?? s_defaultSamples;
        var phase = _phase.Value;
        var values = _values.Value;
        var meta = _meta.Value;
        bool canUndo = _undoSnapshot.Value is not null;

        int reviewCount = 0;
        foreach (var kv in meta)
        {
            if (kv.Value.Confidence < ReviewThreshold) reviewCount++;
        }

        var sampleRow = new Div { Class = "flex flex-wrap items-center gap-1.5" };
        sampleRow.Attributes["data-slot"] = "arc-smart-form-fill-samples";
        for (int i = 0; i < samples.Count; i++)
        {
            var sample = samples[i];
            var btn = new UIButton
            {
                Class = "inline-flex items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted/60 px-2.5 py-1 text-[11px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
                OnClick = _ =>
                {
                    _sourceText.Value = sample.Text;
                    StartFill(fields, sample.Extracted);
                },
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.FileText, "size-3 shrink-0"), new UIText(sample.Label)],
            };
            btn.Attributes["type"] = "button";
            sampleRow.Children.Add(btn);
        }

        var sourceBox = new TextArea
        {
            Value = _sourceText.Value,
            Placeholder = "Paste a signature, message, or note...",
            Class = "min-h-[68px] w-full rounded-control border border-border bg-surface-muted/40 p-2.5 text-xs leading-relaxed text-foreground placeholder:text-muted outline-none focus:border-accent",
            OnInput = e => _sourceText.Value = e.Value,
        };
        sourceBox.Attributes["data-slot"] = "arc-smart-form-fill-source";

        var fillBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1.5 rounded-control bg-accent px-3 py-1.5 text-xs font-medium text-accent-foreground hover:bg-accent-strong transition-colors cursor-pointer",
            OnClick = _ => StartFill(fields, ResolveExtraction(_sourceText.Peek(), samples)),
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, ArcSpecialAiParts.Cn("size-3.5 shrink-0", phase == SmartFormFillPhase.Filling ? "arc-ai-pulse" : null)),
                new UIText(phase == SmartFormFillPhase.Filling ? "Filling..." : "Extract & fill"),
            ],
        };
        fillBtn.Attributes["type"] = "button";
        fillBtn.Attributes["data-slot"] = "arc-smart-form-fill-extract";

        var undoBtn = new UIButton
        {
            Class = ArcSpecialAiParts.Cn(
                "inline-flex items-center gap-1 rounded-control border border-border-subtle px-2.5 py-1.5 text-xs font-medium transition-colors",
                canUndo ? "text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer" : "text-muted opacity-45 pointer-events-none"),
            OnClick = _ => UndoFill(),
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3 shrink-0"), new UIText("Undo")],
        };
        undoBtn.Attributes["type"] = "button";
        undoBtn.Attributes["data-slot"] = "arc-smart-form-fill-undo";

        var grid = new Div { Class = "grid grid-cols-2 gap-2.5" };
        grid.Attributes["data-slot"] = "arc-smart-form-fill-fields";
        for (int i = 0; i < fields.Count; i++)
        {
            var field = fields[i];
            values.TryGetValue(field.Id, out var val);
            val ??= "";
            meta.TryGetValue(field.Id, out var info);
            bool needsReview = info is not null && info.Confidence < ReviewThreshold;

            var labelRow = new Div
            {
                Class = "flex items-center justify-between gap-1.5",
                Children = [new UIText(field.Label) { Class = "text-[11px] font-medium text-secondary" }],
            };
            if (needsReview)
            {
                var confirmChip = new UIButton
                {
                    Class = "inline-flex items-center gap-1 rounded-pill bg-warning-subtle px-1.5 py-0.5 text-[10px] font-medium text-warning cursor-pointer",
                    OnClick = _ => ConfirmField(field.Id),
                    Children = [ArcSpecialAiParts.Glyph(ArcIcons.CircleAlert, "size-2.5 shrink-0"), new UIText("Review")],
                };
                confirmChip.Attributes["type"] = "button";
                labelRow.Children.Add(confirmChip);
            }

            var input = new UIInput
            {
                Value = val,
                Placeholder = field.Placeholder,
                Class = ArcSpecialAiParts.Cn(
                    "w-full min-w-0 rounded-control border bg-surface px-2.5 py-1.5 text-xs text-foreground placeholder:text-muted outline-none focus:border-accent",
                    needsReview ? "border-warning" : "border-border"),
                OnInput = e => UpdateFieldValue(field.Id, e.Value),
            };
            input.Attributes["data-slot"] = "arc-smart-form-fill-field-" + field.Id;

            var fieldCol = new Div
            {
                Class = ArcSpecialAiParts.Cn("flex flex-col gap-1", field.FullSpan ? "col-span-2" : "col-span-1"),
                Children = [labelRow, input],
            };
            if (needsReview && !string.IsNullOrEmpty(info?.Note))
            {
                fieldCol.Children.Add(new UIText(info.Note) { Class = "text-[10px] text-warning" });
            }
            grid.Children.Add(fieldCol);
        }

        string statusText = phase switch
        {
            SmartFormFillPhase.Filling => "Populating fields...",
            SmartFormFillPhase.Saved => "Contact saved",
            SmartFormFillPhase.Filled when reviewCount > 0 => FormattableString.Invariant($"{reviewCount} field needs review"),
            SmartFormFillPhase.Filled => "All fields verified",
            _ => "Ready to extract",
        };

        var submitBtn = new UIButton
        {
            Class = ArcSpecialAiParts.Cn(
                "inline-flex items-center gap-1.5 rounded-control px-3.5 py-1.5 text-xs font-medium transition-colors cursor-pointer",
                phase == SmartFormFillPhase.Saved
                    ? "bg-success-subtle text-success"
                    : "bg-foreground text-surface hover:opacity-90"),
            OnClick = _ =>
            {
                _phase.Value = SmartFormFillPhase.Saved;
                OnSubmitted?.Invoke(new Dictionary<string, string>(_values.Peek(), StringComparer.Ordinal));
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(phase == SmartFormFillPhase.Saved ? ArcIcons.Check : ArcIcons.ArrowRight, "size-3.5 shrink-0"),
                new UIText(phase == SmartFormFillPhase.Saved ? "Saved" : SubmitLabel),
            ],
        };
        submitBtn.Attributes["type"] = "button";
        submitBtn.Attributes["data-slot"] = "arc-smart-form-fill-submit";

        var footer = new Div
        {
            Class = "flex items-center justify-between gap-2 border-t border-border-subtle pt-3",
            Children =
            [
                new UIText(statusText)
                {
                    Class = ArcSpecialAiParts.Cn(
                        "text-[11px] font-medium",
                        phase == SmartFormFillPhase.Saved ? "text-success" : reviewCount > 0 ? "text-warning" : "text-muted"),
                },
                submitBtn,
            ],
        };

        return ArcSpecialAiParts.Style(
            new Div
            {
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5",
                        Children =
                        [
                            new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                            new UIText(Description) { Class = "text-xs text-muted" },
                        ],
                    },
                    sampleRow,
                    sourceBox,
                    new Div { Class = "flex items-center gap-2", Children = [fillBtn, undoBtn] },
                    grid,
                    footer,
                ],
            },
            "arc-smart-form-fill",
            "flex w-full max-w-[500px] flex-col gap-3 rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private void StartFill(IReadOnlyList<SmartFormFillField> fields, IReadOnlyDictionary<string, SmartFormFillValue> extracted)
    {
        _timer?.Dispose();
        _timer = null;
        _undoSnapshot.Value = new Dictionary<string, string>(_values.Peek(), StringComparer.Ordinal);

        var clock = Root?.Clock;
        if (clock is null || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            var nextVals = new Dictionary<string, string>(_values.Peek(), StringComparer.Ordinal);
            var nextMeta = new Dictionary<string, SmartFormFillValue>(StringComparer.Ordinal);
            foreach (var kv in extracted)
            {
                nextVals[kv.Key] = kv.Value.Value;
                nextMeta[kv.Key] = kv.Value;
            }
            _values.Value = nextVals;
            _meta.Value = nextMeta;
            _phase.Value = SmartFormFillPhase.Filled;
            OnFilled?.Invoke(nextVals);
            return;
        }

        _phase.Value = SmartFormFillPhase.Filling;
        int idx = 0;

        void Step()
        {
            if (idx >= fields.Count)
            {
                _phase.Value = SmartFormFillPhase.Filled;
                _timer = null;
                OnFilled?.Invoke(new Dictionary<string, string>(_values.Peek(), StringComparer.Ordinal));
                return;
            }

            string id = fields[idx++].Id;
            if (extracted.TryGetValue(id, out var entry))
            {
                var nextVals = new Dictionary<string, string>(_values.Peek(), StringComparer.Ordinal) { [id] = entry.Value };
                var nextMeta = new Dictionary<string, SmartFormFillValue>(_meta.Peek(), StringComparer.Ordinal) { [id] = entry };
                _values.Value = nextVals;
                _meta.Value = nextMeta;
            }
            _timer = clock.Schedule(TimeSpan.FromMilliseconds(95), Step);
        }

        _timer = clock.Schedule(TimeSpan.FromMilliseconds(95), Step);
    }

    private void UndoFill()
    {
        var snap = _undoSnapshot.Peek();
        if (snap is null) return;
        _values.Value = snap;
        _meta.Value = new Dictionary<string, SmartFormFillValue>(StringComparer.Ordinal);
        _undoSnapshot.Value = null;
        _phase.Value = SmartFormFillPhase.Idle;
    }

    private void UpdateFieldValue(string id, string value)
    {
        var nextVals = new Dictionary<string, string>(_values.Peek(), StringComparer.Ordinal) { [id] = value };
        _values.Value = nextVals;
        ConfirmField(id);
    }

    private void ConfirmField(string id)
    {
        var current = _meta.Peek();
        if (!current.ContainsKey(id)) return;
        var next = new Dictionary<string, SmartFormFillValue>(current, StringComparer.Ordinal);
        next.Remove(id);
        _meta.Value = next;
    }

    private IReadOnlyDictionary<string, SmartFormFillValue> ResolveExtraction(string text, IReadOnlyList<SmartFormFillSample> samples)
    {
        if (Extractor is not null) return Extractor(text);
        for (int i = 0; i < samples.Count; i++)
        {
            if (string.Equals(samples[i].Text.Trim(), text.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return samples[i].Extracted;
            }
        }
        return samples.Count > 0 ? samples[0].Extracted : new Dictionary<string, SmartFormFillValue>(StringComparer.Ordinal);
    }
}
