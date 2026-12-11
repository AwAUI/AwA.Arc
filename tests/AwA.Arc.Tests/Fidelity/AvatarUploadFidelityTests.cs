using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwA.Arc.Pro;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

[Collection("ArcTheme")]
public sealed class AvatarUploadFidelityTests
{
    private static Element? FindAction(ArcTestHost host, string action)
        => host.FindAll(e => string.Equals(e.GetAttribute("data-avatar-action"), action, StringComparison.Ordinal)).FirstOrDefault();

    private static Bitmap CreateTestBitmap(int width, int height, Color fill)
    {
        var bmp = new Bitmap(new PixelSize(width, height));
        bmp.Clear(fill);
        return bmp;
    }

    private static RawPointerEvent CreateWheelEvent(Point pos, float deltaY)
        => RawPointerEvent.CreateWheel(
            pos,
            0f,
            deltaY,
            WheelDeltaMode.Pixel,
            precise: false,
            ScrollPhase.None,
            ScrollPhase.None,
            PointerButtons.None,
            KeyModifiers.None,
            TimeSpan.FromMilliseconds(32));

    [Fact]
    public void AvatarUploadTokens_ImageTypes_AndInitials_MatchOfficialSpecification()
    {
        // Official TKCode.Arc AvatarUploadToken geometry constants
        Assert.Equal(96.0, AvatarUploadTokens.DefaultSize);
        Assert.Equal(512, AvatarUploadTokens.DefaultOutputSize);
        Assert.Equal(256.0, AvatarUploadTokens.CropSize);
        Assert.Equal(20.0, AvatarUploadTokens.CropInset);
        Assert.Equal(12.0, AvatarUploadTokens.EditorSpacing);
        Assert.Equal(16.0, AvatarUploadTokens.ZoomGlyphSize);
        Assert.Equal(20.0, AvatarUploadTokens.TextMarginLeft);
        Assert.Equal(2.0, AvatarUploadTokens.TextSpacing);
        Assert.Equal(10.0, AvatarUploadTokens.ActionsMarginTop);
        Assert.Equal(8.0, AvatarUploadTokens.ActionsSpacing);
        Assert.Equal(5.0, AvatarUploadTokens.RingMargin);
        Assert.Equal(0.90, AvatarUploadTokens.UploadInsetScale);
        Assert.Equal(4.0, AvatarUploadTokens.DefaultMaxZoom);
        Assert.Equal(0.25, AvatarUploadTokens.ZoomStep);
        Assert.Equal(8.0, AvatarUploadTokens.KeyPanStep);

        // Magic-byte sniffing (matching TKCode.Arc AvatarImageTypes)
        Assert.Equal("image/png", AvatarImageTypes.Sniff([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]));
        Assert.Equal("image/jpeg", AvatarImageTypes.Sniff([0xFF, 0xD8, 0xFF, 0xE0]));
        Assert.Equal("image/gif", AvatarImageTypes.Sniff("GIF89a..."u8));
        Assert.Equal("image/webp", AvatarImageTypes.Sniff("RIFF\x00\x00\x00\x00WEBP"u8));
        Assert.Equal("image/bmp", AvatarImageTypes.Sniff("BM\x00\x00"u8));
        Assert.Equal("image/avif", AvatarImageTypes.Sniff([0, 0, 0, 0x1C, (byte)'f', (byte)'t', (byte)'y', (byte)'p', (byte)'a', (byte)'v', (byte)'i', (byte)'f']));
        Assert.Equal("image/heic", AvatarImageTypes.Sniff([0, 0, 0, 0x18, (byte)'f', (byte)'t', (byte)'y', (byte)'p', (byte)'h', (byte)'e', (byte)'i', (byte)'c']));
        Assert.Equal("application/pdf", AvatarImageTypes.Sniff("%PDF-1.7"u8));
        Assert.Null(AvatarImageTypes.Sniff("hello"u8));

        // Magic bytes take priority over file extension: PDF renamed to .png is refused!
        string? disguised = AvatarImageTypes.Detect("%PDF-1.7\n"u8, "portrait.png");
        Assert.Equal("application/pdf", disguised);
        Assert.False(AvatarImageTypes.Accepts(null, disguised, "portrait.png"));
        Assert.False(AvatarImageTypes.Accepts(".png", disguised, "portrait.png"));
        Assert.True(AvatarImageTypes.Accepts(".png,.jpg", "image/png", "photo.bin"));
        Assert.True(AvatarImageTypes.Accepts("image/*", "image/webp", "a.webp"));

        // Descriptions, saved names, size formatting, and initials
        Assert.Equal("PNG or JPEG", AvatarImageTypes.Describe("image/png,image/jpeg"));
        Assert.Equal("PNG, JPEG or WebP", AvatarImageTypes.Describe("image/png,.jpg,.webp"));
        Assert.Equal("headshot.png", AvatarImageTypes.SavedName("headshot.webp", "image/png"));
        Assert.Equal("avatar.jpg", AvatarImageTypes.SavedName(null, "image/jpeg"));
        Assert.Equal("10 MB", AvatarImageTypes.FormatSize(10L * 1024 * 1024));
        Assert.Equal("1.5 MB", AvatarImageTypes.FormatSize(1536L * 1024));
        Assert.Equal("512 KB", AvatarImageTypes.FormatSize(512 * 1024));
        Assert.Equal("420 B", AvatarImageTypes.FormatSize(420));
        Assert.Equal("AL", AvatarImageTypes.ComputeInitials("Ada Lovelace"));
        Assert.Equal("JB", AvatarImageTypes.ComputeInitials("Jasmine Marie Brooks"));
        Assert.Equal("AD", AvatarImageTypes.ComputeInitials("Ada"));
        Assert.Equal("", AvatarImageTypes.ComputeInitials("   "));

        // Light & Dark palettes resolve distinct tones
        var lightPal = AvatarUploadTokens.ResolvePalette(ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Light }));
        var darkPal = AvatarUploadTokens.ResolvePalette(ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Dark }));
        Assert.False(lightPal.IsDark);
        Assert.True(darkPal.IsDark);
        Assert.NotEqual(lightPal.SurfaceMuted, darkPal.SurfaceMuted);

        // Gallery demo registration override works via ModuleInitializer
        var entry = GalleryCatalog.AllComponents.Single(c => c.Slug == "avatar-upload");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 3);
    }

    [Fact]
    public void AvatarUpload_EmptyState_Initials_PersonGlyph_HoverScrim_AndAllowRemove()
    {
        using var host = new ArcTestHost(width: 560f, height: 520f);
        AvatarUpload? avatar = null;
        int removedCount = 0;

        host.Mount(new Div
        {
            Class = "p-6 flex justify-center bg-background",
            Children =
            [
                new AvatarUpload
                {
                    Name = "Member photo",
                    DisplayName = "Ada Lovelace",
                    DefaultHasPhoto = false,
                    OnRemove = () => removedCount++,
                    OnReady = a => avatar = a,
                },
            ],
        });

        Assert.NotNull(avatar);
        Assert.Equal(AvatarUploadState.Empty, avatar!.State);
        Assert.False(avatar.HasPhoto);
        Assert.Equal("AL", avatar.EffectiveInitials);
        Assert.Equal("empty", host.FindBySlot("arc-avatar-upload")!.GetAttribute("data-state"));
        Assert.NotNull(FindAction(host, "pick"));
        Assert.Null(FindAction(host, "remove"));

        // Drag-over visual state switches status text to DropHint
        avatar.SetDragOver(true);
        host.Frame();
        Assert.True(avatar.IsDragOver);
        Assert.Equal(AvatarUploadLabels.Default.DropHint, avatar.StatusText);
        avatar.SetDragOver(false);
        host.Frame();

        // Open editor, save, then wait for upload + settle pulse to rest before measuring hover camera scrim
        avatar.OpenEditor();
        host.Frame();
        Assert.Equal(AvatarUploadState.Editing, avatar.State);
        _ = avatar.SaveAsync();
        host.AdvanceClock(600);
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.Equal(AvatarUploadState.Done, avatar.State);
        Assert.True(avatar.HasPhoto);
        Assert.False(avatar.HasActiveAnimationTimer);
        Assert.NotNull(FindAction(host, "remove"));

        int buildsBeforeHover = avatar.BuildCount;
        var preview = host.FindBySlot("arc-avatar-upload-preview")!;
        host.MoveTo(preview);
        for (int i = 0; i < 14; i++) host.AdvanceClock(16);
        Assert.True(avatar.CurrentHoverScrim > 0.9, $"Expected hover camera scrim to fade in, got {avatar.CurrentHoverScrim}");
        Assert.Equal(buildsBeforeHover, avatar.BuildCount);
        Assert.False(avatar.HasActiveAnimationTimer);

        // Move pointer away -> scrim fades back out with zero DOM rebuilds
        host.MoveTo(new Point(4f, 4f));
        for (int i = 0; i < 14; i++) host.AdvanceClock(16);
        Assert.True(avatar.CurrentHoverScrim < 0.05);
        Assert.Equal(buildsBeforeHover, avatar.BuildCount);
        Assert.False(avatar.HasActiveAnimationTimer);

        // Remove returns to Empty state and announces removal
        host.Click(FindAction(host, "remove")!);
        Assert.Equal(AvatarUploadState.Empty, avatar.State);
        Assert.False(avatar.HasPhoto);
        Assert.Equal(1, removedCount);
        Assert.Equal("Photo removed", avatar.LastAnnouncement);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AvatarUpload_Cropper_ExactFramingMath_KeyboardNudge_WheelZoom_AndReset()
    {
        using var host = new ArcTestHost(width: 560f, height: 680f);
        using var widePhoto = CreateTestBitmap(400, 200, new Color(0.2f, 0.5f, 0.8f, 1f));
        AvatarUpload? avatar = null;
        AvatarUploadRequest? cropped = null;

        host.Mount(new Div
        {
            Class = "p-6 flex justify-center bg-background",
            Children =
            [
                new AvatarUpload
                {
                    DefaultHasPhoto = false,
                    MotionLevel = ArcMotionLevel.Off,
                    OnCropped = r => cropped = r,
                    OnReady = a => avatar = a,
                },
            ],
        });

        Assert.NotNull(avatar);
        avatar!.Edit(widePhoto, "wide.png");
        host.Frame();
        Assert.Equal(AvatarUploadState.Editing, avatar.State);

        // Exact TKCode.Arc framing math on 400x200 image: centered 200x200 square at x=100, y=0
        Assert.Equal(new Rect(100, 0, 200, 200), avatar.ComputeCropRect());

        // Zoom to 2x -> centered 100x100 square at x=150, y=50
        avatar.ZoomTo(2.0);
        Assert.Equal(new Rect(150, 50, 100, 100), avatar.ComputeCropRect());
        Assert.Equal(2.0, avatar.CurrentZoom, precision: 4);

        // Far-right pan clamps to left image edge (x=0, y=0)
        avatar.PanBy(5000, 5000);
        Assert.Equal(new Rect(0, 0, 100, 100), avatar.ComputeCropRect());

        // Zoom clamps within [1, MaxZoom=4]
        avatar.ZoomTo(10.0);
        Assert.Equal(4.0, avatar.CurrentZoom, precision: 4);
        avatar.ZoomTo(0.2);
        Assert.Equal(1.0, avatar.CurrentZoom, precision: 4);
        Assert.Equal(200f, avatar.ComputeCropRect().Width);

        // Keyboard shortcuts on crop stage: '+' zooms in by 0.25, ArrowRight moves view right, Shift multiplies 4x, '0' resets
        var cropEl = host.FindBySlot("arc-avatar-upload-crop")!;
        int buildsBeforeKeys = avatar.BuildCount;

        host.KeyDown(cropEl, PhysicalKey.Equal, "=");
        Assert.Equal(1.25, avatar.CurrentZoom, precision: 4);

        float xBefore = avatar.ComputeCropRect().X;
        host.KeyDown(cropEl, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.True(avatar.ComputeCropRect().X > xBefore, "ArrowRight should shift crop window rightward");

        float xAfterSingle = avatar.ComputeCropRect().X;
        host.KeyDown(cropEl, PhysicalKey.ArrowRight, "ArrowRight", KeyModifiers.Shift);
        Assert.True(avatar.ComputeCropRect().X > xAfterSingle + 5f, "Shift+ArrowRight should nudge 4x further");

        // Wheel zoom up (positive RawPointerEvent.WheelDeltaY -> negative DOM WheelEvent.DeltaY) zooms in with zero DOM rebuilds
        double zoomBeforeWheel = avatar.CurrentZoom;
        host.Root.Input.DispatchPointer(CreateWheelEvent(cropEl.GetBoundingClientRect().Center, deltaY: 120f));
        host.Frame();
        Assert.True(avatar.CurrentZoom > zoomBeforeWheel, $"Wheel up should zoom in ({avatar.CurrentZoom} vs {zoomBeforeWheel})");

        // Digit0 resets zoom & offset
        host.KeyDown(cropEl, PhysicalKey.Digit0, "0");
        Assert.Equal(1.0, avatar.CurrentZoom, precision: 4);
        Assert.Equal(new Rect(100, 0, 200, 200), avatar.ComputeCropRect());
        Assert.Equal(buildsBeforeKeys, avatar.BuildCount);

        // Escape cancels without committing
        host.KeyDown(cropEl, PhysicalKey.Escape, "Escape");
        Assert.Equal(AvatarUploadState.Empty, avatar.State);
        Assert.Null(cropped);

        // Re-edit and press Enter -> commits crop request with exact metadata
        avatar.Edit(widePhoto, "wide.png");
        host.Frame();
        cropEl = host.FindBySlot("arc-avatar-upload-crop")!;
        host.KeyDown(cropEl, PhysicalKey.Enter, "Enter");
        Assert.Equal(AvatarUploadState.Done, avatar.State);
        Assert.NotNull(cropped);
        Assert.Equal("wide.png", cropped!.FileName);
        Assert.Equal("image/png", cropped.ContentType);
        Assert.Equal("wide.png", cropped.SuggestedFileName);
        Assert.Equal(new Rect(100, 0, 200, 200), cropped.SourceRect);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AvatarUpload_RubberBandOverdrag_SpringSnapBack_AndDragGrid_ZeroDomRebuilds()
    {
        using var host = new ArcTestHost(width: 560f, height: 680f);
        AvatarUpload? avatar = null;

        host.Mount(new Div
        {
            Class = "p-6 flex justify-center bg-background",
            Children =
            [
                new AvatarUpload
                {
                    Name = "Profile photo",
                    OnReady = a => avatar = a,
                },
            ],
        });

        Assert.NotNull(avatar);
        host.Click(host.FindBySlot("arc-avatar-upload-preview")!);
        host.AdvanceClock(600);

        var cropEl = host.FindBySlot("arc-avatar-upload-crop")!;
        var center = cropEl.GetBoundingClientRect().Center;

        // Snapshot build count once crop editor is settled
        int buildsBeforeDrag = avatar!.BuildCount;

        // Pointer down + drag 140px past right edge -> triggers rubber-band overdrag & rule-of-thirds grid
        host.PointerDown(center);
        for (int step = 1; step <= 14; step++)
        {
            host.PointerMove(new Point(center.X + step * 10f, center.Y + step * 4f));
            host.AdvanceClock(16);
        }

        Assert.True(avatar.CurrentStretchX > 8.0, $"Expected positive rubber-band overdrag stretch, got {avatar.CurrentStretchX}");
        Assert.True(avatar.CurrentDragGridAlpha > 0.8, $"Expected rule-of-thirds grid visible while dragging, got {avatar.CurrentDragGridAlpha}");
        Assert.Equal(buildsBeforeDrag, avatar.BuildCount);

        // Release pointer -> damped-spring snap-back smoothly returns Stretch to 0 with ZERO DOM rebuilds!
        host.PointerUp(new Point(center.X + 140f, center.Y + 56f));
        Assert.True(avatar.HasActiveAnimationTimer);

        // Mid-flight check: still snapping back, zero rebuilds
        host.AdvanceClock(32);
        Assert.Equal(buildsBeforeDrag, avatar.BuildCount);

        // Advance until fully settled
        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.True(Math.Abs(avatar.CurrentStretchX) < 0.05, $"Expected StretchX settled to 0, got {avatar.CurrentStretchX}");
        Assert.True(Math.Abs(avatar.CurrentStretchY) < 0.05, $"Expected StretchY settled to 0, got {avatar.CurrentStretchY}");
        Assert.True(avatar.CurrentDragGridAlpha < 0.05, $"Expected drag grid faded out, got {avatar.CurrentDragGridAlpha}");
        Assert.Equal(buildsBeforeDrag, avatar.BuildCount);
        Assert.False(avatar.HasActiveAnimationTimer);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AvatarUpload_UploadProgressRing_Inset90_SettlePulse_ZeroDomRebuilds()
    {
        using var host = new ArcTestHost(width: 560f, height: 680f);
        AvatarUpload? avatar = null;
        AvatarUploadCrop? saved = null;

        host.Mount(new Div
        {
            Class = "p-6 flex justify-center bg-background",
            Children =
            [
                new AvatarUpload
                {
                    Name = "Profile photo",
                    OnSave = c => saved = c,
                    OnReady = a => avatar = a,
                },
            ],
        });

        Assert.NotNull(avatar);
        avatar!.OpenEditor();
        host.AdvanceClock(500);

        // Click Save -> enters Uploading state
        _ = avatar.SaveAsync();
        host.Frame();
        Assert.Equal(AvatarUploadState.Uploading, avatar.State);
        Assert.True(avatar.HasActiveAnimationTimer);

        int buildsDuringUploadStart = avatar.BuildCount;

        // Step frame-by-frame across upload sweep (16ms x 25 = 400ms, before 520ms completion):
        // progress ring advances, photo insets toward 90%, and BuildCount stays strictly constant!
        for (int i = 0; i < 25; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(AvatarUploadState.Uploading, avatar.State);
        Assert.True(avatar.Progress > 0.5, $"Expected upload progress > 0.5, got {avatar.Progress}");
        Assert.True(avatar.CurrentInsetScale < 0.94, $"Expected photo inset toward 0.90, got {avatar.CurrentInsetScale}");
        Assert.Equal(buildsDuringUploadStart, avatar.BuildCount);

        // Advance past 520ms completion -> transitions to Done, fires OnSave, starts expanding settle pulse
        host.AdvanceClock(140);
        Assert.Equal(AvatarUploadState.Done, avatar.State);
        Assert.NotNull(saved);
        Assert.Equal("Photo updated", avatar.LastAnnouncement);

        int buildsDuringPulse = avatar.BuildCount;
        host.AdvanceClock(64);
        Assert.True(avatar.CurrentSettlePulse > 0.05 && avatar.CurrentSettlePulse < 1.0,
            $"Expected active settle pulse ring, got {avatar.CurrentSettlePulse}");

        // Settle pulse finishes cleanly with ZERO DOM rebuilds and stops the animation clock
        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(buildsDuringPulse, avatar.BuildCount);
        Assert.Equal(0.0, avatar.CurrentSettlePulse, precision: 3);
        Assert.True(Math.Abs(avatar.CurrentInsetScale - 1.0) < 0.01);
        Assert.False(avatar.HasActiveAnimationTimer);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task AvatarUpload_AsyncUploadHandler_Failure_Retry_Cancel_AndAppDrivenApi()
    {
        using var host = new ArcTestHost(width: 560f, height: 680f);
        AvatarUpload? avatar = null;
        TaskCompletionSource? gate = null;
        IProgress<double>? reporter = null;
        int attempts = 0;

        host.Mount(new Div
        {
            Class = "p-6 flex justify-center bg-background",
            Children =
            [
                new AvatarUpload
                {
                    Name = "Account photo",
                    DefaultHasPhoto = true,
                    UploadHandler = async (_, progress, ct) =>
                    {
                        attempts++;
                        reporter = progress;
                        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                        gate = tcs;
                        using var reg = ct.Register(() => tcs.TrySetCanceled(ct));
                        await tcs.Task;
                    },
                    OnReady = a => avatar = a,
                },
            ],
        });

        Assert.NotNull(avatar);
        avatar!.EditPreset(2);
        host.Frame();

        // Start async upload
        Task uploadTask = avatar.SaveAsync();
        host.Frame();
        Assert.Equal(AvatarUploadState.Uploading, avatar.State);
        Assert.Equal(1, attempts);

        int buildsBeforeProgress = avatar.BuildCount;
        reporter!.Report(0.42);
        host.AdvanceClock(64);
        Assert.Equal(0.42, avatar.Progress, precision: 3);
        Assert.Equal("Uploading 42%", avatar.StatusText);
        Assert.Equal(buildsBeforeProgress, avatar.BuildCount);

        // Fail first attempt -> transitions to Failed with inline error & Retry button
        gate!.SetException(new InvalidOperationException("The connection dropped."));
        await uploadTask;
        host.Frame();
        Assert.Equal(AvatarUploadState.Failed, avatar.State);
        Assert.Equal("The connection dropped.", avatar.ErrorMessage);
        Assert.NotNull(FindAction(host, "retry"));

        // Retry succeeds -> transitions to Done & clears error
        Task retryTask = avatar.RetryAsync();
        host.Frame();
        Assert.Equal(AvatarUploadState.Uploading, avatar.State);
        Assert.Equal(2, attempts);
        gate!.SetResult();
        await retryTask;
        host.Frame();
        Assert.Equal(AvatarUploadState.Done, avatar.State);
        Assert.Null(avatar.ErrorMessage);

        // Start another upload on preset 3 and CancelUpload -> restores previous preset 2 cleanly
        avatar.EditPreset(3);
        host.Frame();
        Task cancelTask = avatar.SaveAsync();
        host.Frame();
        Assert.Equal(AvatarUploadState.Uploading, avatar.State);
        avatar.CancelUpload();
        await cancelTask;
        host.Frame();
        Assert.Equal(AvatarUploadState.Done, avatar.State);

        // App-driven progress / fail / complete API
        avatar.ReportProgress(0.35);
        host.Frame();
        Assert.Equal(AvatarUploadState.Uploading, avatar.State);
        Assert.Equal(0.35, avatar.Progress, precision: 3);
        avatar.FailUpload("Server rejected image.");
        host.Frame();
        Assert.Equal(AvatarUploadState.Failed, avatar.State);
        Assert.Equal("Server rejected image.", avatar.StatusText);
        avatar.ReportProgress(0.95);
        avatar.CompleteUpload();
        host.Frame();
        Assert.Equal(AvatarUploadState.Done, avatar.State);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task AvatarUpload_FileValidation_RejectsDisguisedPdf_Oversize_AndShowDemoControls()
    {
        using var host = new ArcTestHost(width: 560f, height: 680f);
        AvatarUpload? avatar = null;
        string? rejectedFile = null;
        AvatarUploadRejection? rejectedReason = null;

        host.Mount(new Div
        {
            Class = "p-6 flex justify-center bg-background",
            Children =
            [
                new AvatarUpload
                {
                    ShowDemoControls = true,
                    MaxFileSize = 1024,
                    OnFileRejected = (file, reason) =>
                    {
                        rejectedFile = file;
                        rejectedReason = reason;
                    },
                    OnReady = a => avatar = a,
                },
            ],
        });

        Assert.NotNull(avatar);

        // 1. PDF bytes disguised as ".png" are refused by magic-byte sniffing
        await avatar!.LoadBytesAsync("%PDF-1.7\n%not-a-png"u8.ToArray(), "sneaky.png");
        host.Frame();
        Assert.Equal("sneaky.png", rejectedFile);
        Assert.Equal(AvatarUploadRejection.Type, rejectedReason);
        Assert.Contains("sneaky.png", avatar.ErrorMessage, StringComparison.Ordinal);

        // 2. Oversize PNG bytes refused before decoding
        byte[] oversize = new byte[2048];
        oversize[0] = 0x89; oversize[1] = 0x50; oversize[2] = 0x4E; oversize[3] = 0x47;
        await avatar.LoadBytesAsync(oversize, "huge.png");
        host.Frame();
        Assert.Equal("huge.png", rejectedFile);
        Assert.Equal(AvatarUploadRejection.Size, rejectedReason);
        Assert.Contains("1 KB", avatar.ErrorMessage, StringComparison.Ordinal);

        // 3. Valid PNG header within limit enters Editing
        byte[] validPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0];
        await avatar.LoadBytesAsync(validPng, "avatar.png");
        host.Frame();
        Assert.Equal(AvatarUploadState.Editing, avatar.State);
        Assert.Null(avatar.ErrorMessage);

        // 4. ShowDemoControls failure buttons ("12 MB photo", "PDF file", "Fail next upload")
        host.Click(host.FindBySlot("arc-avatar-upload-demo-oversize")!);
        Assert.Equal(AvatarUploadRejection.Size, rejectedReason);

        host.Click(host.FindBySlot("arc-avatar-upload-demo-pdf")!);
        Assert.Equal(AvatarUploadRejection.Type, rejectedReason);

        host.Click(host.FindBySlot("arc-avatar-upload-demo-fail")!);
        host.Click(host.FindAllBySlot("arc-avatar-upload-sample")[1]);
        host.AdvanceClock(500);
        host.Click(FindAction(host, "save")!);
        host.AdvanceClock(500);
        Assert.Equal(AvatarUploadState.Failed, avatar.State);
        Assert.NotNull(FindAction(host, "retry"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AvatarUpload_Localization_LightDarkVisualDiff_MotionLevels_AndCleanUnmount()
    {
        using var host = new ArcTestHost(width: 560f, height: 680f);
        AvatarUpload? avatar = null;
        var french = new AvatarUploadLabels
        {
            Upload = "Importer",
            Change = "Modifier",
            Remove = "Supprimer",
            Save = "Enregistrer",
            Cancel = "Annuler",
            Uploaded = "Photo mise à jour",
            DragHint = "Glisser pour recadrer",
        };

        host.Mount(new Div
        {
            Class = "p-6 flex justify-center bg-background",
            Children =
            [
                new AvatarUpload
                {
                    Label = "Photo de profil",
                    DisplayName = "Camille Laurent",
                    Labels = french,
                    MotionLevel = ArcMotionLevel.Off,
                    OnReady = a => avatar = a,
                },
            ],
        });

        Assert.NotNull(avatar);
        Assert.Equal("Modifier", FindAction(host, "pick")!.TextContent);
        Assert.Equal("Supprimer", FindAction(host, "remove")!.TextContent);

        // Under MotionLevel.Off, save commits instantaneously with ZERO animation timers
        avatar!.OpenEditor();
        host.Frame();
        Assert.Equal("Enregistrer", FindAction(host, "save")!.TextContent);
        _ = avatar.SaveAsync();
        host.Frame();
        Assert.Equal(AvatarUploadState.Done, avatar.State);
        Assert.Equal("Photo mise à jour", avatar.LastAnnouncement);
        Assert.False(avatar.HasActiveAnimationTimer);

        // Light vs Dark rasterization differs cleanly
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Light });
        host.Frame();
        using var lightBmp = host.RenderBitmap();

        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Frame();
        using var darkBmp = host.RenderBitmap();

        int diff = ArcTestHost.CountDifferentPixels(lightBmp, darkBmp);
        Assert.True(diff > 1000, $"Expected Light and Dark renders to differ substantially, got {diff} px");

        // Switch to Full motion, trigger hover animation, then unmount cleanly -> zero timers left behind
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Light, MotionLevel = ArcMotionLevel.Full });
        avatar.MotionLevel = ArcMotionLevel.Full;
        host.MoveTo(host.FindBySlot("arc-avatar-upload-preview")!);
        host.Root.Unmount();
        Assert.False(avatar.HasActiveAnimationTimer);
        Assert.Empty(host.Diagnostics);
    }
}
