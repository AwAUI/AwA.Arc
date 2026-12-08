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

    event EventHandler? FrameChanged;
    event EventHandler? Bell;
    event EventHandler<string>? TitleChanged;
    event EventHandler<byte[]>? OutputReady;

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
    FrameSnapshot CaptureFrame();
}
