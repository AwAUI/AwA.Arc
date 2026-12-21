using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Barcode;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.QrCode;

/// <summary>
/// Reusable barcode scanner input supporting HID wedge rapid-burst detection, configurable
/// prefix/suffix stripping, symbology check-digit and custom validation, duplicate suppression
/// cooldown, pluggable <see cref="IBarcodeCameraProvider"/> camera capture with graceful fallback,
/// and interactive scan history (select/delete/clear).
/// </summary>
public sealed partial class BarcodeScannerInput : Component
{
    private readonly State<string> _inputValue = new("");
    private readonly State<List<BarcodeScanRecord>> _history = new(() => new List<BarcodeScanRecord>());
    private readonly State<string?> _selectedHistoryId = new((string?)null);
    private readonly State<BarcodeCameraState> _cameraState = new(BarcodeCameraState.Idle);
    private readonly State<string?> _statusMessage = new((string?)null);
    private readonly State<BarcodeScanStatus?> _lastStatus = new((BarcodeScanStatus?)null);

    private readonly Dictionary<string, DateTimeOffset> _lastAcceptedByValue = new(StringComparer.Ordinal);
    private readonly List<char> _burstChars = new(64);
    private DateTimeOffset _lastKeyTime = DateTimeOffset.MinValue;
    private int _rapidKeyIntervals;
    private int _recordCounter;
    private CancellationTokenSource? _cameraCts;
    private int _cameraGeneration;
    private bool _mounted;

    /// <summary>Controlled input text value.</summary>
    public string? Value { get; set; }

    /// <summary>Placeholder text inside the scanner input field.</summary>
    public string Placeholder { get; set; } = "Scan or type barcode...";

    /// <summary>Maximum inter-keystroke interval (ms) considered part of an HID scanner burst.</summary>
    public double BurstThresholdMs { get; set; } = 50.0;

    /// <summary>Minimum barcode character count required to classify a rapid burst as <see cref="BarcodeScanSource.Scanner"/>.</summary>
    public int MinScanLength { get; set; } = 4;

    /// <summary>Optional prefix stripped from raw scanned values (e.g. <c>"]C1"</c>).</summary>
    public string? Prefix { get; set; }

    /// <summary>Optional suffix stripped from raw scanned values (e.g. <c>"\r\n"</c>).</summary>
    public string? Suffix { get; set; }

    /// <summary>Trims leading/trailing whitespace before validation and duplicate detection (default: true).</summary>
    public bool TrimWhitespace { get; set; } = true;

    /// <summary>Optional expected symbology validated via <see cref="BarcodeEncoder.TryEncode"/> (checks alphabet, length, and check digit).</summary>
    public BarcodeSymbology? ExpectedSymbology { get; set; }

    /// <summary>Optional custom validator returning <c>null</c>/empty when valid, or an error message when invalid.</summary>
    public Func<string, string?>? Validator { get; set; }

