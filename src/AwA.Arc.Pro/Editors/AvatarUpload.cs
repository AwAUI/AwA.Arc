using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Pro;

/// <summary>Result committed by <see cref="AvatarUpload"/> after framing and zooming.</summary>
public sealed record AvatarUploadCrop(
    string Label,
    double Zoom,
    double OffsetX,
    double OffsetY,
    int PresetIndex);

/// <summary>
/// Arc Pro circular avatar uploader: click to open in-place circular crop stage with rubber-band edge
/// drag-to-pan and zoom slider; saving insets the photo to 90% inside a 2px progress ring, pulses an
/// expanding settle ring on completion, and supports inline error/retry simulation.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "MotionValues are disposed in Component.OnUnmount.")]
public sealed partial class AvatarUpload : Component
{
    private static readonly (string Initials, string Name, Color Bg, Color Accent)[] DefaultPresets =
    [
        ("JB", "Jasmine Brooks", new Color(0.24f, 0.45f, 0.92f, 1f), new Color(0.55f, 0.72f, 0.99f, 1f)),
        ("NC", "Nathan Cole", new Color(0.49f, 0.30f, 0.87f, 1f), new Color(0.76f, 0.62f, 0.98f, 1f)),
        ("CN", "Chloe Nguyen", new Color(0.11f, 0.64f, 0.49f, 1f), new Color(0.44f, 0.87f, 0.73f, 1f)),
        ("DK", "Daniel Kim", new Color(0.87f, 0.36f, 0.28f, 1f), new Color(0.98f, 0.66f, 0.56f, 1f)),
    ];

    private readonly State<bool> _hasPhoto = new(false);
    private readonly State<bool> _editing = new(false);
    private readonly State<int> _presetIndex = new(0);
    private readonly State<double> _zoom = new(1.15);
    private readonly State<double> _offsetX = new(0);
    private readonly State<double> _offsetY = new(0);
    private readonly State<bool> _draggingCrop = new(false);
    private readonly State<bool> _uploading = new(false);
    private readonly State<string?> _errorMsg = new((string?)null);
    private readonly State<bool> _failedUpload = new(false);
    private readonly MotionValue _uploadProgress = new(0);
    private readonly MotionValue _settlePulse = new(0);

    private long? _dragPointerId;
    private double _dragStartX;
    private double _dragStartY;
    private double _startOffsetX;
    private double _startOffsetY;
    private IDisposable? _uploadTimer;
    private AvatarUploadCrop? _pendingCrop;

