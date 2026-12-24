using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using ArcTextarea = AwA.Arc.Textarea;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Environment variables matrix across Dev/Staging/Production switches with secret reveal, inline add, .env paste import, and redeploy banner.</summary>
public sealed partial class EnvVariables : Component
{
    public sealed record EnvEntry(string Id, string Key, string Value, bool Dev, bool Staging, bool Prod, bool Secret = true);

    private readonly State<List<EnvEntry>> _entries = new(DefaultEntries());
    private readonly State<HashSet<string>> _revealedIds = new(new HashSet<string>(StringComparer.Ordinal));
    private readonly State<string> _newKey = new("");
    private readonly State<string> _newValue = new("");
    private readonly State<bool> _showImport = new(false);
    private readonly State<string> _importText = new("REDIS_URL=redis://cache.internal:6379\nLOG_LEVEL=info");
    private readonly State<string?> _importError = new((string?)null);
    private readonly State<bool> _dirty = new(false);
    private readonly State<string?> _status = new((string?)null);
    private int _seq = 5;

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static List<EnvEntry> DefaultEntries() =>
    [
        new("e1", "DATABASE_URL", "postgres://app:s3cr3t@db.internal/arc", true, true, true, true),
        new("e2", "STRIPE_WEBHOOK_SECRET", "whsec_94f2a8c4e1b7d603", false, true, true, true),
        new("e3", "PUBLIC_API_ORIGIN", "https://api.awaui.com", true, true, true, false),
        new("e4", "ENABLE_CANARY_FLAGS", "true", true, true, false, false),
    ];

    protected override Node Build()
    {
        var entries = _entries.Value;
        var revealed = _revealedIds.Value;
        bool dirty = _dirty.Value;

        var header = BlockParts.HeaderBar(
            "Environment variables",
            entries.Count.ToString(CultureInfo.InvariantCulture) + " keys configured across Development, Staging, and Production",
            new ArcButton
            {
                Variant = ButtonVariant.Secondary,
                Size = ControlSize.Small,
                OnClick = _ => _showImport.Value = !_showImport.Value,
                Children = [BlockParts.Glyph(ArcIcons.ClipboardPaste, "size-3.5"), new UIText(_showImport.Value ? "Close .env import" : "Import .env")],
            },
            ArcIcons.Terminal);

        var body = new NodeList { header };

        if (dirty)
        {
            body.Add(new Div
            {
                Class = "flex items-center justify-between gap-3 border-b border-border-subtle bg-warning-subtle/40 px-5 py-3 flex-wrap",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 text-xs font-medium text-warning",
                        Children = [BlockParts.Glyph(ArcIcons.TriangleAlert, "size-4"), new UIText("Environment changes pending — redeploy to apply new values.")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Small,
                        OnClick = _ =>
                        {
                            _dirty.Value = false;
                            _status.Value = "Triggered zero-downtime redeploy with updated env snapshot";
                        },
                        Children = [BlockParts.Glyph(ArcIcons.RefreshCw, "size-3.5"), new UIText("Redeploy now")],
                    },
                ],
            });
        }