    /// <summary>Time window within which identical accepted barcodes are flagged as duplicates. Use <see cref="TimeSpan.Zero"/> to disable.</summary>
    public TimeSpan DuplicateCooldown { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>Optional clock delegate used for burst detection, duplicate cooldowns, and history timestamps.</summary>
    public Func<DateTimeOffset>? Clock { get; set; }

    /// <summary>Shows the camera scan trigger button (default: true).</summary>
    public bool ShowCameraButton { get; set; } = true;

    /// <summary>Optional platform camera barcode provider. When null or unsupported, gracefully reports <see cref="BarcodeCameraState.Unsupported"/>.</summary>
    public IBarcodeCameraProvider? CameraProvider { get; set; }

    /// <summary>Timeout for camera scanning sessions (default: 15 seconds).</summary>
    public TimeSpan CameraTimeout { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>Shows the interactive scan history panel beneath the input (default: true).</summary>
    public bool ShowHistory { get; set; } = true;

    /// <summary>Maximum number of history records retained (default: 20).</summary>
    public int MaxHistoryItems { get; set; } = 20;

    /// <summary>Disables input and action buttons.</summary>
    public bool Disabled { get; set; }

    /// <summary>Accessible label for the scanner input.</summary>
    public string? AriaLabel { get; set; }

    /// <summary>Invoked when a valid non-duplicate scan is accepted.</summary>
    public Action<BarcodeScanRecord>? OnScan { get; set; }

    /// <summary>Invoked when a scan fails validation.</summary>
    public Action<BarcodeScanRecord>? OnInvalidScan { get; set; }

    /// <summary>Invoked when an identical accepted value is scanned within <see cref="DuplicateCooldown"/>.</summary>
    public Action<BarcodeScanRecord>? OnDuplicateScan { get; set; }

    /// <summary>Invoked when the user selects a record from scan history.</summary>
    public Action<BarcodeScanRecord>? OnHistorySelect { get; set; }

    /// <summary>Invoked whenever the input value changes.</summary>
    public Action<string>? ValueChanged { get; set; }

    /// <summary>Invoked once mounted for programmatic access or testing.</summary>
    public Action<BarcodeScannerInput>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Inspection / Programmatic API ----

    /// <summary>Current scan history (newest first).</summary>
    public IReadOnlyList<BarcodeScanRecord> History => _history.Peek();

    /// <summary>Current camera lifecycle state.</summary>
    public BarcodeCameraState CameraState => _cameraState.Peek();

    /// <summary>Currently selected history record ID, or null.</summary>
    public string? SelectedHistoryId => _selectedHistoryId.Peek();

    /// <summary>Latest user-facing status or error message.</summary>
    public string? StatusMessage => _statusMessage.Peek();

    /// <summary>Processes a raw barcode string through stripping, validation, deduplication, and history recording.</summary>
    public BarcodeScanRecord SubmitScan(string rawValue, BarcodeScanSource source = BarcodeScanSource.Manual)
    {
        var now = GetNow();
        string cleaned = CleanValue(rawValue ?? "");
        ResetBurst();

        if (cleaned.Length == 0)
        {
            return RecordAndEmit(cleaned, now, source, BarcodeScanStatus.Invalid, "Empty barcode value.");
        }

        if (ExpectedSymbology is { } symbology)
        {
            var encoded = BarcodeEncoder.TryEncode(cleaned, symbology);
            if (!encoded.IsSuccess)
            {
                return RecordAndEmit(cleaned, now, source, BarcodeScanStatus.Invalid, encoded.ErrorMessage ?? $"Invalid {symbology} barcode.");
            }
        }

        if (Validator is not null)
        {
            string? customErr = Validator(cleaned);
            if (!string.IsNullOrEmpty(customErr))
            {
                return RecordAndEmit(cleaned, now, source, BarcodeScanStatus.Invalid, customErr);
            }
        }

        if (DuplicateCooldown > TimeSpan.Zero
            && _lastAcceptedByValue.TryGetValue(cleaned, out var prevTime)
            && (now - prevTime) < DuplicateCooldown)
        {
            return RecordAndEmit(cleaned, now, source, BarcodeScanStatus.Duplicate, "Duplicate scan ignored within cooldown window.");
        }

        _lastAcceptedByValue[cleaned] = now;
        if (Value is null)
        {
            _inputValue.Value = "";
        }
        ValueChanged?.Invoke("");
        return RecordAndEmit(cleaned, now, source, BarcodeScanStatus.Accepted, null);
    }

    /// <summary>
    /// Feeds a keystroke and timestamp into the HID rapid-burst detector.
    /// Returns the emitted <see cref="BarcodeScanRecord"/> when a terminator key (<c>Enter</c> or <c>Tab</c>) completes a scan.
    /// </summary>
    public BarcodeScanRecord? ProcessKey(string key, DateTimeOffset timestamp)
    {
        if (string.IsNullOrEmpty(key)) return null;

        if (key == "Enter" || key == "Tab")
        {
            string candidate = _burstChars.Count > 0 ? new string(_burstChars.ToArray()) : (Value ?? _inputValue.Peek());
            int minLen = Math.Max(1, MinScanLength);
            bool isBurst = _burstChars.Count >= minLen && _rapidKeyIntervals >= Math.Max(1, _burstChars.Count - 1);
            var source = isBurst ? BarcodeScanSource.Scanner : BarcodeScanSource.Keyboard;
            return SubmitScan(candidate, source);
        }

        if (key == "Backspace")
        {
            if (_burstChars.Count > 0) _burstChars.RemoveAt(_burstChars.Count - 1);
            _lastKeyTime = timestamp;
            return null;
        }

        if (key.Length == 1)
        {
            double gapMs = _lastKeyTime == DateTimeOffset.MinValue
                ? double.MaxValue
                : (timestamp - _lastKeyTime).TotalMilliseconds;
            double threshold = Math.Max(5.0, BurstThresholdMs);

            if (gapMs > threshold * 4.0)
            {
                _burstChars.Clear();
                _rapidKeyIntervals = 0;
            }
            else if (gapMs >= 0.0 && gapMs <= threshold)
            {
                _rapidKeyIntervals++;
            }

            _burstChars.Add(key[0]);
            _lastKeyTime = timestamp;
        }

        return null;
    }

    /// <summary>Starts a camera scan via <see cref="CameraProvider"/> with graceful permission, timeout, and unsupported handling.</summary>
    public async Task TriggerCameraScanAsync()
    {
        if (Disabled) return;

        var provider = CameraProvider;
        if (provider is null || !provider.IsSupported)
        {
            _cameraState.Value = BarcodeCameraState.Unsupported;
            _statusMessage.Value = "Camera scanning is not available on this device.";
            _lastStatus.Value = BarcodeScanStatus.Invalid;
            return;
        }

        CancelCameraInternal();
        var cts = new CancellationTokenSource();
        _cameraCts = cts;
        int gen = ++_cameraGeneration;

        _cameraState.Value = BarcodeCameraState.CheckingPermission;
        _statusMessage.Value = "Requesting camera permission…";
        _lastStatus.Value = null;

        try
        {
            var perm = await provider.RequestPermissionAsync(cts.Token).ConfigureAwait(true);
            if (!_mounted || gen != _cameraGeneration) return;

            if (perm == BarcodeCameraPermissionResult.Denied)
            {
                _cameraState.Value = BarcodeCameraState.PermissionDenied;
                _statusMessage.Value = "Camera permission denied. Use scanner or manual entry.";
                _lastStatus.Value = BarcodeScanStatus.Invalid;
                return;
            }
            if (perm == BarcodeCameraPermissionResult.Unsupported)
            {
                _cameraState.Value = BarcodeCameraState.Unsupported;
                _statusMessage.Value = "Camera scanning is not supported on this platform.";
                _lastStatus.Value = BarcodeScanStatus.Invalid;
                return;
            }

            _cameraState.Value = BarcodeCameraState.Scanning;
            _statusMessage.Value = "Scanning via camera…";

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cts.Token);
            if (CameraTimeout > TimeSpan.Zero)
            {
                timeoutCts.CancelAfter(CameraTimeout);
            }

            var result = await provider.ScanAsync(CameraTimeout, timeoutCts.Token).ConfigureAwait(true);
            if (!_mounted || gen != _cameraGeneration) return;

            if (result.State == BarcodeCameraState.Idle && !string.IsNullOrEmpty(result.Value))
            {
                _cameraState.Value = BarcodeCameraState.Idle;
                SubmitScan(result.Value, BarcodeScanSource.Camera);
                return;
            }

            _cameraState.Value = result.State;
            _statusMessage.Value = !string.IsNullOrWhiteSpace(result.ErrorMessage)
                ? result.ErrorMessage
                : result.State switch
                {
                    BarcodeCameraState.PermissionDenied => "Camera permission denied.",
                    BarcodeCameraState.Timeout => "Camera scan timed out.",
                    BarcodeCameraState.Unsupported => "Camera scanning is not supported.",
                    BarcodeCameraState.Error => "Camera scan failed.",
                    _ => null,
                };
            if (result.State != BarcodeCameraState.Idle)
            {
                _lastStatus.Value = BarcodeScanStatus.Invalid;
            }
        }
        catch (OperationCanceledException)
        {
            if (!_mounted || gen != _cameraGeneration) return;
            if (cts.IsCancellationRequested)
            {
                _cameraState.Value = BarcodeCameraState.Idle;
                _statusMessage.Value = "Camera scan cancelled.";
            }
            else
            {
                _cameraState.Value = BarcodeCameraState.Timeout;
                _statusMessage.Value = "Camera scan timed out.";
                _lastStatus.Value = BarcodeScanStatus.Invalid;
            }
        }
        catch (Exception ex)
        {
            if (!_mounted || gen != _cameraGeneration) return;
            _cameraState.Value = BarcodeCameraState.Error;
            _statusMessage.Value = string.IsNullOrWhiteSpace(ex.Message) ? "Camera scan failed." : ex.Message;
            _lastStatus.Value = BarcodeScanStatus.Invalid;
        }
        finally
        {
            if (ReferenceEquals(_cameraCts, cts))
            {
                _cameraCts = null;
            }
            cts.Dispose();
        }
    }

    /// <summary>Cancels any active camera scan session.</summary>
    public void CancelCameraScan()
    {
        CancelCameraInternal();
        if (_cameraState.Peek() is BarcodeCameraState.CheckingPermission or BarcodeCameraState.Scanning)
        {
            _cameraState.Value = BarcodeCameraState.Idle;
            _statusMessage.Value = "Camera scan cancelled.";
        }
    }

    /// <summary>Removes all records from scan history.</summary>
    public void ClearHistory()
    {
        _history.Value = new List<BarcodeScanRecord>();
        _selectedHistoryId.Value = null;
    }

    /// <summary>Removes a specific record from scan history by ID.</summary>
    public void RemoveHistoryItem(string id)
    {
        var current = _history.Peek();
        int idx = current.FindIndex(r => string.Equals(r.Id, id, StringComparison.Ordinal));
        if (idx < 0) return;
        var next = new List<BarcodeScanRecord>(current);
        next.RemoveAt(idx);
        _history.Value = next;
        if (string.Equals(_selectedHistoryId.Peek(), id, StringComparison.Ordinal))
        {
            _selectedHistoryId.Value = null;
        }
    }

    /// <summary>Selects a history record by ID and populates the input value.</summary>
    public void SelectHistoryItem(string id)
    {
        var current = _history.Peek();
        for (int i = 0; i < current.Count; i++)
        {
            var rec = current[i];
            if (!string.Equals(rec.Id, id, StringComparison.Ordinal)) continue;
            _selectedHistoryId.Value = rec.Id;
            if (Value is null) _inputValue.Value = rec.Value;
            ValueChanged?.Invoke(rec.Value);
            OnHistorySelect?.Invoke(rec);
            return;
        }
    }

    protected override void OnMount()
    {
        _mounted = true;
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        _mounted = false;
        CancelCameraInternal();
    }

    protected override Node Build()
    {
        _ = ArcThemeManager.Tokens;
        string currentVal = Value ?? _inputValue.Value;
        var history = _history.Value;
        string? selectedId = _selectedHistoryId.Value;
        var camState = _cameraState.Value;
        string? statusMsg = _statusMessage.Value;
        var lastStatus = _lastStatus.Value;
        bool camBusy = camState is BarcodeCameraState.CheckingPermission or BarcodeCameraState.Scanning;

        var input = new UIInput
        {
            Value = currentVal,
            Placeholder = Placeholder,
            Disabled = Disabled,
            Class = "min-w-0 flex-1 bg-transparent font-mono text-sm text-foreground placeholder:text-muted outline-none",
            OnInput = e =>
            {
                string next = e.Value ?? "";
                if (Value is null) _inputValue.Value = next;
                ValueChanged?.Invoke(next);
            },
            OnKeyDown = e =>
            {
                var record = ProcessKey(e.Key, GetNow());
                if (record is not null && (e.Key == "Enter" || e.Key == "Tab"))
                {
                    e.PreventDefault();
                }
            },
        };
        input.Attributes["aria-label"] = AriaLabel ?? "Barcode scanner input";
        input.Attributes["data-slot"] = "arc-scanner-input";

        var rowChildren = new NodeList(4)
        {
            Glyph(ArcIcons.ScanText, "size-4 shrink-0 text-muted pointer-events-none"),
            input,
        };

        if (ShowCameraButton)
        {
            var camBtn = new UIButton
            {
                Disabled = Disabled,
                Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-control border border-border bg-surface-muted text-secondary hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-40 transition-colors",
                OnClick = _ev =>
                {
                    if (camBusy) CancelCameraScan();
                    else _ = TriggerCameraScanAsync();
                },
                Children = [Glyph(camBusy ? ArcIcons.X : ArcIcons.Camera, "size-3.5 pointer-events-none")],
            };
            camBtn.Attributes["type"] = "button";
            camBtn.Attributes["aria-label"] = camBusy ? "Cancel camera scan" : "Scan with camera";
            camBtn.Attributes["data-slot"] = camBusy ? "arc-scanner-camera-cancel" : "arc-scanner-camera-btn";
            camBtn.Attributes["data-camera-state"] = camState.ToString().ToLowerInvariant();
            rowChildren.Add(camBtn);
        }

        var submitBtn = new UIButton
        {
            Disabled = Disabled,
            Class = "inline-flex h-7 shrink-0 items-center rounded-control bg-accent px-2.5 text-xs font-medium text-accent-foreground hover:bg-accent-strong cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-40 transition-colors",
            OnClick = _ => SubmitScan(currentVal, BarcodeScanSource.Manual),
            Children = [new UIText("Scan")],
        };
        submitBtn.Attributes["type"] = "button";
        submitBtn.Attributes["data-slot"] = "arc-scanner-submit";
        rowChildren.Add(submitBtn);

        var inputBar = new Div
        {
            Class = "flex w-full items-center gap-2 rounded-control border border-border bg-surface px-2.5 py-1.5 focus-within:ring-2 focus-within:ring-focus-ring",
            Children = rowChildren,
        };
        inputBar.Attributes["data-slot"] = "arc-scanner-bar";

        var rootChildren = new NodeList(3) { inputBar };

        // Status / Feedback banner (aria-live polite)
        if (!string.IsNullOrEmpty(statusMsg))
        {
            string toneCls = lastStatus switch
            {
                BarcodeScanStatus.Accepted => "border-success/30 bg-success-subtle text-success",
                BarcodeScanStatus.Duplicate => "border-warning/30 bg-warning-subtle text-warning",
                BarcodeScanStatus.Invalid => "border-danger/30 bg-danger-subtle text-danger",
                _ => "border-border bg-surface-muted text-secondary",
            };
            var statusNode = new Div
            {
                Class = TailwindMerge.Cn("mt-2 flex items-center gap-1.5 rounded-control border px-2.5 py-1.5 text-xs", toneCls),
                Children = [new UIText(statusMsg!)],
            };
            statusNode.Attributes["role"] = "status";
            statusNode.Attributes["aria-live"] = "polite";
            statusNode.Attributes["data-slot"] = "arc-scanner-status";
            statusNode.Attributes["data-status"] = lastStatus?.ToString().ToLowerInvariant() ?? "info";
            statusNode.Attributes["data-camera-state"] = camState.ToString().ToLowerInvariant();
            rootChildren.Add(statusNode);
        }

        // Scan history list
        if (ShowHistory)
        {
            rootChildren.Add(BuildHistoryPanel(history, selectedId));
        }

        var root = new Div { Children = rootChildren };
        root.Attributes["data-slot"] = "arc-barcode-scanner";
        root.Attributes["data-camera-state"] = camState.ToString().ToLowerInvariant();
        if (Rest is { Count: > 0 }) root.MergeAttributes(Rest);
        root.Class = TailwindMerge.Cn("flex w-full flex-col rounded-panel border border-border bg-surface p-3 shadow-resting", root.Class.Text, Class);
        return root;
    }

    private Node BuildHistoryPanel(IReadOnlyList<BarcodeScanRecord> history, string? selectedId)
    {
        var headerChildren = new NodeList(2)
        {
            new UIText(string.Format(CultureInfo.InvariantCulture, "Scan History ({0})", history.Count))
            {
                Class = "text-xs font-medium text-secondary",
            },
        };
        if (history.Count > 0)
        {
            var clearBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1 rounded px-1.5 py-0.5 text-[11px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => ClearHistory(),
                Children = [new UIText("Clear")],
            };
            clearBtn.Attributes["type"] = "button";
            clearBtn.Attributes["data-slot"] = "arc-scanner-history-clear";
            clearBtn.Attributes["aria-label"] = "Clear scan history";
            headerChildren.Add(clearBtn);
        }

        var panelChildren = new NodeList(2)
        {
            new Div
            {
                Class = "mb-1.5 flex items-center justify-between",
                Children = headerChildren,
            },
        };

        if (history.Count == 0)
        {
            var empty = new Div
            {
                Class = "rounded-control border border-dashed border-border px-3 py-3 text-center text-xs text-muted",
                Children = [new UIText("No scans recorded yet.")],
            };
            empty.Attributes["data-slot"] = "arc-scanner-history-empty";
            panelChildren.Add(empty);
        }
        else
        {
            var listNodes = new NodeList(history.Count);
            for (int i = 0; i < history.Count; i++)
            {
                var rec = history[i];
                string recId = rec.Id;
                bool isSelected = string.Equals(selectedId, recId, StringComparison.Ordinal);

                (string badgeLabel, string badgeCls) = rec.Status switch
                {
                    BarcodeScanStatus.Accepted => ("OK", "bg-success-subtle text-success"),
                    BarcodeScanStatus.Duplicate => ("Dup", "bg-warning-subtle text-warning"),
                    _ => ("Err", "bg-danger-subtle text-danger"),
                };

                var badge = new Span(badgeLabel)
                {
                    Class = TailwindMerge.Cn("shrink-0 rounded-pill px-1.5 py-0.5 text-[10px] font-medium", badgeCls),
                };

                var delBtn = new UIButton
                {
                    Class = "inline-flex size-5 shrink-0 items-center justify-center rounded text-muted hover:bg-surface-muted hover:text-danger cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        RemoveHistoryItem(recId);
                    },
                    Children = [Glyph(ArcIcons.Trash2, "size-3 pointer-events-none")],
                };
                delBtn.Attributes["type"] = "button";
                delBtn.Attributes["aria-label"] = "Delete scan " + rec.Value;
                delBtn.Attributes["data-slot"] = "arc-scanner-history-delete";

                var itemBtn = new Div
                {
                    Key = recId,
                    Role = Role.Option,
                    TabIndex = 0,
                    Class = TailwindMerge.Cn(
                        "flex w-full items-center gap-2 rounded-control border px-2.5 py-1.5 text-xs cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring transition-colors",
                        isSelected
                            ? "border-accent bg-accent-subtle/40 text-foreground"
                            : "border-border-subtle bg-surface hover:bg-surface-muted/60 text-foreground"),
                    OnClick = _ => SelectHistoryItem(recId),
                    OnKeyDown = e =>
                    {
                        if (e.Key == "Enter" || e.Key == " ")
                        {
                            e.PreventDefault();
                            SelectHistoryItem(recId);
                        }
                    },
                    Children =
                    [
                        badge,
                        new UIText(rec.Value) { Class = "min-w-0 flex-1 truncate font-mono" },
                        new Span(rec.Source.ToString()) { Class = "shrink-0 text-[10px] text-muted" },
                        new Span(rec.Timestamp.ToString("HH:mm:ss", CultureInfo.InvariantCulture)) { Class = "shrink-0 tabular-nums text-[10px] text-muted" },
                        delBtn,
                    ],
                };
                itemBtn.Attributes["data-slot"] = "arc-scanner-history-item";
                itemBtn.Attributes["data-status"] = rec.Status.ToString().ToLowerInvariant();
                itemBtn.Attributes["data-source"] = rec.Source.ToString().ToLowerInvariant();
                if (isSelected)
                {
                    itemBtn.Attributes["aria-selected"] = "true";
                }
                listNodes.Add(itemBtn);
            }

            var list = new Div
            {
                Role = Role.ListBox,
                Class = "flex flex-col gap-1",
                Children = listNodes,
            };
            list.Attributes["aria-label"] = "Scan history";
            list.Attributes["data-slot"] = "arc-scanner-history-list";
            panelChildren.Add(list);
        }

        var panel = new Div
        {
            Class = "mt-3 border-t border-border-subtle pt-2.5",
            Children = panelChildren,
        };
        panel.Attributes["data-slot"] = "arc-scanner-history";
        return panel;
    }