    public string Name { get; set; } = "Profile photo";
    public string Initials { get; set; } = "JB";
    public string HelperText { get; set; } = "PNG, JPG or WebP, up to 5 MB";
    public bool DefaultHasPhoto { get; set; } = true;
    public bool FailNextUpload { get; set; }
    public bool ShowDemoControls { get; set; }
    public Action<AvatarUploadCrop>? OnSave { get; set; }
    public Action? OnRemove { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private bool _initialized;
    private bool _wasEditing;
    private readonly State<bool> _demoFailToggle = new(false);

    protected override void OnUnmount()
    {
        _uploadTimer?.Dispose();
        _uploadTimer = null;
        _uploadProgress.Dispose();
        _settlePulse.Dispose();
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        bool storedHasPhoto = _hasPhoto.Value;
        bool hasPhoto = _initialized ? storedHasPhoto : DefaultHasPhoto;
        bool editing = _editing.Value;
        int presetIdx = Math.Clamp(_presetIndex.Value, 0, DefaultPresets.Length - 1);
        double zoom = Math.Clamp(_zoom.Value, 1.0, 2.6);
        double offX = _offsetX.Value;
        double offY = _offsetY.Value;
        bool draggingCrop = _draggingCrop.Value;
        bool uploading = _uploading.Value;
        bool failedUpload = _failedUpload.Value;
        string? errorMsg = _errorMsg.Value;
        bool demoFail = _demoFailToggle.Value;
        double progress = Math.Clamp(_uploadProgress.Value, 0.0, 1.0);
        double pulse = Math.Clamp(_settlePulse.Value, 0.0, 1.0);

        UseEffect(() =>
        {
            if (!_initialized)
            {
                _initialized = true;
                _hasPhoto.Value = DefaultHasPhoto;
            }
            return null;
        });

        var preset = DefaultPresets[presetIdx];
        string activeInitials = string.IsNullOrWhiteSpace(Initials) ? preset.Initials : Initials;

        // Circular 88px avatar preview with inset-to-90% scrim during upload + 2px progress ring + settle pulse ring
        var avatarCanvas = new PaintSurface((dc, rect) =>
        {
            float cx = rect.Width * 0.5f;
            float cy = rect.Height * 0.5f;
            float outerR = MathF.Min(cx, cy) - 7f;
            bool insetActive = uploading || failedUpload;
            float photoR = insetActive ? outerR * 0.90f : outerR;

            // Expanding settle pulse ring on upload success (+12% radius fading out)
            if (pulse > 0.01 && pulse < 0.99)
            {
                float pulseR = outerR * (1.0f + 0.14f * (float)pulse);
                float alpha = (1f - (float)pulse) * 0.72f;
                dc.StrokeRoundRect(
                    new RoundRect(new Rect(cx - pulseR, cy - pulseR, pulseR * 2f, pulseR * 2f), pulseR),
                    new Color(tokens.Accent.R, tokens.Accent.G, tokens.Accent.B, alpha),
                    new Stroke(2f));
            }

            // 2px outer progress ring track & sweep when uploading or failed
            if (uploading || failedUpload || progress > 0.01)
            {
                float ringR = outerR + 3.5f;
                var trackStroke = new Stroke(2.2f, StrokeCap.Round, StrokeJoin.Round);
                dc.StrokeRoundRect(
                    new RoundRect(new Rect(cx - ringR, cy - ringR, ringR * 2f, ringR * 2f), ringR),
                    tokens.Border,
                    trackStroke);

                int steps = Math.Max(4, (int)Math.Ceiling(progress * 48));
                var arcPath = new PathBuilder();
                float startRad = -MathF.PI * 0.5f;
                float sweepRad = (float)(progress * Math.PI * 2.0);
                for (int i = 0; i <= steps; i++)
                {
                    float a = startRad + sweepRad * i / steps;
                    var pt = new Point(cx + MathF.Cos(a) * ringR, cy + MathF.Sin(a) * ringR);
                    if (i == 0) arcPath.MoveTo(pt);
                    else arcPath.LineTo(pt);
                }
                dc.StrokePath(arcPath.ToPath(), failedUpload ? tokens.Danger : tokens.Accent, trackStroke);
            }

            if (!hasPhoto)
            {
                dc.FillCircle(new Point(cx, cy), photoR, tokens.SurfaceMuted);
                dc.StrokeRoundRect(new RoundRect(new Rect(cx - photoR, cy - photoR, photoR * 2f, photoR * 2f), photoR), tokens.BorderStrong, new Stroke(1.25f));
                return;
            }

            dc.Save();
            dc.ClipRoundRect(new RoundRect(new Rect(cx - photoR, cy - photoR, photoR * 2f, photoR * 2f), photoR));
            dc.FillCircle(new Point(cx, cy), photoR, preset.Bg);

            float scale = (float)zoom;
            float px = cx + (float)(offX * 0.35);
            float py = cy + (float)(offY * 0.35);

            dc.FillCircle(new Point(px - photoR * 0.35f * scale, py - photoR * 0.35f * scale), photoR * 0.85f * scale,
                new Color(preset.Accent.R, preset.Accent.G, preset.Accent.B, 0.52f));
            dc.FillCircle(new Point(px, py - photoR * 0.16f * scale), photoR * 0.32f * scale, new Color(1f, 1f, 1f, 0.92f));
            dc.FillCircle(new Point(px, py + photoR * 0.68f * scale), photoR * 0.62f * scale, new Color(1f, 1f, 1f, 0.86f));

            if (insetActive)
            {
                dc.FillCircle(new Point(cx, cy), photoR, new Color(0f, 0f, 0f, 0.24f));
            }
            dc.Restore();

            dc.StrokeRoundRect(new RoundRect(new Rect(cx - photoR, cy - photoR, photoR * 2f, photoR * 2f), photoR), tokens.Border, new Stroke(1f));
        })
        {
            Width = 96f,
            Height = 96f,
            Class = "shrink-0",
        };

        var avatarTrigger = new UIButton
        {
            Class = "relative inline-flex size-[96px] shrink-0 items-center justify-center rounded-pill border-0 bg-transparent p-0 arc-press-96 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ =>
            {
                _errorMsg.Value = null;
                _failedUpload.Value = false;
                _editing.Value = true;
            },
            Children = [avatarCanvas],
        };
        avatarTrigger.Attributes["type"] = "button";
        avatarTrigger.Attributes["aria-label"] = hasPhoto ? "Change profile photo" : "Upload profile photo";
        avatarTrigger.Attributes["data-slot"] = "arc-avatar-upload-preview";

        if (!hasPhoto)
        {
            avatarTrigger.Children.Add(new Span(activeInitials)
            {
                Class = "pointer-events-none absolute inset-0 flex items-center justify-center text-lg font-semibold text-secondary",
            });
        }

        string statusLine = uploading
            ? string.Format(CultureInfo.InvariantCulture, "Uploading… {0:0}%", progress * 100.0)
            : HelperText;

        var actions = new NodeList();
        if (failedUpload)
        {
            actions.Add(new ArcButton
            {
                Variant = ButtonVariant.Primary,
                Size = ControlSize.Small,
                OnClick = _ => RetryPendingUpload(activeInitials),
                Children = [new UIText("Try again")],
            });
            actions.Add(new ArcButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ControlSize.Small,
                OnClick = _ =>
                {
                    _failedUpload.Value = false;
                    _errorMsg.Value = null;
                    _uploadProgress.Jump(0);
                },
                Children = [new UIText("Discard")],
            });
        }
        else
        {
            actions.Add(new ArcButton
            {
                Variant = ButtonVariant.Secondary,
                Size = ControlSize.Small,
                IsLoading = uploading,
                OnClick = _ =>
                {
                    _errorMsg.Value = null;
                    _editing.Value = !editing;
                },
                Children = [new UIText(editing ? "Close cropper" : (hasPhoto ? "Replace photo" : "Upload photo"))],
            });
            if (hasPhoto && !uploading)
            {
                actions.Add(new ArcButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ControlSize.Small,
                    OnClick = _ =>
                    {
                        _hasPhoto.Value = false;
                        _editing.Value = false;
                        _errorMsg.Value = null;
                        _failedUpload.Value = false;
                        _offsetX.Value = 0;
                        _offsetY.Value = 0;
                        _zoom.Value = 1.15;
                        OnRemove?.Invoke();
                    },
                    Children = [new UIText("Remove")],
                });
            }
        }

