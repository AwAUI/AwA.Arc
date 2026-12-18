using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Pro;

/// <summary>
/// Official 1:1 Arc Pro circular avatar uploader and in-place cropper matching <c>TKCode.Arc/Editors/AvatarUpload</c>.
/// Features a retained <see cref="DrawingSurface"/> circular display stage (initials or Lucide user glyph fallback,
/// hover camera scrim, 90% upload inset inside a crisp radial progress ring, expanding settle pulse ring, inline error
/// and retry) paired with a retained 256 px circular cropper (even-odd dark vignette mask, drag rule-of-thirds grid,
/// iOS/Arc rubber-band overdrag with damped-spring snap-back, cursor-anchored wheel zoom, keyboard arrows/Shift/+/-/0,
/// and zero per-frame DOM rebuilds during all drag, zoom, progress, and settle animations).
/// </summary>
public sealed partial class AvatarUpload : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    // Discrete UI states (never mutated during Build() or during 60/120fps animation frames)
    private readonly State<AvatarUploadState?> _state = new((AvatarUploadState?)null);
    private readonly State<bool?> _hasPhoto = new((bool?)null);
    private readonly State<int> _presetIndex = new(0);
    private readonly State<string?> _errorMsg = new((string?)null);
    private readonly State<bool> _isDragOver = new(false);
    private readonly State<bool> _demoFailToggle = new(false);
    private readonly State<string> _liveAnnouncement = new(string.Empty);

    // Retained DrawingSurface & imperative DOM refs for zero-rebuild continuous animation
    private readonly Ref<Element> _stageSurfaceRef = new();
    private readonly Ref<Element> _cropSurfaceRef = new();
    private readonly Ref<Element> _cropStageHostRef = new();
    private readonly Ref<Element> _uploadStatusSurfaceRef = new();
    private readonly Ref<Element> _statusContainerRef = new();
    private readonly Ref<Element> _liveRegionRef = new();
    private readonly Ref<Element> _zoomSliderControlRef = new();
    private readonly Ref<Element> _zoomSliderTrackRef = new();
    private readonly Ref<Element> _zoomSliderFillRef = new();
    private readonly Ref<Element> _zoomSliderThumbRef = new();

    // Pure math, animation, and cached vector painter engines
    private readonly AvatarCropViewport _viewport = new();
    private readonly AvatarUploadAnimator _anim = new();
    private readonly AvatarUploadPainter _painter = new();

    // Committed photo state (rendered in circular display stage)
    private Bitmap? _committedBitmap;
    private Rect _committedSourceRect;
    private double _committedZoom = AvatarUploadTokens.DefaultPresetZoom;
    private double _committedOffsetX;
    private double _committedOffsetY;
    private int _committedPresetIndex;

    // Working edit session state
    private Bitmap? _workingBitmap;
    private string? _workingFileName;
    private string? _workingContentType;
    private bool _cropFocused;

    // Previous photo snapshot restored if an upload is cancelled
    private bool _beforeUploadHasPhoto;
    private Bitmap? _beforeUploadBitmap;
    private Rect _beforeUploadSourceRect;
    private double _beforeUploadZoom = AvatarUploadTokens.DefaultPresetZoom;
    private double _beforeUploadOffsetX;
    private double _beforeUploadOffsetY;
    private int _beforeUploadPresetIndex;

    // Upload lifecycle state
    private AvatarUploadRequest? _pendingRequest;
    private CancellationTokenSource? _uploadCts;
    private int _uploadGeneration;
    private double _reportedProgress;
    private int _announcedQuarterBucket;
    private IDisposable? _uploadSimTimer;

    // Active drag tracking (cropper & zoom slider)
    private long? _cropDragPointerId;
    private Point _cropDragLast;
    private long? _zoomDragPointerId;

    // Frame animation clock
    private IDisposable? _animTimer;
    private TimeSpan? _lastAnimClock;
    private int _surfacePaintVersion;
    private bool _initialized;
    private bool _wasEditing;
    private bool _readyNotified;
    private Bitmap? _lastExternalSource;
    private string _lastAnnouncement = string.Empty;

    // ────────────────────────── Public Parameters ──────────────────────────

    /// <summary>Heading shown beside the avatar circle (alias of <see cref="Label"/>).</summary>
    public string Name { get; set; } = "Profile photo";

    /// <summary>Optional <c>TKCode.Arc</c> alias for <see cref="Name"/>; takes precedence when non-null.</summary>
    public string? Label { get; set; }

    /// <summary>Explicit fallback initials shown when no photo is present and <see cref="DisplayName"/> is unset.</summary>
    public string Initials { get; set; } = "JB";

    /// <summary>Person's display name; computes 1–2 uppercase initials automatically when set.</summary>
    public string? DisplayName { get; set; }

    /// <summary>Helper line shown below the title (default backward-compatible copy).</summary>
    public string HelperText { get; set; } = "PNG, JPG or WebP, up to 5 MB";

    /// <summary>Optional <c>TKCode.Arc</c> description override; takes precedence over <see cref="HelperText"/> when set.</summary>
    public string? Description { get; set; }

    /// <summary>Diameter of the circular display stage in logical pixels (96 px by default).</summary>
    public double Size { get; set; } = AvatarUploadTokens.DefaultSize;

    /// <summary>Square output pixel side recorded in saved <see cref="AvatarUploadRequest"/> (512 by default).</summary>
    public int OutputSize { get; set; } = AvatarUploadTokens.DefaultOutputSize;

    /// <summary>Maximum zoom relative to covering zoom (4.0 by default).</summary>
    public double MaxZoom { get; set; } = AvatarUploadTokens.DefaultMaxZoom;

    /// <summary>Comma-separated accepted MIME types / extensions (e.g. <c>image/png,.jpg</c>); null uses default image types.</summary>
    public string? Accept { get; set; }

    /// <summary>Output format for saved payloads (<see cref="AvatarImageFormat.Auto"/> by default).</summary>
    public AvatarImageFormat OutputFormat { get; set; } = AvatarImageFormat.Auto;

    /// <summary>JPEG output quality 1..100 (92 by default).</summary>
    public int JpegQuality { get; set; } = 92;

    /// <summary>Whether the Remove action is visible when a photo is set (true by default).</summary>
    public bool AllowRemove { get; set; } = true;

    /// <summary>Maximum accepted file size in bytes (10 MB by default; null for unlimited).</summary>
    public long? MaxFileSize { get; set; } = AvatarUploadTokens.DefaultMaxFileSize;

    /// <summary>Optional external <see cref="Bitmap"/> image to display in the circle.</summary>
    public Bitmap? Source { get; set; }

    /// <summary>Whether the component starts with a default sample portrait photo (true by default for backward compatibility).</summary>
    public bool DefaultHasPhoto { get; set; } = true;

    /// <summary>Forces the next simulated upload attempt to fail (backward-compatible test/demo hook).</summary>
    public bool FailNextUpload { get; set; }

    /// <summary>Displays the sample photo switcher and upload failure simulation controls below the main card.</summary>
    public bool ShowDemoControls { get; set; }

    /// <summary>Custom curated presets replacing the built-in 4 portraits when non-empty.</summary>
    public IReadOnlyList<AvatarUploadPreset>? Presets { get; set; }

    /// <summary>Localized UI labels and screen-reader messages (English by default).</summary>
    private AvatarUploadLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public AvatarUploadLabels Labels
    {
        get => _labelsOverride ?? AvatarUploadLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Optional per-instance motion policy override (defaults to active <see cref="ArcThemeManager"/> level).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Optional async upload delegate; reports 0..1 progress and honors cancellation.</summary>
    public Func<AvatarUploadRequest, IProgress<double>, CancellationToken, Task>? UploadHandler { get; set; }

    /// <summary>Optional decoder used by <see cref="LoadBytesAsync"/> to turn image bytes into a <see cref="Bitmap"/>.</summary>
    public Func<byte[], Bitmap?>? ImageDecoder { get; set; }

    /// <summary>Raised with the committed crop transform after saving/uploading succeeds.</summary>
    public Action<AvatarUploadCrop>? OnSave { get; set; }

    /// <summary>Raised with the full <see cref="AvatarUploadRequest"/> as soon as framing is confirmed (before upload).</summary>
    public Action<AvatarUploadRequest>? OnCropped { get; set; }

    /// <summary>Raised when a file is refused due to type, size, or unreadable content.</summary>
    public Action<string, AvatarUploadRejection>? OnFileRejected { get; set; }

    /// <summary>Raised when the current photo is removed.</summary>
    public Action? OnRemove { get; set; }

    /// <summary>Raised whenever <see cref="State"/> transitions.</summary>
    public Action<AvatarUploadState>? OnStateChanged { get; set; }

    /// <summary>Raised once after initial mount with this component instance for imperative control or testing.</summary>
    public Action<AvatarUpload>? OnReady { get; set; }

    /// <summary>Additional Tailwind/CSS classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ────────────────────────── Live Inspection Properties ──────────────────────────

    /// <summary>Current lifecycle state.</summary>
    public AvatarUploadState State => _state.Peek() ?? InitialState();

    /// <summary>Current upload progress in [0, 1].</summary>
    public double Progress => _reportedProgress;

    /// <summary>Current error message when a file was refused or upload failed; null otherwise.</summary>
    public string? ErrorMessage => _errorMsg.Peek();

    /// <summary>True while a file drag-over state is active.</summary>
    public bool IsDragOver => _isDragOver.Peek();

    /// <summary>True when an avatar photo (bitmap or preset) is currently committed.</summary>
    public bool HasPhoto => _hasPhoto.Peek() ?? (Source is not null || DefaultHasPhoto);

    /// <summary>Effective initials displayed in the empty disc (empty string renders the Lucide User glyph).</summary>
    public string EffectiveInitials
    {
        get
        {
            if (DisplayName is not null)
            {
                return AvatarImageTypes.ComputeInitials(DisplayName);
            }
            return string.IsNullOrWhiteSpace(Initials) ? string.Empty : Initials.Trim();
        }
    }

    /// <summary>Current status text shown under the title (uploading percentage, error, drop hint, or description).</summary>
    public string StatusText => ResolveStatusText(State, _isDragOver.Peek(), _errorMsg.Peek(), _reportedProgress);

    /// <summary>Current live cropper relative zoom.</summary>
    public double CurrentZoom => _viewport.RelativeZoom;

    /// <summary>Current live cropper horizontal pan offset (stage pixels).</summary>
    public double CurrentOffsetX => _viewport.OffsetX;

    /// <summary>Current live cropper vertical pan offset (stage pixels).</summary>
    public double CurrentOffsetY => _viewport.OffsetY;

    /// <summary>Current live rubber-band horizontal stretch (stage pixels, 0 at rest).</summary>
    public double CurrentStretchX => _viewport.StretchX;

    /// <summary>Current live rubber-band vertical stretch (stage pixels, 0 at rest).</summary>
    public double CurrentStretchY => _viewport.StretchY;

    /// <summary>Current active sample preset index.</summary>
    public int CurrentPresetIndex => _presetIndex.Peek();

    /// <summary>Current settle pulse ring expansion progress [0..1].</summary>
    public double CurrentSettlePulse => _anim.SettlePulse;

    /// <summary>Current hover camera scrim opacity [0..1].</summary>
    public double CurrentHoverScrim => _anim.HoverScrim;

    /// <summary>Current circular photo inset scale (1.0 idle, 0.90 uploading/failed).</summary>
    public double CurrentInsetScale => _anim.InsetScale;

    /// <summary>Current drag rule-of-thirds grid opacity [0..1].</summary>
    public double CurrentDragGridAlpha => _anim.DragGridAlpha;

    /// <summary>Most recent polite assistive announcement emitted by this control.</summary>
    public string LastAnnouncement => _lastAnnouncement;

    /// <summary>Total number of times <see cref="Build"/> has executed (used to verify zero per-frame DOM rebuilds).</summary>
    public int BuildCount { get; private set; }

    /// <summary>True only while a frame animation timer is currently scheduled.</summary>
    public bool HasActiveAnimationTimer => _animTimer is not null;

    // ────────────────────────── Public Imperative API ──────────────────────────

    /// <summary>Opens the in-place cropper for the current photo or active sample preset.</summary>
    public void OpenEditor()
    {
        EnsureViewportInitialized();
        if (State == AvatarUploadState.Uploading)
        {
            return;
        }
        _errorMsg.Value = null;
        _anim.SetInsetActive(false, EffectiveMotion());
        _anim.JumpProgress(0.0);

        if (_committedBitmap is not null && !_committedBitmap.IsDisposed)
        {
            _workingBitmap = _committedBitmap;
            _viewport.MaxZoom = EffectiveMaxZoom();
            _viewport.Configure(AvatarUploadTokens.CropSize, AvatarUploadTokens.CropInset, _committedBitmap.Width, _committedBitmap.Height, _committedZoom);
            _viewport.Restore(_committedZoom, _committedOffsetX, _committedOffsetY);
        }
        else
        {
            _workingBitmap = null;
            _viewport.MaxZoom = EffectiveMaxZoom();
            double startZoom = HasPhoto ? Math.Max(1.0, _committedZoom) : AvatarUploadTokens.DefaultPresetZoom;
            _viewport.Configure(AvatarUploadTokens.CropSize, AvatarUploadTokens.CropInset, 512.0, 512.0, startZoom);
            if (HasPhoto)
            {
                _viewport.Restore(startZoom, _committedOffsetX, _committedOffsetY);
            }
        }
        _anim.JumpZoom(_viewport.RelativeZoom);
        SetState(AvatarUploadState.Editing);
        SyncZoomSliderVisuals();
        InvalidateCropper();
        InvalidateStage();
    }

    /// <summary>Opens the cropper for a specific curated preset portrait.</summary>
    public void EditPreset(int presetIndex)
    {
        EnsureViewportInitialized();
        if (State == AvatarUploadState.Uploading)
        {
            CancelUpload();
        }
        var presets = EffectivePresets();
        int idx = Math.Clamp(presetIndex, 0, presets.Count - 1);
        _presetIndex.Value = idx;
        _workingBitmap = null;
        _workingFileName = null;
        _workingContentType = null;
        _errorMsg.Value = null;
        _viewport.MaxZoom = EffectiveMaxZoom();
        _viewport.Configure(AvatarUploadTokens.CropSize, AvatarUploadTokens.CropInset, 512.0, 512.0, AvatarUploadTokens.DefaultPresetZoom);
        _anim.JumpZoom(_viewport.RelativeZoom);
        _anim.SetInsetActive(false, EffectiveMotion());
        SetState(AvatarUploadState.Editing);
        SyncZoomSliderVisuals();
        InvalidateCropper();
        InvalidateStage();
    }

    /// <summary>Opens the framing step for a <see cref="Bitmap"/> image already held by the application.</summary>
    public void Edit(Bitmap image, string? fileName = null)
    {
        ArgumentNullException.ThrowIfNull(image);
        EnsureViewportInitialized();
        EditBitmapCore(image, fileName, AvatarImageTypes.FromName(fileName));
    }

    /// <summary>
    /// Validates a file's size and magic bytes against <see cref="MaxFileSize"/> and <see cref="Accept"/>,
    /// decodes it when an <see cref="ImageDecoder"/> is supplied (or opens framing with a synthesized preview
    /// when bytes are valid), and reports structured rejections on mismatch.
    /// </summary>
    public Task LoadBytesAsync(byte[] data, string? fileName = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        EnsureViewportInitialized();
        var labels = EffectiveLabels();
        string name = string.IsNullOrWhiteSpace(fileName) ? labels.Picture : fileName;

        if (MaxFileSize is { } limit && data.Length > limit)
        {
            Reject(name, AvatarUploadRejection.Size);
            return Task.CompletedTask;
        }

        int headLen = Math.Min(data.Length, AvatarImageTypes.SniffLength);
        string? detectedMime = AvatarImageTypes.Detect(data.AsSpan(0, headLen), name);
        if (!AvatarImageTypes.Accepts(Accept, detectedMime, name))
        {
            Reject(name, AvatarUploadRejection.Type);
            return Task.CompletedTask;
        }

        if (ImageDecoder is { } decoder)
        {
            Bitmap? decoded;
            try
            {
                decoded = decoder(data);
            }
            catch (Exception)
            {
                decoded = null;
            }
            if (decoded is null)
            {
                Reject(name, AvatarUploadRejection.Unreadable);
                return Task.CompletedTask;
            }
            EditBitmapCore(decoded, name, detectedMime);
            return Task.CompletedTask;
        }

        if (data.Length == 0)
        {
            Reject(name, AvatarUploadRejection.Unreadable);
            return Task.CompletedTask;
        }

        // Valid image bytes without a custom decoder: enter framing mode with metadata preserved
        if (State == AvatarUploadState.Uploading)
        {
            CancelUpload();
        }
        _workingBitmap = null;
        _workingFileName = name;
        _workingContentType = detectedMime;
        _errorMsg.Value = null;
        _viewport.MaxZoom = EffectiveMaxZoom();
        _viewport.Configure(AvatarUploadTokens.CropSize, AvatarUploadTokens.CropInset, 512.0, 512.0, AvatarUploadTokens.DefaultPresetZoom);
        _anim.JumpZoom(_viewport.RelativeZoom);
        SetState(AvatarUploadState.Editing);
        SyncZoomSliderVisuals();
        InvalidateCropper();
        return Task.CompletedTask;
    }

    /// <summary>Validates a stream against <see cref="MaxFileSize"/> and <see cref="Accept"/> and enters framing mode.</summary>
    public async Task LoadAsync(Stream stream, string? fileName = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        EnsureViewportInitialized();
        string name = string.IsNullOrWhiteSpace(fileName) ? EffectiveLabels().Picture : fileName;

        if (MaxFileSize is { } limit && stream.CanSeek && stream.Length > limit)
        {
            Reject(name, AvatarUploadRejection.Size);
            return;
        }

        byte[]? data;
        try
        {
            data = await ReadLimitedAsync(stream, MaxFileSize).ConfigureAwait(false);
        }
        catch (Exception)
        {
            Reject(name, AvatarUploadRejection.Unreadable);
            return;
        }

        if (data is null)
        {
            Reject(name, AvatarUploadRejection.Size);
            return;
        }

        await LoadBytesAsync(data, name).ConfigureAwait(false);
    }

    /// <summary>Commits the current circular crop and starts upload (or applies immediately if motion is off and no handler).</summary>
    public Task SaveAsync()
    {
        EnsureViewportInitialized();
        if (State != AvatarUploadState.Editing)
        {
            return Task.CompletedTask;
        }

        // If a spring zoom step was just triggered on the same tick, finalize to its target before committing
        if (_anim.ZoomActive)
        {
            _viewport.ZoomTo(_anim.ZoomTarget);
            _anim.JumpZoom(_viewport.RelativeZoom);
        }

        var presets = EffectivePresets();
        int idx = Math.Clamp(_presetIndex.Peek(), 0, presets.Count - 1);
        var preset = presets[idx];
        Rect sourceRect = _viewport.ComputeCropRect();
        string label = !string.IsNullOrWhiteSpace(_workingFileName) ? _workingFileName! : preset.Name;

        bool png = OutputFormat switch
        {
            AvatarImageFormat.Png => true,
            AvatarImageFormat.Jpeg => false,
            _ => _workingContentType is null or "image/png",
        };
        string contentType = png ? "image/png" : "image/jpeg";

        var crop = new AvatarUploadCrop(label, _viewport.RelativeZoom, _viewport.OffsetX, _viewport.OffsetY, idx);
        var request = new AvatarUploadRequest(crop, sourceRect, _workingFileName, contentType, bytes: null, image: _workingBitmap);

        // Snapshot previous committed state so CancelUpload restores it faithfully
        SnapshotBeforeUpload();

        // Apply new framed photo visually right away (behind the upload scrim/ring)
        _committedBitmap = _workingBitmap;
        _committedSourceRect = sourceRect;
        _committedZoom = crop.Zoom;
        _committedOffsetX = crop.OffsetX;
        _committedOffsetY = crop.OffsetY;
        _committedPresetIndex = idx;
        _hasPhoto.Value = true;
        _errorMsg.Value = null;

        _workingBitmap = null;
        _workingFileName = null;
        _workingContentType = null;

        OnCropped?.Invoke(request);

        if (UploadHandler is not null)
        {
            return RunExternalUploadAsync(request);
        }

        StartSimulatedUpload(request, failThisAttempt: FailNextUpload || _demoFailToggle.Peek());
        return Task.CompletedTask;
    }

    /// <summary>Leaves the framing step without altering the committed picture.</summary>
    public void CancelEdit()
    {
        EnsureViewportInitialized();
        if (State != AvatarUploadState.Editing)
        {
            return;
        }
        _workingBitmap = null;
        _workingFileName = null;
        _workingContentType = null;
        _anim.StopStretch();
        _anim.SetDragGrid(false, ArcMotionLevel.Off);
        SetState(HasPhoto ? AvatarUploadState.Done : AvatarUploadState.Empty);
        InvalidateStage();
    }

    /// <summary>Removes the current picture and returns to the empty initials/glyph state.</summary>
    public void Remove()
    {
        EnsureViewportInitialized();
        if (State == AvatarUploadState.Uploading)
        {
            CancelUpload();
        }
        if (!HasPhoto && State != AvatarUploadState.Failed)
        {
            return;
        }

        _pendingRequest = null;
        _committedBitmap = null;
        _committedSourceRect = default;
        _committedZoom = AvatarUploadTokens.DefaultPresetZoom;
        _committedOffsetX = 0.0;
        _committedOffsetY = 0.0;
        _errorMsg.Value = null;
        _reportedProgress = 0.0;
        _anim.JumpProgress(0.0);
        _anim.SetInsetActive(false, EffectiveMotion());
        _anim.ClearSettlePulse();
        _hasPhoto.Value = false;
        SetState(AvatarUploadState.Empty);
        Announce(EffectiveLabels().Removed, rebuildLiveRegion: true);
        OnRemove?.Invoke();
        InvalidateStage();
    }

    /// <summary>Retries the last failed upload.</summary>
    public Task RetryAsync()
    {
        EnsureViewportInitialized();
        if (State != AvatarUploadState.Failed || _pendingRequest is null)
        {
            return Task.CompletedTask;
        }
        _errorMsg.Value = null;
        _demoFailToggle.Value = false;

        if (UploadHandler is not null)
        {
            return RunExternalUploadAsync(_pendingRequest);
        }

        StartSimulatedUpload(_pendingRequest, failThisAttempt: false);
        return Task.CompletedTask;
    }

    /// <summary>Cancels an in-flight or failed upload and restores the previous picture.</summary>
    public void CancelUpload()
    {
        EnsureViewportInitialized();
        var state = State;
        if (state is not (AvatarUploadState.Uploading or AvatarUploadState.Failed))
        {
            return;
        }

        ++_uploadGeneration;
        _uploadSimTimer?.Dispose();
        _uploadSimTimer = null;
        if (_uploadCts is not null)
        {
            _uploadCts.Cancel();
            _uploadCts.Dispose();
            _uploadCts = null;
        }

        _pendingRequest = null;
        RestoreBeforeUpload();
        _errorMsg.Value = null;
        _reportedProgress = 0.0;
        _anim.JumpProgress(0.0);
        _anim.SetInsetActive(false, EffectiveMotion());
        SetState(HasPhoto ? AvatarUploadState.Done : AvatarUploadState.Empty);
        EnsureAnimationLoopIfNeeded();
        InvalidateStage();
    }

    /// <summary>Reports app-driven upload progress in [0, 1] and enters Uploading state.</summary>
    public void ReportProgress(double progress)
    {
        EnsureViewportInitialized();
        if (State == AvatarUploadState.Editing)
        {
            return;
        }
        double clamped = Math.Clamp(progress, 0.0, 1.0);
        if (State != AvatarUploadState.Uploading)
        {
            SnapshotBeforeUpload();
            _announcedQuarterBucket = 0;
            _errorMsg.Value = null;
            _anim.SetInsetActive(true, EffectiveMotion());
            SetState(AvatarUploadState.Uploading);
        }
        _reportedProgress = clamped;
        _anim.AnimateProgressTo(clamped, EffectiveMotion());
        AnnounceProgressQuarter(clamped);
        EnsureAnimationLoopIfNeeded();
        SyncUploadStatusAttributes();
        InvalidateStage();
        InvalidateUploadStatus();
    }

    /// <summary>Completes an app-driven upload successfully and triggers the settle pulse ring.</summary>
    public void CompleteUpload()
    {
        EnsureViewportInitialized();
        var state = State;
        if (state is not (AvatarUploadState.Uploading or AvatarUploadState.Failed))
        {
            return;
        }
        _reportedProgress = 1.0;
        _pendingRequest = null;
        _errorMsg.Value = null;
        _anim.JumpProgress(0.0);
        _anim.SetInsetActive(false, EffectiveMotion());
        _anim.TriggerSettlePulse(EffectiveMotion());
        SetState(HasPhoto ? AvatarUploadState.Done : AvatarUploadState.Empty);
        Announce(EffectiveLabels().Uploaded, rebuildLiveRegion: true);
        EnsureAnimationLoopIfNeeded();
        InvalidateStage();
    }

    /// <summary>Transitions an in-flight app-driven upload to the Failed state with an inline error.</summary>
    public void FailUpload(string? reason = null)
    {
        EnsureViewportInitialized();
        if (State != AvatarUploadState.Uploading)
        {
            return;
        }
        string message = string.IsNullOrWhiteSpace(reason) ? EffectiveLabels().UploadFailed : reason;
        _errorMsg.Value = message;
        SetState(AvatarUploadState.Failed);
        Announce(message, rebuildLiveRegion: true);
        InvalidateStage();
    }

    /// <summary>Sets drag-over visual state (accent dashed circle + DropHint status line).</summary>
    public void SetDragOver(bool dragOver)
    {
        EnsureViewportInitialized();
        var state = State;
        bool allowed = state is not (AvatarUploadState.Uploading or AvatarUploadState.Editing);
        bool next = dragOver && allowed;
        if (_isDragOver.Peek() != next)
        {
            _isDragOver.Value = next;
            InvalidateStage();
        }
    }

    /// <summary>Zooms the cropper to <paramref name="relativeZoom"/> around an optional stage-space anchor (zero DOM rebuilds).</summary>
    public void ZoomTo(double relativeZoom, Point? anchor = null)
    {
        EnsureViewportInitialized();
        _viewport.MaxZoom = EffectiveMaxZoom();
        _viewport.ZoomTo(relativeZoom, anchor);
        _anim.JumpZoom(_viewport.RelativeZoom);
        SyncZoomSliderVisuals();
        InvalidateCropper();
    }

    /// <summary>Steps cropper zoom by +/- <see cref="AvatarUploadTokens.ZoomStep"/> on a Snappy spring (zero DOM rebuilds).</summary>
    public void StepZoom(int direction)
    {
        EnsureViewportInitialized();
        if (direction == 0) return;
        double maxZoom = EffectiveMaxZoom();
        _viewport.MaxZoom = maxZoom;
        double baseZoom = _anim.ZoomActive ? _anim.ZoomTarget : _viewport.RelativeZoom;
        double target = Math.Clamp(baseZoom + Math.Sign(direction) * AvatarUploadTokens.ZoomStep, 1.0, maxZoom);
        var motion = EffectiveMotion();

        if (motion != ArcMotionLevel.Full || Root?.Clock is null)
        {
            _viewport.ZoomTo(target);
            _anim.JumpZoom(target);
            SyncZoomSliderVisuals();
            InvalidateCropper();
            return;
        }

        _anim.AnimateZoomTo(_viewport.RelativeZoom, target, motion);
        EnsureAnimationLoopIfNeeded();
        SyncZoomSliderVisuals();
        InvalidateCropper();
    }

    /// <summary>Pans the cropper by screen pixels and clamps inside image bounds (zero DOM rebuilds).</summary>
    public void PanBy(double dx, double dy)
    {
        EnsureViewportInitialized();
        _anim.StopStretch();
        _viewport.PanBy(dx, dy);
        InvalidateCropper();
    }

    /// <summary>Centers the cropper at the initial covering zoom (zero DOM rebuilds).</summary>
    public void ResetCrop()
    {
        EnsureViewportInitialized();
        _anim.StopStretch();
        double defaultZoom = _workingBitmap is not null ? 1.0 : AvatarUploadTokens.DefaultPresetZoom;
        _viewport.Reset(defaultZoom);
        _anim.JumpZoom(_viewport.RelativeZoom);
        SyncZoomSliderVisuals();
        InvalidateCropper();
    }

    /// <summary>Returns the exact square of the working image framed inside the crop circle.</summary>
    public Rect ComputeCropRect() => _viewport.ComputeCropRect();

    // ────────────────────────── Lifecycle & Build ──────────────────────────

    protected override void OnUnmount()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _lastAnimClock = null;
        _uploadSimTimer?.Dispose();
        _uploadSimTimer = null;
        if (_uploadCts is not null)
        {
            _uploadCts.Cancel();
            _uploadCts.Dispose();
            _uploadCts = null;
        }
    }

    protected override Node Build()
    {
        BuildCount++;
        var tokens = ArcThemeManager.Tokens;
        _ = _labelsOverride is null ? AvatarUploadLabels.FromLocalization(ArcLocalization.ResolveManager(this)) : null;
        var labels = EffectiveLabels();
        var presets = EffectivePresets();

        EnsureViewportInitialized();

        // Sync external Source bitmap without writing State<T> inside Build()
        Bitmap? externalSource = Source;
        if (!ReferenceEquals(externalSource, _lastExternalSource))
        {
            _lastExternalSource = externalSource;
            _committedBitmap = externalSource;
            if (externalSource is not null)
            {
                _committedSourceRect = new Rect(0, 0, externalSource.Width, externalSource.Height);
                _committedZoom = 1.0;
            }
            UseEffect(() =>
            {
                if (externalSource is not null)
                {
                    _hasPhoto.Value = true;
                    if (State == AvatarUploadState.Empty)
                    {
                        _state.Value = AvatarUploadState.Done;
                    }
                }
                else if (!DefaultHasPhoto && State == AvatarUploadState.Done)
                {
                    _hasPhoto.Value = false;
                    _state.Value = AvatarUploadState.Empty;
                }
                return null;
            }, externalSource);
        }

        _viewport.MaxZoom = EffectiveMaxZoom();
        _surfacePaintVersion++;

        // Subscribe only to discrete states — NEVER read any continuous animation value or write State<T> here!
        AvatarUploadState state = _state.Value ?? InitialState();
        bool hasPhoto = _hasPhoto.Value ?? (externalSource is not null || DefaultHasPhoto);
        int presetIdx = Math.Clamp(_presetIndex.Value, 0, presets.Count - 1);
        string? errorMsg = _errorMsg.Value;
        bool isDragOver = _isDragOver.Value;
        bool demoFail = _demoFailToggle.Value;
        string liveText = _liveAnnouncement.Value;

        bool editing = state == AvatarUploadState.Editing;
        bool uploading = state == AvatarUploadState.Uploading;
        bool failed = state == AvatarUploadState.Failed;
        bool isError = failed || (!string.IsNullOrEmpty(errorMsg) && !isDragOver && !uploading);

        float stageSize = (float)Math.Clamp(Size, 40.0, 220.0);
        string sizePx = stageSize.ToString("0.##", CultureInfo.InvariantCulture) + "px";
        string headingText = Label ?? Name;
        string statusText = ResolveStatusText(state, isDragOver, errorMsg, _reportedProgress);

        // Notify OnReady once after mount
        if (!_readyNotified && OnReady is not null)
        {
            _readyNotified = true;
            var readyCallback = OnReady;
            UseEffect(() =>
            {
                readyCallback(this);
                return null;
            });
        }

        // 1. Retained circular Avatar Stage DrawingSurface (ClipToBounds=false so outer progress ring & settle pulse render cleanly)
        var stageSurface = new DrawingSurface(PaintStageSurface)
        {
            Ref = _stageSurfaceRef,
            Width = stageSize,
            Height = stageSize,
            ClipToBounds = false,
            PaintVersion = _surfacePaintVersion,
            Class = "block shrink-0 pointer-events-none",
        };

        var stageTrigger = new UIButton
        {
            Class = ArcProParts.Cn(
                "relative inline-flex shrink-0 items-center justify-center rounded-pill border-0 bg-transparent p-0 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                uploading ? "cursor-default" : "cursor-pointer arc-press-96"),
            Style = $"width: {sizePx}; height: {sizePx};",
            OnClick = _ =>
            {
                if (State is AvatarUploadState.Empty or AvatarUploadState.Done or AvatarUploadState.Failed)
                {
                    OpenEditor();
                }
            },
            OnPointerEnter = _ => HandleStageHover(true),
            OnPointerLeave = _ => HandleStageHover(false),
            Children = [stageSurface],
        };
        stageTrigger.Attributes["type"] = "button";
        stageTrigger.Attributes["data-slot"] = "arc-avatar-upload-preview";
        stageTrigger.Attributes["data-initials"] = EffectiveInitials;
        stageTrigger.Attributes["data-has-photo"] = hasPhoto ? "true" : "false";
        stageTrigger.Attributes["aria-label"] = hasPhoto
            ? $"{labels.Change} {labels.Picture.ToLowerInvariant()}"
            : labels.Upload;

        // 2. Status line: retained DrawingSurface during Uploading (0 DOM rebuilds per frame!), static UIText otherwise
        Node statusNode;
        if (uploading)
        {
            statusNode = new Div
            {
                Ref = _statusContainerRef,
                Class = "flex h-[18px] items-center",
                Children =
                [
                    new DrawingSurface(PaintUploadStatusSurface)
                    {
                        Ref = _uploadStatusSurfaceRef,
                        Width = 220f,
                        Height = 18f,
                        PaintVersion = _surfacePaintVersion,
                        Class = "block",
                    },
                ],
            };
            ((ElementNode)statusNode).Attributes["data-slot"] = "arc-avatar-upload-status";
            ((ElementNode)statusNode).Attributes["data-status-text"] = statusText;
            ((ElementNode)statusNode).Attributes["aria-label"] = statusText;
        }
        else if (isError && !string.IsNullOrEmpty(errorMsg))
        {
            var errDiv = new Div
            {
                Ref = _statusContainerRef,
                Class = "flex items-center gap-1.5 text-xs text-danger",
                Children =
                [
                    ArcProParts.Glyph(ArcIcons.CircleAlert, "size-3.5 shrink-0"),
                    new UIText(errorMsg),
                ],
            };
            errDiv.Attributes["data-slot"] = "arc-avatar-upload-status";
            errDiv.Attributes["data-error"] = "true";
            statusNode = errDiv;
        }
        else
        {
            var txt = new UIText(statusText)
            {
                Ref = _statusContainerRef,
                Class = isDragOver ? "text-xs font-medium text-accent" : "text-xs text-muted",
            };
            txt.Attributes["data-slot"] = "arc-avatar-upload-status";
            statusNode = txt;
        }

        // 3. Contextual header actions matching TKCode.Arc states
        var actions = new NodeList();
        if (failed)
        {
            var retryBtn = new ArcButton
            {
                Variant = ButtonVariant.Primary,
                Size = ControlSize.Small,
                OnClick = e => { _ = RetryAsync(); },
                Rest = new AttributeDictionary { ["data-avatar-action"] = "retry" },
                Children = [new UIText(labels.Retry)],
            };
            actions.Add(retryBtn);

            var cancelBtn = new ArcButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ControlSize.Small,
                OnClick = _ => CancelUpload(),
                Rest = new AttributeDictionary { ["data-avatar-action"] = "cancel-upload" },
                Children = [new UIText(labels.Cancel)],
            };
            actions.Add(cancelBtn);
        }
        else if (uploading)
        {
            var cancelUploadBtn = new ArcButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ControlSize.Small,
                OnClick = _ => CancelUpload(),
                Rest = new AttributeDictionary { ["data-avatar-action"] = "cancel-upload" },
                Children = [new UIText(labels.CancelUpload)],
            };
            actions.Add(cancelUploadBtn);
        }
        else
        {
            var pickBtn = new ArcButton
            {
                Variant = ButtonVariant.Secondary,
                Size = ControlSize.Small,
                OnClick = _ =>
                {
                    if (State == AvatarUploadState.Editing)
                    {
                        CancelEdit();
                    }
                    else
                    {
                        OpenEditor();
                    }
                },
                Rest = new AttributeDictionary { ["data-avatar-action"] = "pick" },
                Children = [new UIText(editing ? labels.Cancel : (hasPhoto ? labels.Change : labels.Upload))],
            };
            actions.Add(pickBtn);

            if (hasPhoto && AllowRemove && !editing)
            {
                var removeBtn = new ArcButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ControlSize.Small,
                    OnClick = _ => Remove(),
                    Rest = new AttributeDictionary { ["data-avatar-action"] = "remove" },
                    Children = [new UIText(labels.Remove)],
                };
                actions.Add(removeBtn);
            }
        }

        var headerInfo = new Div
        {
            Class = "flex min-w-0 flex-1 flex-col gap-0.5",
            Children =
            [
                new UIText(headingText) { Class = "text-sm font-semibold text-foreground" },
                statusNode,
                new Div { Class = "mt-2.5 flex flex-wrap items-center gap-2", Children = actions },
            ],
        };

        var headerRow = new Div
        {
            Class = "flex items-center gap-5",
            Children = [stageTrigger, headerInfo],
        };

        // 4. In-place 256px circular crop editor (instant under MotionLevel.Off, spring disclosure otherwise)
        bool motionOff = EffectiveMotion() == ArcMotionLevel.Off;
        Node? editorBody = (editing || (!motionOff && _wasEditing))
            ? BuildCropEditor(labels, presets, presetIdx)
            : null;
        _wasEditing = editing;

        var rootChildren = new NodeList { headerRow };
        if (motionOff)
        {
            if (editing && editorBody is not null)
            {
                rootChildren.Add(editorBody);
            }
        }
        else
        {
            rootChildren.Add(new ArcSpringDisclosure
            {
                IsOpen = editing,
                Spring = ArcSpring.Smooth,
                Children = editorBody is null ? null : [editorBody],
            });
        }

        // 5. Optional demo strip ("Sample photos" + "Try a failure: 12 MB photo / PDF file / Fail next upload")
        if (ShowDemoControls)
        {
            rootChildren.Add(BuildDemoControls(presets, presetIdx, demoFail));
        }

        // 6. Polite live region for assistive technology announcements
        var liveRegion = new Div
        {
            Ref = _liveRegionRef,
            Class = "sr-only",
            Children = [new UIText(liveText)],
        };
        liveRegion.Attributes["role"] = "status";
        liveRegion.Attributes["aria-live"] = "polite";
        liveRegion.Attributes["aria-atomic"] = "true";
        liveRegion.Attributes["data-slot"] = "arc-avatar-upload-live";
        liveRegion.Attributes["data-announcement"] = _lastAnnouncement;
        rootChildren.Add(liveRegion);

        var root = ArcProParts.Style(
            new Div
            {
                OnKeyDown = e =>
                {
                    if (e.PhysicalKey == PhysicalKey.Escape && State == AvatarUploadState.Editing)
                    {
                        e.StopPropagation();
                        CancelEdit();
                    }
                },
                Children = rootChildren,
            },
            "arc-avatar-upload",
            "flex w-full max-w-[460px] flex-col rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground",
            Class,
            Rest);

        root.Attributes["data-state"] = state switch
        {
            AvatarUploadState.Empty => "empty",
            AvatarUploadState.Editing => "editing",
            AvatarUploadState.Uploading => "uploading",
            AvatarUploadState.Failed => "failed",
            _ => "done",
        };
        if (isError) root.Attributes["data-error"] = "true";
        if (isDragOver) root.Attributes["data-dragover"] = "true";
        if (!AllowRemove) root.Attributes["data-no-remove"] = "true";
        if (MotionLevel is { } ml)
        {
            root.Attributes["data-arc-motion"] = ml switch
            {
                ArcMotionLevel.Reduced => "reduced",
                ArcMotionLevel.Off => "off",
                _ => "full",
            };
        }

        return root;
    }

    private Node BuildCropEditor(AvatarUploadLabels labels, IReadOnlyList<AvatarUploadPreset> presets, int activePresetIdx)
    {
        float cropSize = (float)AvatarUploadTokens.CropSize;
        double maxZoom = EffectiveMaxZoom();
        double currentZoom = Math.Clamp(_viewport.RelativeZoom, 1.0, maxZoom);
        double pct = maxZoom > 1.0 ? (currentZoom - 1.0) / (maxZoom - 1.0) * 100.0 : 0.0;
        string pctStr = pct.ToString("0.####", CultureInfo.InvariantCulture) + "%";

        var cropCanvas = new DrawingSurface(PaintCropperSurface)
        {
            Ref = _cropSurfaceRef,
            Width = cropSize,
            Height = cropSize,
            PaintVersion = _surfacePaintVersion,
            Class = "block size-[256px] pointer-events-none",
        };

        var cropStage = new Div
        {
            Ref = _cropStageHostRef,
            TabIndex = 0,
            Class = "relative mx-auto size-[256px] overflow-hidden rounded-panel border border-border bg-surface-muted cursor-grab active:cursor-grabbing select-none touch-none outline-none",
            OnPointerDown = OnCropPointerDown,
            OnPointerMove = OnCropPointerMove,
            OnPointerUp = OnCropPointerUp,
            OnPointerCancel = OnCropPointerUp,
            OnWheel = OnCropWheel,
            OnKeyDown = OnCropKeyDown,
            OnFocus = _ =>
            {
                _cropFocused = true;
                InvalidateCropper();
            },
            OnBlur = _ =>
            {
                _cropFocused = false;
                InvalidateCropper();
            },
            Children =
            [
                cropCanvas,
                new Span(labels.DragHint)
                {
                    Class = "pointer-events-none absolute bottom-2.5 left-1/2 -translate-x-1/2 whitespace-nowrap rounded-pill bg-background/80 px-2.5 py-0.5 text-[11px] font-medium text-foreground",
                },
            ],
        };
        cropStage.Attributes["role"] = "application";
        cropStage.Attributes["data-slot"] = "arc-avatar-upload-crop";
        cropStage.Attributes["aria-label"] = labels.CropArea;
        cropStage.Attributes["aria-description"] = labels.CropHelp;

        // Zero-rebuild Zoom controls row: ZoomOut button + imperative Slider + ZoomIn button
        var zoomOutBtn = new UIButton
        {
            Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-control border border-border bg-surface p-0 text-secondary arc-press-96 hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => StepZoom(-1),
            Children = [ArcProParts.Glyph(ArcIcons.ZoomOut, "size-4 pointer-events-none")],
        };
        zoomOutBtn.Attributes["type"] = "button";
        zoomOutBtn.Attributes["data-slot"] = "arc-avatar-upload-zoom-out";
        zoomOutBtn.Attributes["aria-label"] = labels.ZoomOut;

        var zoomInBtn = new UIButton
        {
            Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-control border border-border bg-surface p-0 text-secondary arc-press-96 hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => StepZoom(1),
            Children = [ArcProParts.Glyph(ArcIcons.ZoomIn, "size-4 pointer-events-none")],
        };
        zoomInBtn.Attributes["type"] = "button";
        zoomInBtn.Attributes["data-slot"] = "arc-avatar-upload-zoom-in";
        zoomInBtn.Attributes["aria-label"] = labels.ZoomIn;

        var sliderFill = new Div
        {
            Ref = _zoomSliderFillRef,
            Class = "pointer-events-none absolute inset-y-0 left-0 rounded-pill bg-control-fill",
            Style = "width: " + pctStr,
        };
        sliderFill.Attributes["data-slot"] = "arc-slider-fill";

        var sliderTrack = new Div
        {
            Ref = _zoomSliderTrackRef,
            Class = "relative h-1.5 w-full grow overflow-hidden rounded-pill bg-control-track",
            Children = [sliderFill],
        };
        sliderTrack.Attributes["data-slot"] = "arc-slider-track";

        var sliderThumb = new Div
        {
            Ref = _zoomSliderThumbRef,
            Class = "pointer-events-none absolute top-1/2 flex shrink-0 items-center justify-center",
            Style = "left: " + pctStr + "; transform: translate(-50%, -50%)",
            Children =
            [
                new Div { Class = "size-[20px] rounded-pill border border-border-subtle bg-control-thumb shadow-thumb" },
            ],
        };
        sliderThumb.Attributes["data-slot"] = "arc-slider-thumb";

        var sliderControl = new UIButton
        {
            Ref = _zoomSliderControlRef,
            Role = Role.Slider,
            Class = "relative flex h-7 w-full min-w-0 flex-1 touch-none items-center rounded-pill border-0 bg-transparent px-2.5 py-0 select-none outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnPointerDown = OnZoomSliderPointerDown,
            OnPointerMove = OnZoomSliderPointerMove,
            OnPointerUp = OnZoomSliderPointerUp,
            OnPointerCancel = OnZoomSliderPointerUp,
            OnKeyDown = OnZoomSliderKeyDown,
            Children =
            [
                new Div
                {
                    Class = "relative flex h-6 w-full flex-1 items-center",
                    Children = [sliderTrack, sliderThumb],
                },
            ],
        };
        sliderControl.Attributes["type"] = "button";
        sliderControl.Attributes["data-slot"] = "arc-avatar-upload-zoom-slider";
        sliderControl.Attributes["aria-label"] = labels.Zoom;
        sliderControl.Attributes["aria-orientation"] = "horizontal";
        sliderControl.Attributes["aria-valuemin"] = "1";
        sliderControl.Attributes["aria-valuemax"] = maxZoom.ToString("0.##", CultureInfo.InvariantCulture);
        sliderControl.Attributes["aria-valuenow"] = currentZoom.ToString("0.###", CultureInfo.InvariantCulture);

        var zoomRow = new Div
        {
            Class = "mx-auto flex w-[256px] items-center gap-2",
            Children = [zoomOutBtn, sliderControl, zoomInBtn],
        };

        var editorChildren = new NodeList { cropStage, zoomRow };

        // Preset switcher chips inside editor when working with sample portraits
        if (_workingBitmap is null && presets.Count > 1)
        {
            var presetButtons = new NodeList(presets.Count);
            for (int i = 0; i < presets.Count; i++)
            {
                int idx = i;
                var preset = presets[i];
                bool selected = idx == activePresetIdx;
                var pBtn = new UIButton(preset.Initials)
                {
                    Key = "ed-preset-" + idx.ToString(CultureInfo.InvariantCulture),
                    Class = ArcProParts.Cn(
                        "inline-flex size-7 items-center justify-center rounded-pill border text-[11px] font-semibold arc-press-96 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        selected
                            ? "border-accent bg-accent-subtle text-accent"
                            : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
                    OnClick = _ =>
                    {
                        _presetIndex.Value = idx;
                        InvalidateCropper();
                    },
                };
                pBtn.Attributes["type"] = "button";
                pBtn.Attributes["data-slot"] = "arc-avatar-upload-preset";
                pBtn.Attributes["aria-label"] = preset.Name;
                pBtn.Attributes["aria-pressed"] = selected ? "true" : "false";
                presetButtons.Add(pBtn);
            }

            editorChildren.Add(new Div
            {
                Class = "mx-auto flex w-[256px] items-center justify-center gap-2",
                Children = presetButtons,
            });
        }

        // Footer actions: Cancel + Save (and optional Remove when photo exists)
        var footerButtons = new NodeList();
        if (HasPhoto && AllowRemove)
        {
            var removeInEditor = new ArcButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ControlSize.Small,
                Class = "mr-auto",
                OnClick = _ => Remove(),
                Rest = new AttributeDictionary { ["data-avatar-action"] = "editor-remove" },
                Children = [new UIText(labels.Remove)],
            };
            footerButtons.Add(removeInEditor);
        }

        var cancelEditBtn = new ArcButton
        {
            Variant = ButtonVariant.Secondary,
            Size = ControlSize.Small,
            OnClick = _ => CancelEdit(),
            Rest = new AttributeDictionary { ["data-avatar-action"] = "cancel-edit" },
            Children = [new UIText(labels.Cancel)],
        };
        footerButtons.Add(cancelEditBtn);

        var saveBtn = new ArcButton
        {
            Variant = ButtonVariant.Primary,
            Size = ControlSize.Small,
            OnClick = e => { _ = SaveAsync(); },
            Rest = new AttributeDictionary { ["data-avatar-action"] = "save" },
            Children = [new UIText(labels.Save)],
        };
        footerButtons.Add(saveBtn);

        editorChildren.Add(new Div
        {
            Class = "mx-auto flex w-[256px] items-center justify-end gap-2 pt-1",
            Children = footerButtons,
        });

        return new Div
        {
            Class = "mt-4 flex flex-col gap-3 border-t border-border-subtle pt-4",
            Children = editorChildren,
        };
    }

    private Node BuildDemoControls(IReadOnlyList<AvatarUploadPreset> presets, int activePresetIdx, bool demoFail)
    {
        var sampleBtns = new NodeList(presets.Count);
        for (int i = 0; i < presets.Count; i++)
        {
            int idx = i;
            var p = presets[i];
            string firstName = p.Name.Split(' ')[0];
            var sb = new UIButton(firstName)
            {
                Key = "smp-" + idx.ToString(CultureInfo.InvariantCulture),
                Class = ArcProParts.Cn(
                    "h-7 rounded-pill border px-2.5 text-xs font-medium arc-press-96 cursor-pointer",
                    idx == activePresetIdx
                        ? "border-accent/50 bg-accent-subtle text-accent"
                        : "border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => EditPreset(idx),
            };
            sb.Attributes["type"] = "button";
            sb.Attributes["data-slot"] = "arc-avatar-upload-sample";
            sampleBtns.Add(sb);
        }

        var err12Mb = new UIButton("12 MB photo")
        {
            Class = "h-7 rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-danger-subtle hover:text-danger arc-press-96 cursor-pointer",
            OnClick = _ =>
            {
                if (State == AvatarUploadState.Editing)
                {
                    CancelEdit();
                }
                Reject("studio-portrait.jpg", AvatarUploadRejection.Size);
            },
        };
        err12Mb.Attributes["type"] = "button";
        err12Mb.Attributes["data-slot"] = "arc-avatar-upload-demo-oversize";

        var errPdf = new UIButton("PDF file")
        {
            Class = "h-7 rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-danger-subtle hover:text-danger arc-press-96 cursor-pointer",
            OnClick = e =>
            {
                if (State == AvatarUploadState.Editing)
                {
                    CancelEdit();
                }
                // Feed real PDF magic bytes disguised with a .png extension to exercise magic-byte sniffing
                _ = LoadBytesAsync("%PDF-1.7\n%fake-image"u8.ToArray(), "invoice.pdf");
            },
        };
        errPdf.Attributes["type"] = "button";
        errPdf.Attributes["data-slot"] = "arc-avatar-upload-demo-pdf";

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
        failToggle.Attributes["data-slot"] = "arc-avatar-upload-demo-fail";

        return new Div
        {
            Class = "mt-4 flex flex-col gap-2.5 border-t border-border-subtle pt-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-1.5",
                    Children = [new Span("Sample photos") { Class = "mr-1 text-[11px] font-medium text-muted" }, ..sampleBtns],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center gap-1.5",
                    Children = [new Span("Try a failure") { Class = "mr-1 text-[11px] font-medium text-muted" }, err12Mb, errPdf, failToggle],
                },
            ],
        };
    }

    // ────────────────────────── Cropper Input (Zero DOM Rebuilds) ──────────────────────────

    private void OnCropPointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left && (e.PointerType == PointerType.Mouse || e.Button != PointerButtons.None))
        {
            return;
        }
        if (e.CurrentTarget is not { } host)
        {
            return;
        }

        host.SetPointerCapture(e.PointerId);
        host.Focus();
        _cropFocused = true;

        // If a zoom step or snap-back spring is in flight, absorb current position seamlessly
        if (_anim.StretchActive)
        {
            _viewport.StretchX = _anim.StretchX;
            _viewport.StretchY = _anim.StretchY;
            _anim.StopStretch(_viewport.StretchX, _viewport.StretchY);
        }
        if (_anim.ZoomActive)
        {
            _viewport.ZoomTo(_anim.ZoomValue);
            _anim.JumpZoom(_viewport.RelativeZoom);
        }

        _viewport.BeginDrag();
        _cropDragPointerId = e.PointerId;
        _cropDragLast = e.Position;
        _anim.SetDragGrid(true, EffectiveMotion());
        EnsureAnimationLoopIfNeeded();
        InvalidateCropper();
    }

    private void OnCropPointerMove(PointerEvent e)
    {
        if (_cropDragPointerId != e.PointerId)
        {
            return;
        }
        double dx = e.Position.X - _cropDragLast.X;
        double dy = e.Position.Y - _cropDragLast.Y;
        _cropDragLast = e.Position;

        _viewport.DragBy(dx, dy);
        InvalidateCropper();
    }

    private void OnCropPointerUp(PointerEvent e)
    {
        if (_cropDragPointerId != e.PointerId)
        {
            return;
        }
        _cropDragPointerId = null;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        _viewport.EndDrag();

        var motion = EffectiveMotion();
        _anim.SetDragGrid(false, motion);

        double sx = _viewport.StretchX;
        double sy = _viewport.StretchY;
        if (Math.Abs(sx) > 0.05 || Math.Abs(sy) > 0.05)
        {
            if (motion == ArcMotionLevel.Off || Root?.Clock is null)
            {
                _viewport.StretchX = 0.0;
                _viewport.StretchY = 0.0;
                _anim.StopStretch();
            }
            else
            {
                _anim.AnimateStretchToZero(sx, sy, motion);
            }
        }
        else
        {
            _viewport.StretchX = 0.0;
            _viewport.StretchY = 0.0;
            _anim.StopStretch();
        }

        EnsureAnimationLoopIfNeeded();
        InvalidateCropper();
    }

    private void OnCropWheel(WheelEvent e)
    {
        if (MathF.Abs(e.DeltaY) < 1e-4f)
        {
            return;
        }
        e.PreventDefault();

        // Scroll up (DeltaY < 0 in DOM convention) zooms in; 1 notch ~= 100 logical px
        double notches = Math.Clamp(-e.DeltaY / 100.0, -3.0, 3.0);
        if (Math.Abs(notches) < 1e-4)
        {
            notches = e.DeltaY < 0 ? 0.25 : -0.25;
        }
        double factor = Math.Pow(1.12, notches);

        Point? anchor = null;
        if (_cropStageHostRef.Current is { } host)
        {
            var rect = host.GetBoundingClientRect();
            if (rect.IsFinite && rect.Width > 0f && rect.Height > 0f)
            {
                anchor = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
            }
        }

        ZoomTo(_viewport.RelativeZoom * factor, anchor);
    }

    private void OnCropKeyDown(KeyEvent e)
    {
        double step = e.Modifiers.HasFlag(KeyModifiers.Shift)
            ? AvatarUploadTokens.KeyPanStep * 4.0
            : AvatarUploadTokens.KeyPanStep;

        switch (e.PhysicalKey)
        {
            // TKCode.Arc convention: arrow moves the view window that way, so the picture slides the opposite way
            case PhysicalKey.ArrowLeft:
                PanBy(step, 0.0);
                e.StopPropagation();
                return;
            case PhysicalKey.ArrowRight:
                PanBy(-step, 0.0);
                e.StopPropagation();
                return;
            case PhysicalKey.ArrowUp:
                PanBy(0.0, step);
                e.StopPropagation();
                return;
            case PhysicalKey.ArrowDown:
                PanBy(0.0, -step);
                e.StopPropagation();
                return;
            case PhysicalKey.Equal:
            case PhysicalKey.NumpadAdd:
                StepZoom(1);
                e.StopPropagation();
                return;
            case PhysicalKey.Minus:
            case PhysicalKey.NumpadSubtract:
                StepZoom(-1);
                e.StopPropagation();
                return;
            case PhysicalKey.Digit0:
            case PhysicalKey.Numpad0:
                ResetCrop();
                e.StopPropagation();
                return;
            case PhysicalKey.Enter:
                e.StopPropagation();
                _ = SaveAsync();
                return;
            case PhysicalKey.Escape:
                e.StopPropagation();
                CancelEdit();
                return;
        }

        // Logical key fallback for international keyboard layouts
        if (e.Key is "+" or "=")
        {
            StepZoom(1);
            e.StopPropagation();
        }
        else if (e.Key is "-" or "_")
        {
            StepZoom(-1);
            e.StopPropagation();
        }
        else if (e.Key == "0")
        {
            ResetCrop();
            e.StopPropagation();
        }
    }

    // ────────────────────────── Zoom Slider Input (Zero DOM Rebuilds) ──────────────────────────

    private void OnZoomSliderPointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left && (e.PointerType == PointerType.Mouse || e.Button != PointerButtons.None))
        {
            return;
        }
        if (e.CurrentTarget is not { } host)
        {
            return;
        }
        host.SetPointerCapture(e.PointerId);
        _zoomDragPointerId = e.PointerId;
        ApplyZoomFromPointer(e.Position.X);
    }

    private void OnZoomSliderPointerMove(PointerEvent e)
    {
        if (_zoomDragPointerId != e.PointerId)
        {
            return;
        }
        ApplyZoomFromPointer(e.Position.X);
    }

    private void OnZoomSliderPointerUp(PointerEvent e)
    {
        if (_zoomDragPointerId != e.PointerId)
        {
            return;
        }
        _zoomDragPointerId = null;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
    }

    private void OnZoomSliderKeyDown(KeyEvent e)
    {
        double maxZoom = EffectiveMaxZoom();
        switch (e.PhysicalKey)
        {
            case PhysicalKey.ArrowRight:
            case PhysicalKey.ArrowUp:
                StepZoom(1);
                e.StopPropagation();
                break;
            case PhysicalKey.ArrowLeft:
            case PhysicalKey.ArrowDown:
                StepZoom(-1);
                e.StopPropagation();
                break;
            case PhysicalKey.Home:
                ZoomTo(1.0);
                e.StopPropagation();
                break;
            case PhysicalKey.End:
                ZoomTo(maxZoom);
                e.StopPropagation();
                break;
        }
    }

    private void ApplyZoomFromPointer(float clientX)
    {
        if (_zoomSliderTrackRef.Current is not { } trackEl)
        {
            return;
        }
        var rect = trackEl.GetBoundingClientRect();
        if (!rect.IsFinite || rect.Width <= 1f)
        {
            return;
        }
        double fraction = Math.Clamp((clientX - rect.X) / rect.Width, 0.0, 1.0);
        double maxZoom = EffectiveMaxZoom();
        double target = 1.0 + fraction * (maxZoom - 1.0);
        ZoomTo(target);
    }

    private void SyncZoomSliderVisuals()
    {
        double maxZoom = EffectiveMaxZoom();
        double z = Math.Clamp(_anim.ZoomActive ? _anim.ZoomValue : _viewport.RelativeZoom, 1.0, maxZoom);
        double pct = maxZoom > 1.0 ? (z - 1.0) / (maxZoom - 1.0) * 100.0 : 0.0;
        string pctStr = pct.ToString("0.####", CultureInfo.InvariantCulture) + "%";

        _zoomSliderFillRef.Current?.SetStyleOverride("width", pctStr);
        _zoomSliderThumbRef.Current?.SetStyleOverride("left", pctStr);
        _zoomSliderControlRef.Current?.SetAttributeOverride("aria-valuenow", z.ToString("0.###", CultureInfo.InvariantCulture));
    }

    // ────────────────────────── Stage Hover & Upload Pipeline ──────────────────────────

    private void HandleStageHover(bool hovered)
    {
        var state = State;
        double target = (hovered && state == AvatarUploadState.Done && HasPhoto) ? 1.0 : 0.0;
        _anim.SetHoverScrim(target, EffectiveMotion());
        EnsureAnimationLoopIfNeeded();
        InvalidateStage();
    }

    private void EditBitmapCore(Bitmap image, string? fileName, string? contentType)
    {
        if (State == AvatarUploadState.Uploading)
        {
            CancelUpload();
        }
        _workingBitmap = image;
        _workingFileName = fileName;
        _workingContentType = contentType;
        _errorMsg.Value = null;
        _viewport.MaxZoom = EffectiveMaxZoom();
        _viewport.Configure(AvatarUploadTokens.CropSize, AvatarUploadTokens.CropInset, image.Width, image.Height, initialRelativeZoom: 1.0);
        _anim.JumpZoom(1.0);
        _anim.SetInsetActive(false, EffectiveMotion());
        SetState(AvatarUploadState.Editing);
        SyncZoomSliderVisuals();
        InvalidateCropper();
        InvalidateStage();
    }

    private void StartSimulatedUpload(AvatarUploadRequest request, bool failThisAttempt)
    {
        var clock = Root?.Clock;
        var motion = EffectiveMotion();
        _pendingRequest = request;
        _announcedQuarterBucket = 0;

        if (clock is null || motion == ArcMotionLevel.Off)
        {
            if (failThisAttempt)
            {
                _reportedProgress = 0.62;
                _anim.JumpProgress(0.62);
                _anim.SetInsetActive(true, ArcMotionLevel.Off);
                string msg = EffectiveLabels().UploadFailed;
                _errorMsg.Value = msg;
                SetState(AvatarUploadState.Failed);
                Announce(msg, rebuildLiveRegion: true);
                InvalidateStage();
            }
            else
            {
                _reportedProgress = 1.0;
                _pendingRequest = null;
                _anim.JumpProgress(0.0);
                _anim.SetInsetActive(false, ArcMotionLevel.Off);
                SetState(AvatarUploadState.Done);
                Announce(EffectiveLabels().Uploaded, rebuildLiveRegion: true);
                OnSave?.Invoke(request.Crop);
                InvalidateStage();
            }
            return;
        }

        int generation = ++_uploadGeneration;
        _uploadSimTimer?.Dispose();
        _reportedProgress = 0.08;
        _anim.JumpProgress(0.08);
        _anim.SetInsetActive(true, motion);
        SetState(AvatarUploadState.Uploading);

        if (failThisAttempt)
        {
            _anim.AnimateProgressTo(0.62, motion);
            EnsureAnimationLoopIfNeeded();
            _uploadSimTimer = clock.Schedule(TimeSpan.FromMilliseconds(AvatarUploadTokens.SimulatedFailDurationMs), () =>
            {
                if (generation != _uploadGeneration || !IsMounted) return;
                _uploadSimTimer = null;
                _reportedProgress = 0.62;
                _anim.JumpProgress(0.62);
                string msg = "Upload interrupted — your previous photo is unchanged.";
                _errorMsg.Value = msg;
                SetState(AvatarUploadState.Failed);
                Announce(msg, rebuildLiveRegion: true);
                InvalidateStage();
            });
            return;
        }

        _anim.AnimateProgressTo(1.0, motion);
        EnsureAnimationLoopIfNeeded();
        _uploadSimTimer = clock.Schedule(TimeSpan.FromMilliseconds(AvatarUploadTokens.SimulatedUploadDurationMs), () =>
        {
            if (generation != _uploadGeneration || !IsMounted) return;
            _uploadSimTimer = null;
            _reportedProgress = 1.0;
            _pendingRequest = null;
            _anim.JumpProgress(0.0);
            _anim.SetInsetActive(false, EffectiveMotion());
            _anim.TriggerSettlePulse(EffectiveMotion());
            SetState(AvatarUploadState.Done);
            Announce(EffectiveLabels().Uploaded, rebuildLiveRegion: true);
            EnsureAnimationLoopIfNeeded();
            InvalidateStage();
            OnSave?.Invoke(request.Crop);
        });
    }

    private async Task RunExternalUploadAsync(AvatarUploadRequest request)
    {
        var handler = UploadHandler;
        if (handler is null)
        {
            return;
        }

        _pendingRequest = request;
        _announcedQuarterBucket = 0;
        int generation = ++_uploadGeneration;
        _uploadSimTimer?.Dispose();
        _uploadSimTimer = null;

        if (_uploadCts is not null)
        {
            _uploadCts.Cancel();
            _uploadCts.Dispose();
        }
        var cts = new CancellationTokenSource();
        _uploadCts = cts;

        _errorMsg.Value = null;
        _reportedProgress = 0.0;
        _anim.JumpProgress(0.0);
        _anim.SetInsetActive(true, EffectiveMotion());
        SetState(AvatarUploadState.Uploading);
        EnsureAnimationLoopIfNeeded();
        InvalidateStage();

        var progress = new UploadProgressAdapter(this, generation);
        try
        {
            await handler(request, progress, cts.Token);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex)
        {
            if (generation != _uploadGeneration)
            {
                return;
            }
            string message = string.IsNullOrWhiteSpace(ex.Message) ? EffectiveLabels().UploadFailed : ex.Message;
            _errorMsg.Value = message;
            SetState(AvatarUploadState.Failed);
            Announce(message, rebuildLiveRegion: true);
            InvalidateStage();
            return;
        }

        if (generation != _uploadGeneration)
        {
            return;
        }

        _uploadCts = null;
        cts.Dispose();
        _reportedProgress = 1.0;
        _pendingRequest = null;
        _anim.JumpProgress(0.0);
        _anim.SetInsetActive(false, EffectiveMotion());
        _anim.TriggerSettlePulse(EffectiveMotion());
        SetState(AvatarUploadState.Done);
        Announce(EffectiveLabels().Uploaded, rebuildLiveRegion: true);
        EnsureAnimationLoopIfNeeded();
        InvalidateStage();
        OnSave?.Invoke(request.Crop);
    }

    private sealed class UploadProgressAdapter : IProgress<double>
    {
        private readonly AvatarUpload _owner;
        private readonly int _generation;

        public UploadProgressAdapter(AvatarUpload owner, int generation)
        {
            _owner = owner;
            _generation = generation;
        }

        public void Report(double value)
        {
            if (_generation != _owner._uploadGeneration || _owner.State != AvatarUploadState.Uploading)
            {
                return;
            }
            double clamped = Math.Clamp(value, 0.0, 1.0);
            _owner._reportedProgress = clamped;
            _owner._anim.AnimateProgressTo(clamped, _owner.EffectiveMotion());
            _owner.AnnounceProgressQuarter(clamped);
            _owner.EnsureAnimationLoopIfNeeded();
            _owner.SyncUploadStatusAttributes();
            _owner.InvalidateStage();
            _owner.InvalidateUploadStatus();
        }
    }

    // ────────────────────────── Retained Animation Loop ──────────────────────────

    private void EnsureAnimationLoopIfNeeded()
    {
        if (!_anim.IsActive)
        {
            StopAnimationLoop();
            return;
        }
        if (_animTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastAnimClock = clock.Now;
        _animTimer = clock.Schedule(s_frameInterval, OnAnimationTick);
    }

    private void StopAnimationLoop()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _lastAnimClock = null;
    }

    private void OnAnimationTick()
    {
        _animTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            _lastAnimClock = null;
            return;
        }

        double dt = _lastAnimClock.HasValue
            ? Math.Clamp((clock.Now - _lastAnimClock.Value).TotalSeconds, 0.001, 0.05)
            : 1.0 / 60.0;
        _lastAnimClock = clock.Now;

        bool stillActive = _anim.Step(dt, out bool stageDirty, out bool cropDirty, out bool zoomChanged);

        // Sync viewport stretch from spring return
        if (_cropDragPointerId is null && (Math.Abs(_viewport.StretchX - _anim.StretchX) > 1e-6 || Math.Abs(_viewport.StretchY - _anim.StretchY) > 1e-6))
        {
            _viewport.StretchX = _anim.StretchX;
            _viewport.StretchY = _anim.StretchY;
            cropDirty = true;
        }

        if (zoomChanged)
        {
            _viewport.ZoomTo(_anim.ZoomValue);
            SyncZoomSliderVisuals();
            cropDirty = true;
        }

        // During simulated upload, mirror visual progress onto _reportedProgress and update the retained status surface
        if (State == AvatarUploadState.Uploading)
        {
            if (UploadHandler is null)
            {
                _reportedProgress = _anim.VisualProgress;
                AnnounceProgressQuarter(_reportedProgress);
            }
            SyncUploadStatusAttributes();
            InvalidateUploadStatus();
            stageDirty = true;
        }

        if (stageDirty)
        {
            InvalidateStage();
        }
        if (cropDirty)
        {
            InvalidateCropper();
        }

        if (stillActive && IsMounted)
        {
            _animTimer = clock.Schedule(s_frameInterval, OnAnimationTick);
        }
        else
        {
            _lastAnimClock = null;
        }
    }

    // ────────────────────────── Retained DrawingSurface Painters ──────────────────────────

    private void PaintStageSurface(DrawingSurfacePaintContext ctx)
    {
        var palette = AvatarUploadTokens.ResolvePalette(ArcThemeManager.PeekTokens());
        var presets = EffectivePresets();
        int idx = Math.Clamp(_committedPresetIndex, 0, presets.Count - 1);

        _painter.PaintStage(
            ctx,
            palette,
            State,
            HasPhoto,
            _isDragOver.Peek(),
            _committedBitmap,
            _committedSourceRect,
            presets[idx],
            _committedZoom,
            _committedOffsetX,
            _committedOffsetY,
            EffectiveInitials,
            _anim);
    }

    private void PaintCropperSurface(DrawingSurfacePaintContext ctx)
    {
        var palette = AvatarUploadTokens.ResolvePalette(ArcThemeManager.PeekTokens());
        var presets = EffectivePresets();
        int idx = Math.Clamp(_presetIndex.Peek(), 0, presets.Count - 1);

        _painter.PaintCropper(
            ctx,
            palette,
            _viewport,
            _workingBitmap,
            presets[idx],
            _anim,
            _cropFocused);
    }

    private void PaintUploadStatusSurface(DrawingSurfacePaintContext ctx)
    {
        var palette = AvatarUploadTokens.ResolvePalette(ArcThemeManager.PeekTokens());
        int percent = (int)Math.Round(Math.Clamp(_reportedProgress, 0.0, 1.0) * 100.0);
        string text = EffectiveLabels().Uploading(percent);
        _painter.PaintUploadStatusText(ctx, text, palette.TextMuted);
    }

    private void InvalidateStage()
    {
        if (_stageSurfaceRef.Current is DrawingSurfaceElement el)
        {
            el.InvalidatePaint();
        }
    }

    private void InvalidateCropper()
    {
        if (_cropSurfaceRef.Current is DrawingSurfaceElement el)
        {
            el.InvalidatePaint();
        }
    }

    private void InvalidateUploadStatus()
    {
        if (_uploadStatusSurfaceRef.Current is DrawingSurfaceElement el)
        {
            el.InvalidatePaint();
        }
    }

    private void SyncUploadStatusAttributes()
    {
        if (_statusContainerRef.Current is not { } el)
        {
            return;
        }
        int percent = (int)Math.Round(Math.Clamp(_reportedProgress, 0.0, 1.0) * 100.0);
        string text = EffectiveLabels().Uploading(percent);
        el.SetAttributeOverride("data-status-text", text);
        el.SetAttributeOverride("aria-label", text);
    }

    // ────────────────────────── Helpers ──────────────────────────

    private void EnsureViewportInitialized()
    {
        if (_initialized)
        {
            return;
        }
        _initialized = true;
        _committedBitmap = Source;
        _lastExternalSource = Source;
        if (Source is not null)
        {
            _committedSourceRect = new Rect(0, 0, Source.Width, Source.Height);
            _committedZoom = 1.0;
        }
        _viewport.MaxZoom = EffectiveMaxZoom();
        _viewport.Configure(AvatarUploadTokens.CropSize, AvatarUploadTokens.CropInset, 512.0, 512.0, AvatarUploadTokens.DefaultPresetZoom);
        _anim.ResetAll(_viewport.RelativeZoom);
    }

    private AvatarUploadState InitialState() => (Source is not null || DefaultHasPhoto) ? AvatarUploadState.Done : AvatarUploadState.Empty;

    private AvatarUploadLabels EffectiveLabels() =>
        Labels ?? AvatarUploadLabels.FromLocalization(ArcLocalization.ResolveManager(this));

    private IReadOnlyList<AvatarUploadPreset> EffectivePresets() =>
        Presets is { Count: > 0 } custom ? custom : AvatarUploadTokens.DefaultPresets;

    private double EffectiveMaxZoom() => Math.Max(1.0, double.IsFinite(MaxZoom) ? MaxZoom : AvatarUploadTokens.DefaultMaxZoom);

    private ArcMotionLevel EffectiveMotion() => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    private string EffectiveDescription()
    {
        if (Description is not null)
        {
            return Description;
        }
        if (Accept is not null || MaxFileSize != AvatarUploadTokens.DefaultMaxFileSize)
        {
            string types = Accept is null ? "PNG, JPG or WebP" : AvatarImageTypes.Describe(Accept);
            return MaxFileSize is { } limit ? types + ", up to " + AvatarImageTypes.FormatSize(limit) : types;
        }
        return HelperText;
    }

    private string ResolveStatusText(AvatarUploadState state, bool isDragOver, string? errorMsg, double progress)
    {
        var labels = EffectiveLabels();
        return state switch
        {
            AvatarUploadState.Uploading => labels.Uploading((int)Math.Round(Math.Clamp(progress, 0.0, 1.0) * 100.0)),
            AvatarUploadState.Failed => !string.IsNullOrEmpty(errorMsg) ? errorMsg! : labels.UploadFailed,
            _ when isDragOver => labels.DropHint,
            _ => !string.IsNullOrEmpty(errorMsg) ? errorMsg! : EffectiveDescription(),
        };
    }

    private void SetState(AvatarUploadState next)
    {
        if (State == next && _state.Peek().HasValue)
        {
            return;
        }
        _state.Value = next;
        OnStateChanged?.Invoke(next);
    }

    private void Reject(string fileName, AvatarUploadRejection reason)
    {
        var labels = EffectiveLabels();
        string message = reason switch
        {
            AvatarUploadRejection.Type => Accept is null
                ? labels.WrongType(fileName)
                : labels.WrongTypeOf(fileName, AvatarImageTypes.Describe(Accept)),
            AvatarUploadRejection.Size => labels.TooLarge(fileName, AvatarImageTypes.FormatSize(MaxFileSize ?? AvatarUploadTokens.DefaultMaxFileSize)),
            _ => labels.Unreadable(fileName),
        };
        _errorMsg.Value = message;
        Announce(message, rebuildLiveRegion: true);
        OnFileRejected?.Invoke(fileName, reason);
        InvalidateStage();
    }

    private void Announce(string? text, bool rebuildLiveRegion)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }
        _lastAnnouncement = text;
        _liveRegionRef.Current?.SetAttributeOverride("data-announcement", text);
        if (rebuildLiveRegion)
        {
            if (string.Equals(_liveAnnouncement.Peek(), text, StringComparison.Ordinal))
            {
                _liveAnnouncement.Value = string.Empty;
            }
            _liveAnnouncement.Value = text;
        }
    }

    private void AnnounceProgressQuarter(double progress)
    {
        int bucket = (int)(Math.Clamp(progress, 0.0, 1.0) * 4.0);
        if (bucket > _announcedQuarterBucket && bucket < 4)
        {
            _announcedQuarterBucket = bucket;
            // Update imperatively to keep zero per-frame DOM rebuilds during upload!
            Announce(EffectiveLabels().Uploading(bucket * 25), rebuildLiveRegion: false);
        }
    }

    private void SnapshotBeforeUpload()
    {
        _beforeUploadHasPhoto = HasPhoto;
        _beforeUploadBitmap = _committedBitmap;
        _beforeUploadSourceRect = _committedSourceRect;
        _beforeUploadZoom = _committedZoom;
        _beforeUploadOffsetX = _committedOffsetX;
        _beforeUploadOffsetY = _committedOffsetY;
        _beforeUploadPresetIndex = _committedPresetIndex;
    }

    private void RestoreBeforeUpload()
    {
        _hasPhoto.Value = _beforeUploadHasPhoto;
        _committedBitmap = _beforeUploadBitmap;
        _committedSourceRect = _beforeUploadSourceRect;
        _committedZoom = _beforeUploadZoom;
        _committedOffsetX = _beforeUploadOffsetX;
        _committedOffsetY = _beforeUploadOffsetY;
        _committedPresetIndex = _beforeUploadPresetIndex;
    }

    private static async Task<byte[]?> ReadLimitedAsync(Stream stream, long? limit)
    {
        using var buffer = new MemoryStream();
        byte[] chunk = new byte[16384];
        while (true)
        {
            int read = await stream.ReadAsync(chunk).ConfigureAwait(false);
            if (read == 0)
            {
                return buffer.ToArray();
            }
            if (limit is { } max && buffer.Length + read > max)
            {
                return null;
            }
            buffer.Write(chunk, 0, read);
        }
    }
}
