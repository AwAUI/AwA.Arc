using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Rich AI prompt composer with slash command and @mention token chips, attachment upload chips, tool toggles, model/effort picker, character count, and Send/Stop toggle.</summary>
public sealed partial class AiComposer : Component
{
    private sealed record ComposerAttachment(string Id, string Name, string Size, bool Uploaded, int Percent = 100);

    private readonly State<string> _prompt = new("Summarize Q2 launch risks and propose 3 mitigations.");
    private readonly State<string> _modelId = new(AiModelCatalog.DefaultModels[0].Id);
    private readonly State<AiModelEffort> _effort = new(AiModelEffort.Medium);
    private readonly State<bool> _modelMenuOpen = new(false);
    private readonly State<bool> _generating = new(false);
    private readonly State<int> _streamStep = new(0);
    private readonly State<string> _responsePreview = new("");
    private readonly State<bool> _toolWeb = new(true);
    private readonly State<bool> _toolCode = new(true);
    private readonly State<bool> _toolFiles = new(false);
    private readonly State<string> _lastSent = new("");
    private readonly State<int> _revision = new(0);
    private readonly State<string> _announcement = new("");

    private readonly List<string> _tokens = ["/summarize", "@launch-brief"];
    private readonly List<ComposerAttachment> _attachments =
    [
        new("att-1", "Q2-Launch-Checklist.pdf", "412 KB", true, 100),
        new("att-2", "canary-latency.csv", "86 KB", false, 64),
    ];

    private IDisposable? _streamTimer;
    private IDisposable? _uploadTimer;

    public int MaxCharacters { get; set; } = 4000;
    /// <summary>Invoked with the prompt exactly as the person wrote it.</summary>
    public Action<string>? OnSend { get; set; }
    /// <summary>Invoked with the prompt and the enabled tools (<c>Web</c>, <c>Code</c>, <c>Files</c>).</summary>
    public Action<string, IReadOnlyList<string>>? OnSendWithTools { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopStreamTimer();
        StopUploadTimer();
    }

    private void StopStreamTimer()
    {
        _streamTimer?.Dispose();
        _streamTimer = null;
    }

    private void StopUploadTimer()
    {
        _uploadTimer?.Dispose();
        _uploadTimer = null;
    }

