using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwA.Arc.Pro;
using AwAUI.UI;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="AvatarUpload"/>, registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> to take precedence over <c>DemosPro</c>.
/// Demonstrates the retained <see cref="DrawingSurface"/> circular display stage, 256 px interactive
/// cropper with rubber-band edge overdrag and damped-spring snap-back, rule-of-thirds drag grid,
/// cursor-anchored wheel zoom, keyboard nudge/zoom shortcuts, radial upload progress ring with
/// 90% inset and expanding settle pulse, empty initials/person glyph fallbacks, localization,
/// and Full/Reduced/Off motion compliance.
/// </summary>
public static partial class AvatarUploadDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("avatar-upload", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Preview",
                "Hover the avatar to reveal the camera scrim and click to open the 256 px circular cropper. Drag past an edge to feel rubber-band resistance and damped-spring snap-back, scroll or use +/- to zoom, use arrow keys (+ Shift) to nudge, and test real size/PDF magic-byte rejections or upload failure retry.",
                toasts => new AvatarUploadPreviewShowcase { Toasts = toasts },
                """
                using AwA.Arc.Pro;

                new AvatarUpload
                {
                    Name = "Profile photo",
                    DisplayName = "Jasmine Brooks",
                    ShowDemoControls = true,
                    OnSave = crop => SaveAvatar(crop),
                    OnRemove = () => ClearAvatar(),
                };
                """,
                IsHero: true,
                AwauiCode: """
                @using AwA.Arc.Pro

                <AvatarUpload Name="Profile photo"
                              DisplayName="Jasmine Brooks"
                              ShowDemoControls="true"
                              OnSave="crop => SaveAvatar(crop)" />
                """),
            new ComponentDemoSection(
                "Empty states, initials & sizing",
                "With no photo set, the circular stage renders a dashed drop ring with automatic two-letter initials derived from DisplayName, or a crisp Lucide user glyph when no name is provided. Set AllowRemove to false for required avatars and customize Size for compact settings rows.",
                _ => new AvatarUploadStatesShowcase(),
                """
                // Initials computed automatically from DisplayName
                new AvatarUpload
                {
                    Name = "Team lead",
                    DisplayName = "Ada Lovelace",
                    DefaultHasPhoto = false,
                };

                // Person glyph fallback when neither DisplayName nor Initials is set
                new AvatarUpload
                {
                    Name = "Guest avatar",
                    Initials = "",
                    DefaultHasPhoto = false,
                    Size = 72,
                    AllowRemove = false,
                };
                """),
            new ComponentDemoSection(
                "Localization & motion levels",
                "Supply AvatarUploadLabels to translate every button, validation error, cropper instruction, and polite screen-reader announcement. Switch between Full, Reduced, and Off motion to verify reduced crossfades and zero-timer instant snaps.",
                _ => new AvatarUploadLocaleAndMotionShowcase(),
                """
                new AvatarUpload
                {
                    Label = "Photo de profil",
                    DisplayName = "Camille Laurent",
                    MotionLevel = ArcMotionLevel.Reduced,
                    Labels = new AvatarUploadLabels
                    {
                        Upload = "Importer une photo",
                        Change = "Modifier",
                        Remove = "Supprimer",
                        Save = "Enregistrer",
                        Cancel = "Annuler",
                        Retry = "Réessayer",
                        CancelUpload = "Annuler l’envoi",
                        Uploading = pct => $"Envoi {pct}%",
                        Uploaded = "Photo mise à jour",
                        Removed = "Photo supprimée",
                        DragHint = "Glisser pour recadrer",
                    },
                };
                """),
        ],
        [
            new("Name / Label", "string / string?", "\"Profile photo\"", "Heading shown beside the circular avatar stage."),
            new("DisplayName / Initials", "string? / string", "null / \"JB\"", "Computes 1–2 uppercase fallback initials when empty, or renders the Lucide user glyph when blank."),
            new("Size / OutputSize", "double / int", "96 / 512", "Display circle diameter in logical px and square output pixel size."),
            new("MaxZoom", "double", "4.0", "Maximum cropper zoom relative to covering zoom."),
            new("Accept / MaxFileSize", "string? / long?", "PNG, JPEG, WebP, GIF, BMP / 10 MB", "Accepted file types (checked by magic bytes first) and size limit."),
            new("AllowRemove", "bool", "true", "Controls visibility of the Remove action while a photo is set."),
            new("UploadHandler", "Func<AvatarUploadRequest, IProgress<double>, CancellationToken, Task>?", "null", "Optional async upload handler reporting 0..1 progress with cancellation and Retry support."),
            new("Labels", "AvatarUploadLabels?", "English defaults", "Localizes every visible button, validation message, and polite live announcement."),
            new("MotionLevel", "ArcMotionLevel?", "null (theme)", "Optional per-instance Full / Reduced / Off motion override."),
            new("ShowDemoControls / FailNextUpload", "bool / bool", "false / false", "Displays sample portraits and failure simulation buttons for interactive testing."),
            new("OnSave / OnCropped / OnFileRejected / OnRemove", "Action<...>", "null", "Lifecycle callbacks for framing, upload completion, file rejection, and removal."),
        ],
        Guidance: "Use AvatarUpload in account profiles, team member forms, and workspace settings. Pair DisplayName for automatic initials fallback, supply UploadHandler to drive the radial progress ring from real network progress with built-in Cancel and Retry recovery, and rely on magic-byte validation to reject misnamed files before decoding.");

    internal sealed partial class AvatarUploadPreviewShowcase : Component
    {
        private static readonly SegmentedOption[] s_pipelineOptions =
        [
            new("sim", "Simulated"),
            new("async", "Async handler (750 ms)"),
            new("fail", "Async error"),
        ];

        private readonly State<string> _mode = new("sim");
        private readonly State<string> _lastEvent = new("Hover the circle, click to crop, drag past edges, or try a failure.");

        public ToastStore? Toasts { get; set; }

        private async Task HandleAsyncUpload(AvatarUploadRequest request, IProgress<double> progress, CancellationToken ct)
        {
            const int steps = 10;
            for (int i = 1; i <= steps; i++)
            {
                await Task.Delay(75, ct).ConfigureAwait(false);
                double p = i / (double)steps;
                progress.Report(p);
                if (string.Equals(_mode.Peek(), "fail", StringComparison.Ordinal) && i == 6)
                {
                    throw new InvalidOperationException("Storage service returned 503 — click Retry.");
                }
            }
        }

        protected override Node Build()
        {
            string mode = _mode.Value;
            Func<AvatarUploadRequest, IProgress<double>, CancellationToken, Task>? handler = mode == "sim"
                ? null
                : HandleAsyncUpload;

            return new Div
            {
                Class = "flex w-full flex-col items-center gap-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-2",
                        Children =
                        [
                            new Span("Upload pipeline") { Class = "text-xs font-medium text-muted" },
                            new ArcSegmentedControl
                            {
                                Size = ControlSize.Small,
                                Options = s_pipelineOptions,
                                Value = mode,
                                ValueChanged = v => _mode.Value = v,
                            },
                        ],
                    },
                    new AvatarUpload
                    {
                        Name = "Profile photo",
                        DisplayName = "Jasmine Brooks",
                        HelperText = "PNG, JPG or WebP, up to 10 MB",
                        ShowDemoControls = true,
                        UploadHandler = handler,
                        OnSave = crop =>
                        {
                            string summary = string.Format(
                                CultureInfo.InvariantCulture,
                                "Saved {0} · {1:0.00}× zoom · offset ({2:0.#}, {3:0.#})",
                                crop.Label,
                                crop.Zoom,
                                crop.OffsetX,
                                crop.OffsetY);
                            _lastEvent.Value = summary;
                            Toasts?.Show("Photo updated", summary, ToastTone.Success, 2200);
                        },
                        OnFileRejected = (file, reason) =>
                        {
                            string msg = $"Rejected {file} ({reason})";
                            _lastEvent.Value = msg;
                            Toasts?.Show("File refused", msg, ToastTone.Danger, 2400);
                        },
                        OnRemove = () =>
                        {
                            _lastEvent.Value = "Photo removed — reverted to initials fallback.";
                            Toasts?.Show("Photo removed", "Reverted to initials fallback.", ToastTone.Default, 2000);
                        },
                    },
                    new UIText(_lastEvent.Value) { Class = "text-xs text-muted text-center" },
                ],
            };
        }
    }

    internal sealed partial class AvatarUploadStatesShowcase : Component
    {
        protected override Node Build() => new Div
        {
            Class = "flex w-full flex-wrap items-start justify-center gap-4",
            Children =
            [
                new AvatarUpload
                {
                    Name = "Initials fallback",
                    DisplayName = "Ada Lovelace",
                    DefaultHasPhoto = false,
                    Class = "max-w-[340px]",
                },
                new AvatarUpload
                {
                    Name = "Person glyph · 72 px",
                    Initials = "",
                    DefaultHasPhoto = false,
                    Size = 72,
                    AllowRemove = false,
                    Accept = "image/png,image/jpeg",
                    MaxFileSize = 2L * 1024L * 1024L,
                    Class = "max-w-[340px]",
                },
            ],
        };
    }

    internal sealed partial class AvatarUploadLocaleAndMotionShowcase : Component
    {
        private static readonly SegmentedOption[] s_motionOptions =
        [
            new("full", "Full"),
            new("reduced", "Reduced"),
            new("off", "Off"),
        ];

        private static readonly AvatarUploadLabels s_frenchLabels = new()
        {
            Upload = "Importer une photo",
            Change = "Modifier",
            Remove = "Supprimer",
            Save = "Enregistrer",
            Cancel = "Annuler",
            Retry = "Réessayer",
            CancelUpload = "Annuler l\u2019envoi",
            DropHint = "Déposer pour importer",
            Uploading = static pct => $"Envoi {pct}%",
            UploadFailed = "Échec de l\u2019envoi",
            Uploaded = "Photo mise à jour",
            Removed = "Photo supprimée",
            Picture = "Photo de profil",
            CropArea = "Cadrage de la photo",
            Zoom = "Zoom",
            ZoomIn = "Agrandir",
            ZoomOut = "Réduire",
            DragHint = "Glisser pour recadrer",
        };

        private readonly State<string> _motion = new("full");

        protected override Node Build()
        {
            ArcMotionLevel level = _motion.Value switch
            {
                "reduced" => ArcMotionLevel.Reduced,
                "off" => ArcMotionLevel.Off,
                _ => ArcMotionLevel.Full,
            };

            return new Div
            {
                Class = "flex w-full flex-col items-center gap-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            new Span("Motion level") { Class = "text-xs font-medium text-muted" },
                            new ArcSegmentedControl
                            {
                                Size = ControlSize.Small,
                                Options = s_motionOptions,
                                Value = _motion.Value,
                                ValueChanged = v => _motion.Value = v,
                            },
                        ],
                    },
                    new AvatarUpload
                    {
                        Label = "Photo de profil",
                        DisplayName = "Camille Laurent",
                        Description = "PNG, JPEG ou WebP, jusqu\u2019à 10 Mo",
                        Labels = s_frenchLabels,
                        MotionLevel = level,
                        ShowDemoControls = true,
                    },
                ],
            };
        }
    }
}