        var headerInfo = new NodeList
        {
            new UIText(Name) { Class = "text-sm font-semibold text-foreground" },
            new ArcBlurSwap
            {
                ContentKey = uploading ? "uploading" : "idle",
                Mode = ArcSwapMode.BlurSwap,
                Class = "justify-start",
                Content = new UIText(statusLine) { Class = "text-xs text-secondary" },
            },
        };

        if (!string.IsNullOrEmpty(errorMsg))
        {
            headerInfo.Add(new Div
            {
                Class = "mt-1 flex items-center gap-1.5 text-xs text-danger animate-arc-menu-item-in",
                Children =
                [
                    ArcProParts.Glyph(ArcIcons.CircleAlert, "size-3.5 shrink-0"),
                    new UIText(errorMsg),
                ],
            });
        }

        headerInfo.Add(new Div { Class = "mt-2.5 flex flex-wrap items-center gap-2", Children = actions });

        var headerRow = new Div
        {
            Class = "flex items-center gap-5",
            Children =
            [
                avatarTrigger,
                new Div { Class = "flex min-w-0 flex-1 flex-col gap-0.5", Children = headerInfo },
            ],
        };

        Node? editorBody = (editing || _wasEditing)
            ? BuildCropEditor(tokens, presetIdx, zoom, offX, offY, draggingCrop, activeInitials)
            : null;
        _wasEditing = editing;
        var editorDisclosure = new ArcSpringDisclosure
        {
            IsOpen = editing,
            Spring = ArcSpring.Smooth,
            Children = editorBody is null ? null : [editorBody],
        };

