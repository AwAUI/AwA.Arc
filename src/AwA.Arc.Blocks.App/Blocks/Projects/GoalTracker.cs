using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using ArcSelect = AwA.Arc.Select;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>OKR goal tracker: objectives & key results with progress bars + expected-pace marker, owner avatars, confidence badges, and inline check-in editor.</summary>
public sealed partial class GoalTracker : Component
{
    public sealed record KeyResult(
        string Id,
        string Objective,
        string Title,
        string Owner,
        double Current,
        double Target,
        string Unit,
        double ExpectedPaceFraction,
        string Confidence,
        string LatestNote);

    private readonly State<List<KeyResult>> _results = new(DefaultResults());
    private readonly State<string?> _checkInId = new((string?)null);
    private readonly State<string> _draftValue = new("");
    private readonly State<string> _draftNote = new("");
    private readonly State<string> _draftConfidence = new("On track");
    private readonly State<string?> _checkInError = new((string?)null);
    private readonly State<string?> _notice = new((string?)null);

    public string PeriodLabel { get; set; } = "Q3 2026 · Week 7 of 12 (58% elapsed)";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static List<KeyResult> DefaultResults() =>
    [
        new("kr1", "Accelerate developer activation", "First deploy under 5 minutes for new workspaces", "Maya Lin", 72, 85, "%", 0.58, "On track", "CLI starter template cut median setup time to 3m 40s."),
        new("kr2", "Accelerate developer activation", "Weekly active teams using webhooks or API keys", "Sam Okafor", 340, 600, "teams", 0.58, "At risk", "Need stronger quickstart snippets in onboarding."),
        new("kr3", "Harden enterprise reliability", "Maintain p95 API latency below 45ms globally", "Alex Rivera", 41, 45, "ms", 0.58, "On track", "Edge caching rollout lowered EU-West latency by 12ms."),
    ];

