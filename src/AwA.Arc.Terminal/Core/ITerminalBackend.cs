using System;

namespace AwA.Arc.Terminal;

/// <summary>
/// Pluggable terminal emulation backend contract. Implement this interface to plug in native backends
/// (such as libghostty-vt or a PTY host) or use the built-in pure-managed <see cref="ManagedVtBackend"/>.
/// </summary>
public interface ITerminalBackend : IDisposable
{
    int Columns { get; }
    int Rows { get; }
    string Title { get; }
    bool BracketedPasteMode { get; }
    bool ApplicationCursorKeys { get; }
    bool IsAlternateScreen { get; }
    TerminalPalette Palette { get; set; }
    TerminalInputModeState InputModes => new(ApplicationCursorKeys: ApplicationCursorKeys, BracketedPasteMode: BracketedPasteMode);
    int? LastCommandExitCode => null;

    event EventHandler? FrameChanged;
    event EventHandler? Bell;
    event EventHandler<string>? TitleChanged;
    event EventHandler<byte[]>? OutputReady;
    event EventHandler<TerminalShellCommandEvent>? ShellCommandChanged { add { } remove { } }
    event EventHandler<TerminalClipboardRequest>? ClipboardRequested { add { } remove { } }

    void Feed(ReadOnlySpan<byte> utf8Bytes);
    void Feed(string text);
    void Resize(int columns, int rows);
    void Reset();
    void Scroll(ViewportScroll scroll);
    void Select(SelectionRequest request);
    void ClearSelection();
    string GetSelectedText(TextFormat format = TextFormat.Plain);
    void Search(string? needle);
    void NextMatch();
    void PreviousMatch();
    byte[] EncodeKey(TerminalKeyEvent keyEvent);
    byte[] EncodeMouse(TerminalMouseEvent mouseEvent) => TerminalInputEncoder.EncodeMouse(mouseEvent, InputModes);
    byte[] EncodeFocus(bool focused) => TerminalInputEncoder.EncodeFocus(focused, InputModes.FocusReporting);

    byte[] EncodeWheel(int deltaLines, int column, int row, TerminalKeyModifiers modifiers = TerminalKeyModifiers.None)
    {
        if (deltaLines == 0)
        {
            return [];
        }

        var modes = InputModes;
        if (modes.MouseTracking != TerminalMouseTrackingMode.None)
        {
            var kind = deltaLines < 0 ? TerminalMouseEventKind.WheelUp : TerminalMouseEventKind.WheelDown;
            return EncodeMouse(new TerminalMouseEvent(kind, TerminalMouseButton.None, column, row, modifiers));
        }

        if (IsAlternateScreen && modes.AlternateScrollMode)
        {
            return TerminalInputEncoder.EncodeAlternateScroll(deltaLines, ApplicationCursorKeys);
        }

        return [];
    }

    FrameSnapshot CaptureFrame();
}
