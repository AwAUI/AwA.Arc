using System;

namespace AwA.Arc.Terminal;

/// <summary>DECSET mouse tracking mode active on a terminal backend.</summary>
public enum TerminalMouseTrackingMode : byte
{
    /// <summary>No mouse reporting; pointer events drive local selection and hyperlink clicks.</summary>
    None = 0,
    /// <summary>X10 compatibility mode (DECSET 9): report button press only.</summary>
    X10 = 1,
    /// <summary>Normal tracking mode (DECSET 1000): report button press, release, and wheel.</summary>
    Normal = 2,
    /// <summary>Button-event tracking mode (DECSET 1002): report press, release, wheel, and drag motion.</summary>
    ButtonEvent = 3,
    /// <summary>Any-event tracking mode (DECSET 1003): report all pointer motion regardless of button state.</summary>
    AnyEvent = 4,
}

/// <summary>Wire encoding format used for terminal mouse reports.</summary>
public enum TerminalMouseEncoding : byte
{
    /// <summary>Legacy X10/VT200 6-byte encoding (<c>CSI M Cb Cx Cy</c>, coordinates clamped to 223).</summary>
    Default = 0,
    /// <summary>UTF-8 extended coordinate encoding (DECSET 1005).</summary>
    Utf8 = 1,
    /// <summary>SGR extended coordinate encoding (DECSET 1006, <c>CSI &lt; Pb ; Px ; Py M/m</c>).</summary>
    Sgr = 2,
}

/// <summary>Kind of terminal mouse interaction.</summary>
public enum TerminalMouseEventKind : byte
{
    Press = 0,
    Release = 1,
    Move = 2,
    WheelUp = 3,
    WheelDown = 4,
    WheelLeft = 5,
    WheelRight = 6,
}

/// <summary>Logical mouse button identifier.</summary>
public enum TerminalMouseButton : byte
{
    Left = 0,
    Middle = 1,
    Right = 2,
    None = 3,
}

/// <summary>Viewport-relative terminal mouse event (0-based column and row).</summary>
public readonly record struct TerminalMouseEvent(
    TerminalMouseEventKind Kind,
    TerminalMouseButton Button,
    int Column,
    int Row,
    TerminalKeyModifiers Modifiers = TerminalKeyModifiers.None);

/// <summary>Kitty Keyboard Protocol progressive enhancement flags (bitmask).</summary>
[Flags]
public enum KittyKeyboardFlags : uint
{
    None = 0,
    /// <summary>Bit 0 (1): Disambiguate escape codes (CSI u for modified/ambiguous keys).</summary>
    DisambiguateEscapeCodes = 1 << 0,
    /// <summary>Bit 1 (2): Report key repeat and release event types.</summary>
    ReportEventTypes = 1 << 1,
    /// <summary>Bit 2 (4): Report shifted key and base layout key.</summary>
    ReportAlternateKeys = 1 << 2,
    /// <summary>Bit 3 (8): Report all keys as escape codes.</summary>
    ReportAllKeysAsEscapeCodes = 1 << 3,
    /// <summary>Bit 4 (16): Report associated text codepoints.</summary>
    ReportAssociatedText = 1 << 4,
}

/// <summary>Key transition kind used by Kitty Keyboard Protocol and ConPTY <c>win32-input-mode</c>.</summary>
public enum TerminalKeyEventKind : byte
{
    Press = 1,
    Repeat = 2,
    Release = 3,
}

/// <summary>Snapshot of active terminal input and rendering protocol modes.</summary>
public readonly record struct TerminalInputModeState(
    bool ApplicationCursorKeys = false,
    bool BracketedPasteMode = false,
    TerminalMouseTrackingMode MouseTracking = TerminalMouseTrackingMode.None,
    TerminalMouseEncoding MouseEncoding = TerminalMouseEncoding.Default,
    bool FocusReporting = false,
    bool AlternateScrollMode = true,
    bool SynchronizedOutput = false,
    bool Win32InputMode = false,
    int ModifyOtherKeysLevel = 0,
    KittyKeyboardFlags KittyKeyboard = KittyKeyboardFlags.None);

/// <summary>Shell integration semantic lifecycle phase from OSC 133.</summary>
public enum TerminalShellCommandPhase : byte
{
    PromptStart = 0,
    CommandStart = 1,
    CommandExecuted = 2,
    CommandFinished = 3,
}

/// <summary>Shell integration event emitted for OSC 133 A/B/C/D markers.</summary>
public readonly record struct TerminalShellCommandEvent(
    TerminalShellCommandPhase Phase,
    int? ExitCode = null,
    string? RawPayload = null);

/// <summary>Clipboard operation requested by the terminal application via OSC 52.</summary>
public readonly record struct TerminalClipboardRequest(
    string Selection,
    string? Text,
    bool IsQuery);

/// <summary>Decoded RGBA8888 inline terminal image placement (Sixel or Kitty Graphics Protocol).</summary>
public sealed class TerminalImagePlacement
{
    /// <summary>Unique image identifier within the terminal backend.</summary>
    public required uint ImageId { get; init; }

    /// <summary>Monotonic revision incremented if pixel data for <see cref="ImageId"/> is replaced.</summary>
    public int Revision { get; init; }

    /// <summary>Placement identifier (0 for default/Sixel placements).</summary>
    public uint PlacementId { get; init; }

    /// <summary>0-based top row in viewport coordinates when included in <see cref="FrameSnapshot"/>.</summary>
    public required int Row { get; init; }

    /// <summary>0-based left column in viewport coordinates.</summary>
    public required int Column { get; init; }

    /// <summary>Target width in terminal cells (0 means compute from <see cref="PixelWidth"/> and cell metrics).</summary>
    public int Columns { get; init; }

    /// <summary>Target height in terminal cells (0 means compute from <see cref="PixelHeight"/> and cell metrics).</summary>
    public int Rows { get; init; }

    /// <summary>Decoded pixel width.</summary>
    public required int PixelWidth { get; init; }

    /// <summary>Decoded pixel height.</summary>
    public required int PixelHeight { get; init; }

    /// <summary>Unpremultiplied RGBA8888 pixel buffer (<c>PixelWidth * PixelHeight * 4</c> bytes).</summary>
    public required byte[] RgbaPixels { get; init; }

    /// <summary>Layering order: negative values render behind text; non-negative values render above text.</summary>
    public int ZIndex { get; init; }
}