    protected override Node Build()
    {
        var results = _results.Value;
        string? editingId = _checkInId.Value;

        double avgProgress = results.Count == 0
            ? 0
            : results.Average(ComputeProgress) * 100.0;

        var header = BlockParts.HeaderBar(
            "Q3 Objectives & Key Results",
            PeriodLabel,
            new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(avgProgress.ToString("0", CultureInfo.InvariantCulture) + "% overall")] },
            ArcIcons.Flag);

        var rows = new NodeList();
        foreach (var grp in results.GroupBy(r => r.Objective, StringComparer.Ordinal))
        {
            rows.Add(new Div
            {
                Class = "border-b border-border-subtle bg-surface-muted/30 px-5 py-2 text-xs font-semibold text-foreground",
                Children = [new UIText(grp.Key)],
            });

            foreach (var kr in grp)
            {
                string kid = kr.Id;
                double frac = ComputeProgress(kr);
                bool lowerBetter = IsLowerBetter(kr);
                bool onPace = frac >= kr.ExpectedPaceFraction - 0.05;
                bool isEditing = string.Equals(editingId, kid, StringComparison.Ordinal);

                var confVariant = kr.Confidence switch
                {
                    "On track" => BadgeVariant.Success,
                    "At risk" => BadgeVariant.Warning,
                    _ => BadgeVariant.Danger,
                };

                // Progress bar with expected pace tick
                string fillPct = (frac * 100.0).ToString("0.##", CultureInfo.InvariantCulture) + "%";
                string pacePct = (Math.Clamp(kr.ExpectedPaceFraction, 0, 1) * 100.0).ToString("0.##", CultureInfo.InvariantCulture) + "%";

                var barFill = new Div { Class = BlockParts.Cn("arc-block-bar h-full rounded-pill", onPace ? "bg-success" : "bg-warning") };
                barFill.Style = "width: " + fillPct;
                var paceMarker = new Div { Class = "absolute top-0 bottom-0 w-0.5 bg-foreground/70" };
                paceMarker.Style = "left: " + pacePct;

                var barTrack = new Div
                {
                    Class = "relative h-2.5 w-full overflow-hidden rounded-pill bg-surface-muted",
                    Children = [barFill, paceMarker],
                };

                var itemChildren = new NodeList
                {
                    new Div
                    {
                        Class = "flex items-start justify-between gap-3 flex-wrap",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2.5 min-w-0",
                                Children =
                                [
                                    new Avatar { Key = "av-" + kid, Name = kr.Owner, Size = ControlSize.Small },
                                    new Div
                                    {
                                        Class = "flex flex-col min-w-0",
                                        Children =
                                        [
                                            new Span { Class = "text-sm font-medium text-foreground", Children = [new UIText(kr.Title)] },
                                            new Span { Class = "text-xs text-secondary", Children = [new UIText(kr.LatestNote)] },
                                        ],
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "flex items-center gap-2 shrink-0",
                                Children =
                                [
                                    new Badge { Key = "cf-" + kid, Variant = confVariant, ShowDot = true, Children = [new UIText(kr.Confidence)] },
                                    new ArcButton
                                    {
                                        Key = "ci-" + kid,
                                        Variant = ButtonVariant.Secondary,
                                        Size = ControlSize.Small,
                                        OnClick = _ =>
                                        {
                                            if (isEditing)
                                            {
                                                _checkInId.Value = null;
                                                _checkInError.Value = null;
                                            }
                                            else
                                            {
                                                _checkInId.Value = kid;
                                                _draftValue.Value = kr.Current.ToString("0.#", CultureInfo.InvariantCulture);
                                                _draftNote.Value = kr.LatestNote;
                                                _draftConfidence.Value = kr.Confidence;
                                                _checkInError.Value = null;
                                            }
                                        },
                                        Children = [new UIText(isEditing ? "Cancel" : "Check in")],
                                    },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-1 pt-2",
                        Children =
                        [
                            barTrack,
                            new Div
                            {
                                Class = "flex items-center justify-between text-[11px] text-muted tabular-nums",
                                Children =
                                [
                                    new UIText(lowerBetter
                                        ? kr.Current.ToString("0.#", CultureInfo.InvariantCulture) + " " + kr.Unit + " (target ≤ " + kr.Target.ToString("0.#", CultureInfo.InvariantCulture) + " " + kr.Unit + " · " + ((int)Math.Round(frac * 100)).ToString(CultureInfo.InvariantCulture) + "%)"
                                        : kr.Current.ToString("0.#", CultureInfo.InvariantCulture) + " / " + kr.Target.ToString("0.#", CultureInfo.InvariantCulture) + " " + kr.Unit + " (" + ((int)Math.Round(frac * 100)).ToString(CultureInfo.InvariantCulture) + "%)"),
                                    new UIText("Expected pace: " + ((int)(kr.ExpectedPaceFraction * 100)).ToString(CultureInfo.InvariantCulture) + "%"),
                                ],
                            },
                        ],
                    },
                };

                if (isEditing)
                {
                    itemChildren.Add(new Div
                    {
                        Class = "mt-3 flex items-end gap-2.5 rounded-panel border border-accent/40 bg-surface-muted/40 p-3 flex-wrap",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-32",
                                Children =
                                [
                                    AppBlockHelpers.FieldLabel("Current (" + kr.Unit + ")", new ArcInput
                                    {
                                        Key = "val-" + kid,
                                        Value = _draftValue.Value,
                                        ValueChanged = v => { _draftValue.Value = v; _checkInError.Value = null; },
                                        OnSubmit = _ => SaveCheckIn(kid),
                                        Invalid = !string.IsNullOrEmpty(_checkInError.Value),
                                        Size = ControlSize.Small,
                                    }, error: _checkInError.Value),
                                ],
                            },
                            new Div
                            {
                                Class = "w-32",
                                Children =
                                [
                                    AppBlockHelpers.FieldLabel("Confidence", new ArcSelect
                                    {
                                        Key = "conf-" + kid,
                                        Value = _draftConfidence.Value,
                                        ValueChanged = v => _draftConfidence.Value = v,
                                        Size = ControlSize.Small,
                                        Options = [new("On track", "On track"), new("At risk", "At risk"), new("Off track", "Off track")],
                                    }),
                                ],
                            },
                            new Div
                            {
                                Class = "flex-1 min-w-[200px]",
                                Children =
                                [
                                    AppBlockHelpers.FieldLabel("Check-in note", new ArcInput
                                    {
                                        Key = "note-" + kid,
                                        Value = _draftNote.Value,
                                        ValueChanged = v => _draftNote.Value = v,
                                        OnSubmit = _ => SaveCheckIn(kid),
                                        Size = ControlSize.Small,
                                    }),
                                ],
                            },
                            new ArcButton
                            {
                                Key = "save-" + kid,
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ => SaveCheckIn(kid),
                                Children = [BlockParts.Glyph(ArcIcons.Check, "size-3.5"), new UIText("Save check-in")],
                            },
                        ],
                    });
                }

                rows.Add(new Div
                {
                    Class = "border-b border-border-subtle px-5 py-4 last:border-b-0",
                    Children = itemChildren,
                });
            }
        }

        return BlockParts.Shell(
            "arc-block-goal-tracker",
            Class,
            Rest,
            [
                header,
                new Div { Class = "flex flex-col", Children = rows },
                new BlockAnnouncer { Message = _notice.Value },
            ]);
    }

    private static bool IsLowerBetter(KeyResult kr)
        => string.Equals(kr.Unit, "ms", StringComparison.OrdinalIgnoreCase);

    private static double ComputeProgress(KeyResult kr)
    {
        if (IsLowerBetter(kr))
        {
            if (kr.Current <= 0 || kr.Current <= kr.Target) return 1.0;
            return Math.Clamp(Math.Max(1, kr.Target) / kr.Current, 0, 1);
        }
        return Math.Clamp(kr.Current / Math.Max(1, kr.Target), 0, 1);
    }

    private void SaveCheckIn(string kid)
    {
        if (!double.TryParse(_draftValue.Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double val) || val < 0)
        {
            _checkInError.Value = "Enter a valid number.";
            return;
        }
        string chosenConfidence = _draftConfidence.Value;
        _results.Value = _results.Value.Select(r =>
        {
            if (!string.Equals(r.Id, kid, StringComparison.Ordinal)) return r;
            return r with { Current = val, LatestNote = _draftNote.Value.Trim(), Confidence = chosenConfidence };
        }).ToList();
        _checkInId.Value = null;
        _checkInError.Value = null;
        _notice.Value = "Saved OKR check-in";
    }
}