        var rootChildren = new NodeList { headerRow, editorDisclosure };

        // Optional gallery test strip matching official uiarc.dev ("Sample photos" + "Try a failure: 12 MB photo / PDF file / Fail next upload")
        if (ShowDemoControls)
        {
            var sampleBtns = new NodeList(DefaultPresets.Length);
            for (int i = 0; i < DefaultPresets.Length; i++)
            {
                int idx = i;
                var p = DefaultPresets[i];
                var sb = new UIButton(p.Name.Split(' ')[0])
                {
                    Key = "smp-" + idx,
                    Class = "h-7 rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground arc-press-96 cursor-pointer",
                    OnClick = _ =>
                    {
                        _presetIndex.Value = idx;
                        _errorMsg.Value = null;
                        _failedUpload.Value = false;
                        _editing.Value = true;
                    },
                };
                sb.Attributes["type"] = "button";
                sampleBtns.Add(sb);
            }

            var err12Mb = new UIButton("12 MB photo")
            {
                Class = "h-7 rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-danger-subtle hover:text-danger arc-press-96 cursor-pointer",
                OnClick = _ =>
                {
                    _editing.Value = false;
                    _failedUpload.Value = false;
                    _errorMsg.Value = "File is 12 MB — choose an image under 5 MB.";
                },
            };
            err12Mb.Attributes["type"] = "button";

            var errPdf = new UIButton("PDF file")
            {
                Class = "h-7 rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-danger-subtle hover:text-danger arc-press-96 cursor-pointer",
                OnClick = _ =>
                {
                    _editing.Value = false;
                    _failedUpload.Value = false;
                    _errorMsg.Value = "PDF files aren't supported — use PNG, JPG or WebP.";
                },
            };
            errPdf.Attributes["type"] = "button";

            var failToggle = new UIButton(demoFail ? "Fail next upload (On)" : "Fail next upload")
            {
                Class = ArcProParts.Cn(
                    "h-7 rounded-pill border px-2.5 text-xs font-medium arc-press-96 cursor-pointer transition-colors",
                    demoFail
                        ? "border-danger/40 bg-danger-subtle text-danger"
                        : "border-border bg-surface text-secondary hover:text-foreground"),
                OnClick = _ => _demoFailToggle.Value = !_demoFailToggle.Peek(),
            };
            failToggle.Attributes["type"] = "button";

            rootChildren.Add(new Div
            {
                Class = "mt-4 flex flex-col gap-2.5 border-t border-border-subtle pt-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-1.5",
                        Children = [new Span("Sample photos") { Class = "text-[11px] font-medium text-muted mr-1" }, ..sampleBtns],
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-1.5",
                        Children = [new Span("Try a failure") { Class = "text-[11px] font-medium text-muted mr-1" }, err12Mb, errPdf, failToggle],
                    },
                ],
            });
        }

        return ArcProParts.Style(
            new Div { Children = rootChildren },
            "arc-avatar-upload",
            "flex w-full max-w-[460px] flex-col rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground",
            Class,
            Rest);
    }

    private Node BuildCropEditor(ArcDesignTokens tokens, int presetIdx, double zoom, double offX, double offY, bool draggingCrop, string initials)
    {
        var preset = DefaultPresets[presetIdx];

        var cropCanvas = new PaintSurface((dc, rect) =>
        {
            float w = rect.Width;
            float h = rect.Height;
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            float circleR = MathF.Min(w, h) * 0.5f - 28f; // 184px crop circle inside 240px stage

            dc.FillRect(new Rect(0, 0, w, h), preset.Bg);
            float scale = (float)zoom;
            float px = cx + (float)offX;
            float py = cy + (float)offY;

            dc.FillCircle(new Point(px - circleR * 0.4f * scale, py - circleR * 0.35f * scale), circleR * 0.95f * scale,
                new Color(preset.Accent.R, preset.Accent.G, preset.Accent.B, 0.55f));
            dc.FillCircle(new Point(px, py - circleR * 0.16f * scale), circleR * 0.34f * scale, new Color(1f, 1f, 1f, 0.94f));
            dc.FillCircle(new Point(px, py + circleR * 0.68f * scale), circleR * 0.66f * scale, new Color(1f, 1f, 1f, 0.88f));

            // Dimmed overflow brightens slightly while dragging!
            float vignetteAlpha = draggingCrop ? 0.30f : 0.46f;
            float outerRadius = circleR + 72f;
            dc.StrokeRoundRect(new RoundRect(new Rect(cx - outerRadius, cy - outerRadius, outerRadius * 2f, outerRadius * 2f), outerRadius),
                new Color(0f, 0f, 0f, vignetteAlpha), new Stroke(144f));

            dc.StrokeRoundRect(new RoundRect(new Rect(cx - circleR, cy - circleR, circleR * 2f, circleR * 2f), circleR),
                new Color(1f, 1f, 1f, 0.92f), new Stroke(1.75f));
        })
        {
            Width = 240f,
            Height = 240f,
        };

        var cropStage = new Div
        {
            Class = "relative mx-auto size-[240px] overflow-hidden rounded-panel border border-border cursor-grab active:cursor-grabbing select-none touch-none",
            OnPointerDown = e =>
            {
                if (e.CurrentTarget is { } host)
                {
                    host.SetPointerCapture(e.PointerId);
                    _dragPointerId = e.PointerId;
                    _dragStartX = e.Position.X;
                    _dragStartY = e.Position.Y;
                    _startOffsetX = _offsetX.Peek();
                    _startOffsetY = _offsetY.Peek();
                    _draggingCrop.Value = true;
                }
            },
            OnPointerMove = e =>
            {
                if (_dragPointerId != e.PointerId) return;
                double limit = 44.0 * _zoom.Peek();
                _offsetX.Value = RubberBand(_startOffsetX + (e.Position.X - _dragStartX), limit, 36.0);
                _offsetY.Value = RubberBand(_startOffsetY + (e.Position.Y - _dragStartY), limit, 36.0);
            },
            OnPointerUp = e => EndCropDrag(e),
            OnPointerCancel = e => EndCropDrag(e),
            Children =
            [
                cropCanvas,
                new Span("Drag to reposition")
                {
                    Class = "pointer-events-none absolute bottom-2.5 left-1/2 -translate-x-1/2 whitespace-nowrap rounded-pill bg-background/80 px-2.5 py-0.5 text-[11px] font-medium text-foreground",
                },
            ],
        };
        cropStage.Attributes["data-slot"] = "arc-avatar-upload-crop";

        var zoomOutBtn = new UIButton
        {
            Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-control border border-border bg-surface p-0 text-secondary arc-press-96 hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => _zoom.Value = Math.Clamp(_zoom.Peek() - 0.15, 1.0, 2.6),
            Children = [ArcProParts.Glyph(ArcIcons.ZoomOut, "size-4 pointer-events-none")],
        };
        zoomOutBtn.Attributes["type"] = "button";
        zoomOutBtn.Attributes["aria-label"] = "Zoom out";

        var zoomInBtn = new UIButton
        {
            Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-control border border-border bg-surface p-0 text-secondary arc-press-96 hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => _zoom.Value = Math.Clamp(_zoom.Peek() + 0.15, 1.0, 2.6),
            Children = [ArcProParts.Glyph(ArcIcons.ZoomIn, "size-4 pointer-events-none")],
        };
        zoomInBtn.Attributes["type"] = "button";
        zoomInBtn.Attributes["aria-label"] = "Zoom in";

        var zoomRow = new Div
        {
            Class = "flex items-center gap-3",
            Children =
            [
                zoomOutBtn,
                new Div
                {
                    Class = "flex-1 min-w-0",
                    Children =
                    [
                        new Slider
                        {
                            Min = 1.0,
                            Max = 2.6,
                            Step = 0.05,
                            Value = zoom,
                            ValueChanged = v => _zoom.Value = v,
                        },
                    ],
                },
                zoomInBtn,
            ],
        };

        var footer = new Div
        {
            Class = "flex items-center justify-end gap-2 pt-1",
            Children =
            [
                new ArcButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ControlSize.Small,
                    OnClick = _ => _editing.Value = false,
                    Children = [new UIText("Cancel")],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    Size = ControlSize.Small,
                    OnClick = _ => CommitUpload(preset.Name, initials),
                    Children = [new UIText("Apply photo")],
                },
            ],
        };

        return new Div
        {
            Class = "mt-4 flex flex-col gap-3 border-t border-border-subtle pt-4",
            Children = [cropStage, zoomRow, footer],
        };
    }

    private void EndCropDrag(PointerEvent e)
    {
        if (_dragPointerId != e.PointerId) return;
        _dragPointerId = null;
        _draggingCrop.Value = false;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        // Clamp back inside bounds on release
        double limit = 44.0 * _zoom.Peek();
        _offsetX.Value = Math.Clamp(_offsetX.Peek(), -limit, limit);
        _offsetY.Value = Math.Clamp(_offsetY.Peek(), -limit, limit);
    }

    private static double RubberBand(double val, double limit, double maxOver)
    {
        if (Math.Abs(val) <= limit) return val;
        double over = Math.Abs(val) - limit;
        double damped = maxOver * (1.0 - Math.Exp(-over / (maxOver * 1.6)));
        return Math.Sign(val) * (limit + damped);
    }

    private void CommitUpload(string label, string initials)
    {
        _hasPhoto.Value = true;
        _editing.Value = false;
        _errorMsg.Value = null;
        _failedUpload.Value = false;

        var crop = new AvatarUploadCrop(label, _zoom.Peek(), _offsetX.Peek(), _offsetY.Peek(), _presetIndex.Peek());
        _pendingCrop = crop;
        StartUploadProgress(crop, failThisAttempt: FailNextUpload || _demoFailToggle.Peek());
    }

    private void RetryPendingUpload(string initials)
    {
        if (_pendingCrop is not { } crop) return;
        _errorMsg.Value = null;
        _failedUpload.Value = false;
        _demoFailToggle.Value = false;
        StartUploadProgress(crop, failThisAttempt: false);
    }

    private void StartUploadProgress(AvatarUploadCrop crop, bool failThisAttempt)
    {
        var clock = Root?.Clock;
        if (clock is null || ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Off)
        {
            if (failThisAttempt)
            {
                _failedUpload.Value = true;
                _errorMsg.Value = "Upload failed — check your connection and try again.";
                _uploadProgress.Jump(0.62);
            }
            else
            {
                OnSave?.Invoke(crop);
            }
            return;
        }

        _uploadTimer?.Dispose();
        _uploading.Value = true;
        _uploadProgress.Jump(0.08);

        if (failThisAttempt)
        {
            _uploadProgress.AnimateTo(clock, 0.62, ArcSpring.Smooth);
            _uploadTimer = clock.Schedule(TimeSpan.FromMilliseconds(420), () =>
            {
                _uploadTimer = null;
                _uploading.Value = false;
                _failedUpload.Value = true;
                _errorMsg.Value = "Upload interrupted — your previous photo is unchanged.";
            });
            return;
        }

        _uploadProgress.AnimateTo(clock, 1.0, ArcSpring.Smooth);
        _uploadTimer = clock.Schedule(TimeSpan.FromMilliseconds(520), () =>
        {
            _uploadTimer = null;
            _uploading.Value = false;
            _uploadProgress.Jump(0);
            if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
            {
                _settlePulse.Jump(0.0);
                _settlePulse.AnimateTo(clock, 1.0, ArcSpring.Smooth);
            }
            OnSave?.Invoke(crop);
        });
    }
}