        if (_showImport.Value)
        {
            body.Add(new Div
            {
                Class = "flex flex-col gap-2.5 border-b border-border-subtle bg-surface-muted/40 p-5",
                Children =
                [
                    AppBlockHelpers.FieldLabel("Paste .env lines (KEY=VALUE)", new ArcTextarea
                    {
                        Value = _importText.Value,
                        ValueChanged = v => { _importText.Value = v; _importError.Value = null; },
                        Invalid = !string.IsNullOrEmpty(_importError.Value),
                        Rows = 3,
                        Class = "font-mono text-xs",
                    }, error: _importError.Value),
                    new Div
                    {
                        Class = "flex justify-end gap-2",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ => ImportEnvText(),
                                Children = [new UIText("Import variables")],
                            },
                        ],
                    },
                ],
            });
        }

        // Quick inline add row
        body.Add(new Div
        {
            Class = "flex items-end gap-2 border-b border-border-subtle px-5 py-3.5 flex-wrap",
            Children =
            [
                new Div
                {
                    Class = "flex-1 min-w-[160px]",
                    Children =
                    [
                        AppBlockHelpers.FieldLabel("Key", new ArcInput
                        {
                            Value = _newKey.Value,
                            ValueChanged = v => _newKey.Value = v,
                            Placeholder = "NEW_API_KEY",
                            Size = ControlSize.Small,
                            Class = "font-mono",
                        }),
                    ],
                },
                new Div
                {
                    Class = "flex-1 min-w-[180px]",
                    Children =
                    [
                        AppBlockHelpers.FieldLabel("Value", new ArcInput
                        {
                            Value = _newValue.Value,
                            ValueChanged = v => _newValue.Value = v,
                            Placeholder = "value",
                            Size = ControlSize.Small,
                            Class = "font-mono",
                        }),
                    ],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    Size = ControlSize.Small,
                    OnClick = _ => AddSingle(),
                    Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3.5"), new UIText("Add")],
                },
            ],
        });

        // Matrix rows
        var rows = new NodeList();
        foreach (var entry in entries)
        {
            string eid = entry.Id;
            bool isRevealed = !entry.Secret || revealed.Contains(eid);
            string displayVal = isRevealed ? entry.Value : "••••••••••••••••";

            rows.Add(new Div
            {
                Class = "flex items-center justify-between gap-4 border-b border-border-subtle px-5 py-3 last:border-b-0 flex-wrap",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5 min-w-[200px] flex-1",
                        Children =
                        [
                            new Span { Class = "font-mono text-xs font-semibold text-foreground", Children = [new UIText(entry.Key)] },
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    new Span { Class = "font-mono text-xs text-secondary truncate max-w-[260px]", Children = [new UIText(displayVal)] },
                                    entry.Secret
                                        ? new ArcButton
                                        {
                                            Key = "eye-" + eid,
                                            Variant = ButtonVariant.Ghost,
                                            Size = ControlSize.Small,
                                            OnClick = _ =>
                                            {
                                                var next = new HashSet<string>(revealed, StringComparer.Ordinal);
                                                if (!next.Add(eid)) next.Remove(eid);
                                                _revealedIds.Value = next;
                                            },
                                            Rest = new AttributeDictionary { ["aria-label"] = (isRevealed ? "Hide " : "Reveal ") + entry.Key },
                                            Children = [BlockParts.Glyph(isRevealed ? ArcIcons.EyeOff : ArcIcons.Eye, "size-3.5")],
                                        }
                                        : new Span(),
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-4 flex-wrap",
                        Children =
                        [
                            new Switch { Key = "dev-" + eid, Checked = entry.Dev, CheckedChanged = v => ToggleEnv(eid, dev: v), Label = "Dev" },
                            new Switch { Key = "stg-" + eid, Checked = entry.Staging, CheckedChanged = v => ToggleEnv(eid, staging: v), Label = "Staging" },
                            new Switch { Key = "prd-" + eid, Checked = entry.Prod, CheckedChanged = v => ToggleEnv(eid, prod: v), Label = "Prod" },
                            new ArcButton
                            {
                                Key = "del-" + eid,
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _entries.Value = entries.Where(x => !string.Equals(x.Id, eid, StringComparison.Ordinal)).ToList();
                                    _dirty.Value = true;
                                    _status.Value = "Removed " + entry.Key;
                                },
                                Rest = new AttributeDictionary { ["aria-label"] = "Delete " + entry.Key },
                                Children = [BlockParts.Glyph(ArcIcons.Trash2, "size-3.5 text-danger")],
                            },
                        ],
                    },
                ],
            });
        }

        body.Add(new Div { Class = "flex flex-col", Children = rows });

        if (!string.IsNullOrEmpty(_status.Value))
        {
            body.Add(new Div
            {
                Class = "border-t border-border-subtle bg-surface-muted/30 px-5 py-2.5 text-xs text-secondary",
                Children = [new UIText(_status.Value)],
            });
        }

        body.Add(new BlockAnnouncer { Message = _status.Value });

        return BlockParts.Shell("arc-block-env-variables", Class, Rest, body);
    }

    private void ToggleEnv(string eid, bool? dev = null, bool? staging = null, bool? prod = null)
    {
        _entries.Value = _entries.Value.Select(e =>
            string.Equals(e.Id, eid, StringComparison.Ordinal)
                ? e with { Dev = dev ?? e.Dev, Staging = staging ?? e.Staging, Prod = prod ?? e.Prod }
                : e).ToList();
        _dirty.Value = true;
    }

    private void AddSingle()
    {
        string k = _newKey.Value.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(k)) return;
        int id = ++_seq;
        var next = new List<EnvEntry>(_entries.Value)
        {
            new("e" + id.ToString(CultureInfo.InvariantCulture), k, _newValue.Value, true, true, false, true),
        };
        _entries.Value = next;
        _newKey.Value = "";
        _newValue.Value = "";
        _dirty.Value = true;
        _status.Value = "Added " + k;
    }

    private void ImportEnvText()
    {
        string[] lines = _importText.Value.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        var next = new List<EnvEntry>(_entries.Value);
        int added = 0;
        foreach (string raw in lines)
        {
            string trimmed = raw.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('#')) continue;
            if (trimmed.StartsWith("export ", StringComparison.Ordinal))
            {
                trimmed = trimmed["export ".Length..].TrimStart();
            }
            int eq = trimmed.IndexOf('=', StringComparison.Ordinal);
            if (eq <= 0) continue;
            string k = trimmed[..eq].Trim();
            string v = trimmed[(eq + 1)..].Trim();
            if (string.IsNullOrEmpty(k)) continue;
            int id = ++_seq;
            next.Add(new("e" + id.ToString(CultureInfo.InvariantCulture), k, v, true, true, true, true));
            added++;
        }
        if (added == 0)
        {
            _importError.Value = "No valid KEY=VALUE lines found (comment lines starting with # are ignored).";
            return;
        }
        _importError.Value = null;
        _entries.Value = next;
        _showImport.Value = false;
        _dirty.Value = true;
        _status.Value = "Imported " + added.ToString(CultureInfo.InvariantCulture) + " variable(s) from .env";
    }
}