    protected override Node Build()
    {
        _ = _revision.Value;
        string prompt = _prompt.Value;
        var model = AiModelCatalog.FindOrDefault(null, _modelId.Value);
        var effort = _effort.Value;
        bool generating = _generating.Value;
        int streamStep = _streamStep.Value;
        string responsePreview = _responsePreview.Value;
        bool menuOpen = _modelMenuOpen.Value;
        var motion = ArcThemeManager.MotionLevel;
        bool hasPendingUpload = _attachments.Any(static a => !a.Uploaded);

        UseEffect(() =>
        {
            StopUploadTimer();
            if (!hasPendingUpload || Root?.Clock is not { } clock) return null;

            int delayMs = motion == ArcMotionLevel.Full ? 450 : 16;
            void ScheduleUpload()
            {
                _uploadTimer = clock.Schedule(TimeSpan.FromMilliseconds(delayMs), () =>
                {
                    _uploadTimer = null;
                    if (!IsMounted) return;
                    bool stillPending = false;
                    for (int i = 0; i < _attachments.Count; i++)
                    {
                        var a = _attachments[i];
                        if (a.Uploaded) continue;
                        int nextPct = motion == ArcMotionLevel.Full ? Math.Min(100, a.Percent + 18) : 100;
                        bool done = nextPct >= 100;
                        _attachments[i] = a with { Uploaded = done, Percent = nextPct };
                        if (!done) stillPending = true;
                    }
                    _revision.Value = _revision.Peek() + 1;
                    if (stillPending) ScheduleUpload();
                });
            }

            ScheduleUpload();
            return StopUploadTimer;
        }, hasPendingUpload, motion);

        UseEffect(() =>
        {
            StopStreamTimer();
            if (!generating || Root?.Clock is not { } clock) return null;

            if (motion != ArcMotionLevel.Full)
            {
                _streamTimer = clock.Schedule(TimeSpan.FromMilliseconds(16), () =>
                {
                    _streamTimer = null;
                    if (!IsMounted || !_generating.Peek()) return;
                    _streamStep.Value = 3;
                    _responsePreview.Value = BuildDemoResponse(model.ShortName, _lastSent.Peek());
                    _generating.Value = false;
                    _announcement.Value = "Response ready.";
                });
                return StopStreamTimer;
            }

            void ScheduleStream()
            {
                _streamTimer = clock.Schedule(TimeSpan.FromMilliseconds(350), () =>
                {
                    _streamTimer = null;
                    if (!IsMounted || !_generating.Peek()) return;
                    int next = _streamStep.Peek() + 1;
                    _streamStep.Value = next;
                    if (next >= 3)
                    {
                        _responsePreview.Value = BuildDemoResponse(model.ShortName, _lastSent.Peek());
                        _generating.Value = false;
                        _announcement.Value = "Response ready.";
                        return;
                    }
                    ScheduleStream();
                });
            }

            ScheduleStream();
            return StopStreamTimer;
        }, generating, motion, model.ShortName);

        void ToggleToken(string tok)
        {
            if (!_tokens.Remove(tok)) _tokens.Add(tok);
            _revision.Value = _revision.Peek() + 1;
        }

        var tokenChips = new NodeList();
        foreach (var tok in _tokens.ToArray())
        {
            string t = tok;
            bool isSlash = t.StartsWith('/');
            var chip = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex items-center gap-1 rounded-pill border px-2.5 py-0.5 text-xs font-medium cursor-pointer",
                    isSlash
                        ? "border-accent/40 bg-accent-subtle text-accent"
                        : "border-border bg-surface-muted text-foreground"),
                OnClick = _ => ToggleToken(t),
                Children = [new UIText(t), BlockParts.Glyph(ArcIcons.X, "size-3 opacity-70")],
            };
            chip.Attributes["type"] = "button";
            tokenChips.Add(chip);
        }

        var quickInserts = new NodeList();
        foreach (var quick in new[] { "/summarize", "/code", "/cite", "@runbooks", "@metrics" })
        {
            string q = quick;
            bool active = _tokens.Contains(q);
            quickInserts.Add(BlockParts.PillButton(q, active, () => ToggleToken(q)));
        }

        var attNodes = new NodeList();
        for (int i = 0; i < _attachments.Count; i++)
        {
            int idx = i;
            var att = _attachments[i];
            attNodes.Add(new Div
            {
                Key = att.Id,
                Class = "inline-flex items-center gap-2 rounded-control border border-border bg-surface-raised px-2.5 py-1.5 text-xs",
                Children =
                [
                    BlockParts.Glyph(att.Uploaded ? ArcIcons.FileText : ArcIcons.CloudUpload, att.Uploaded ? "size-3.5 text-accent" : "size-3.5 text-warning"),
                    new Span { Class = "font-medium text-foreground", Children = [new UIText(att.Name)] },
                    new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText(att.Uploaded ? att.Size : $"Uploading {att.Percent.ToString(CultureInfo.InvariantCulture)}%")] },
                    .. (!att.Uploaded
                        ? new Node[]
                        {
                            new UIButton
                            {
                                Class = "text-[11px] font-medium text-accent hover:underline cursor-pointer",
                                OnClick = _ =>
                                {
                                    _attachments[idx] = att with { Uploaded = true, Percent = 100 };
                                    _revision.Value = _revision.Peek() + 1;
                                },
                                Children = [new UIText("Finish")],
                            },
                        }
                        : Array.Empty<Node>()),
                    new UIButton
                    {
                        Class = "text-muted hover:text-danger cursor-pointer",
                        OnClick = _ =>
                        {
                            _attachments.RemoveAt(idx);
                            _revision.Value = _revision.Peek() + 1;
                        },
                        Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
                    },
                ],
            });
        }

        var toolBar = new Div
        {
            Class = "flex items-center justify-between gap-3 flex-wrap pt-2 border-t border-border-subtle",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5 flex-wrap",
                    Children =
                    [
                        BlockParts.PillButton("Web", _toolWeb.Value, () => _toolWeb.Value = !_toolWeb.Value, icon: ArcIcons.Globe),
                        BlockParts.PillButton("Code", _toolCode.Value, () => _toolCode.Value = !_toolCode.Value, icon: ArcIcons.Code),
                        BlockParts.PillButton("Files", _toolFiles.Value, () => _toolFiles.Value = !_toolFiles.Value, icon: ArcIcons.Folder),
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                _attachments.Add(new(BlockParts.NextId("att"), $"notes-{_attachments.Count + 1}.md", "24 KB", true));
                                _revision.Value = _revision.Peek() + 1;
                            },
                            Children = [BlockParts.Glyph(ArcIcons.Paperclip, "size-3.5 mr-1"), new UIText("Attach")],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-2.5 flex-wrap",
                    Children =
                    [
                        new ModelPill
                        {
                            Model = model,
                            Effort = effort,
                            IsOpen = menuOpen,
                            OnClick = () => _modelMenuOpen.Value = !menuOpen,
                        },
                        new Span
                        {
                            Class = "text-[11px] text-muted tabular-nums",
                            Children = [new UIText($"{prompt.Length.ToString(CultureInfo.InvariantCulture)} / {MaxCharacters.ToString(CultureInfo.InvariantCulture)}")],
                        },
                        generating
                            ? new ArcButton
                            {
                                Variant = ButtonVariant.Danger,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    StopStreamTimer();
                                    _generating.Value = false;
                                    _responsePreview.Value = "Generation stopped by user.";
                                    _announcement.Value = "Stopped generation.";
                                },
                                Children = [BlockParts.Glyph(ArcIcons.Square, "size-3 mr-1"), new UIText("Stop")],
                            }
                            : new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                Disabled = string.IsNullOrWhiteSpace(prompt),
                                OnClick = _ =>
                                {
                                    var enabledTools = new List<string>(3);
                                    if (_toolWeb.Peek()) enabledTools.Add("Web");
                                    if (_toolCode.Peek()) enabledTools.Add("Code");
                                    if (_toolFiles.Peek()) enabledTools.Add("Files");
                                    string text = (string.Join(' ', _tokens) + " " + prompt).Trim();
                                    string payload = enabledTools.Count > 0
                                        ? $"{text} [tools: {string.Join(", ", enabledTools)}]"
                                        : text;
                                    _lastSent.Value = payload;
                                    if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
                                    {
                                        _streamStep.Value = 0;
                                        _responsePreview.Value = "";
                                        _generating.Value = true;
                                        _announcement.Value = "Prompt submitted.";
                                    }
                                    else
                                    {
                                        _streamStep.Value = 3;
                                        _responsePreview.Value = BuildDemoResponse(model.ShortName, payload);
                                        _generating.Value = false;
                                        _announcement.Value = "Response ready.";
                                    }
                                    OnSend?.Invoke(text);
                                    OnSendWithTools?.Invoke(text, enabledTools);
                                },
                                Children = [BlockParts.Glyph(ArcIcons.SendHorizontal, "size-3.5 mr-1"), new UIText("Send")],
                            },
                    ],
                },
            ],
        };

        var body = new NodeList
        {
            new Div
            {
                Class = "flex items-center gap-1.5 flex-wrap",
                Children =
                [
                    new Span { Class = "text-[11px] font-medium text-muted mr-1", Children = [new UIText("Quick tokens:")] },
                    .. quickInserts,
                ],
            },
        };

        if (_tokens.Count > 0)
        {
            body.Add(new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = tokenChips });
        }

        if (_attachments.Count > 0)
        {
            body.Add(new Div { Class = "flex items-center gap-2 flex-wrap", Children = attNodes });
        }

        body.Add(new Textarea
        {
            Value = prompt,
            ValueChanged = v => _prompt.Value = v,
            Placeholder = "Type a prompt, use /commands or @mentions...",
            Rows = 3,
            MaxLength = MaxCharacters,
        });

        body.Add(toolBar);

        if (menuOpen)
        {
            body.Add(new ModelMenu
            {
                SelectedModelId = model.Id,
                Effort = effort,
                OnSelectModel = m =>
                {
                    _modelId.Value = m.Id;
                    _modelMenuOpen.Value = false;
                },
                OnEffortChanged = e => _effort.Value = e,
            });
        }

        if (!string.IsNullOrEmpty(_lastSent.Value))
        {
            string statusCopy = generating
                ? $"Streaming response ({Math.Min(streamStep + 1, 3)}/3) for: {_lastSent.Value}"
                : (string.IsNullOrEmpty(responsePreview) ? $"Last sent: {_lastSent.Value}" : responsePreview);

            body.Add(new Div
            {
                Class = "flex items-center justify-between gap-2 rounded-control border border-border-subtle bg-surface-muted/40 px-3 py-2 text-xs text-secondary",
                Children =
                [
                    new Span { Children = [new UIText(statusCopy)] },
                    new Badge { Variant = generating ? BadgeVariant.Secondary : BadgeVariant.Success, ShowDot = true, Children = [new UIText(generating ? "Streaming" : "Ready")] },
                ],
            });
        }

        return BlockParts.Shell(
            "arc-block-ai-composer",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("AI composer", "Prompt box with slash tokens, mentions, attachments, tools, and model effort controls.", null, ArcIcons.Sparkles),
                new Div { Class = "flex flex-col gap-3 p-5", Children = body },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static string BuildDemoResponse(string modelShortName, string payload)
        => $"[{modelShortName}] Drafted response for: {payload}";
}