    private string CleanValue(string raw)
    {
        string result = TrimWhitespace ? raw.Trim() : raw;
        if (!string.IsNullOrEmpty(Prefix) && result.StartsWith(Prefix, StringComparison.Ordinal))
        {
            result = result.Substring(Prefix.Length);
        }
        if (!string.IsNullOrEmpty(Suffix) && result.EndsWith(Suffix, StringComparison.Ordinal))
        {
            result = result.Substring(0, result.Length - Suffix.Length);
        }
        return TrimWhitespace ? result.Trim() : result;
    }

    private BarcodeScanRecord RecordAndEmit(
        string value,
        DateTimeOffset timestamp,
        BarcodeScanSource source,
        BarcodeScanStatus status,
        string? errorMessage)
    {
        var rec = new BarcodeScanRecord(
            Id: string.Create(CultureInfo.InvariantCulture, $"scan-{++_recordCounter}"),
            Value: value,
            Timestamp: timestamp,
            Source: source,
            Status: status,
            ErrorMessage: errorMessage,
            Symbology: ExpectedSymbology);

        int cap = Math.Max(1, MaxHistoryItems);
        var current = _history.Peek();
        var next = new List<BarcodeScanRecord>(Math.Min(cap, current.Count + 1)) { rec };
        int keep = Math.Min(current.Count, cap - 1);
        for (int i = 0; i < keep; i++) next.Add(current[i]);
        _history.Value = next;

        _lastStatus.Value = status;
        _statusMessage.Value = status switch
        {
            BarcodeScanStatus.Accepted => string.Create(CultureInfo.InvariantCulture, $"Scanned {value} ({source})"),
            BarcodeScanStatus.Duplicate => errorMessage ?? "Duplicate scan ignored.",
            _ => errorMessage ?? "Invalid barcode.",
        };

        switch (status)
        {
            case BarcodeScanStatus.Accepted:
                OnScan?.Invoke(rec);
                break;
            case BarcodeScanStatus.Duplicate:
                OnDuplicateScan?.Invoke(rec);
                break;
            default:
                OnInvalidScan?.Invoke(rec);
                break;
        }
        return rec;
    }

    private DateTimeOffset GetNow() => Clock?.Invoke() ?? DateTimeOffset.UtcNow;

    private void ResetBurst()
    {
        _burstChars.Clear();
        _rapidKeyIntervals = 0;
        _lastKeyTime = DateTimeOffset.MinValue;
    }

    private static AwAUI.UI.Svg Glyph(AwAUI.Svg.SvgDocument doc, string className)
    {
        var svg = new AwAUI.UI.Svg(doc) { Class = className };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }

    private void CancelCameraInternal()
    {
        _cameraGeneration++;
        if (_cameraCts is { } cts)
        {
            _cameraCts = null;
            try { cts.Cancel(); } catch (ObjectDisposedException) { }
            cts.Dispose();
        }
    }
}
