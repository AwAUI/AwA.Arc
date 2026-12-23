using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using AwA.Arc.Terminal;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Imaging;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.MediaAndProtocol.Tests;

[Collection("MediaAndProtocolTheme")]
public sealed class TerminalProtocolTests
{
    [Fact]
    public void KittyKeyboardProtocol_StackQueriesAndEncodingWorkPerScreen()
    {
        using var vt = new ManagedVtBackend(columns: 60, rows: 10);
        var replies = new List<string>();
        vt.OutputReady += (_, bytes) => replies.Add(Encoding.ASCII.GetString(bytes));

        // Initial query -> 0
        vt.Feed("\x1b[?u");
        Assert.Equal("\x1b[?0u", replies[^1]);

        // Push disambiguate + event types (1 | 2 = 3)
        vt.Feed("\x1b[>3u\x1b[?u");
        Assert.Equal(KittyKeyboardFlags.DisambiguateEscapeCodes | KittyKeyboardFlags.ReportEventTypes, vt.InputModes.KittyKeyboard);
        Assert.Equal("\x1b[?3u", replies[^1]);

        // Shift+Enter -> CSI 13;2u, Escape -> CSI 27u, Key release -> CSI 97;1:3u
        Assert.Equal("\x1b[13;2u", Encoding.ASCII.GetString(vt.EncodeKey(new TerminalKeyEvent("Enter", TerminalKeyModifiers.Shift))));
        Assert.Equal("\x1b[27u", Encoding.ASCII.GetString(vt.EncodeKey(new TerminalKeyEvent("Escape"))));
        Assert.Equal("\x1b[97;1:3u", Encoding.ASCII.GetString(vt.EncodeKey(new TerminalKeyEvent("a") { Kind = TerminalKeyEventKind.Release })));

        // Alternate screen has its own independent Kitty keyboard stack
        vt.Feed("\x1b[?1049h\x1b[?u");
        Assert.Equal(KittyKeyboardFlags.None, vt.InputModes.KittyKeyboard);
        Assert.Equal("\x1b[?0u", replies[^1]);

        // Set ReportAllKeysAsEscapeCodes | ReportAssociatedText (8 | 16 = 24) in alt screen
        vt.Feed("\x1b[=24;1u");
        Assert.Equal(KittyKeyboardFlags.ReportAllKeysAsEscapeCodes | KittyKeyboardFlags.ReportAssociatedText, vt.InputModes.KittyKeyboard);
        string plainA = Encoding.ASCII.GetString(vt.EncodeKey(new TerminalKeyEvent("a", Text: "a")));
        Assert.Contains("\x1b[97", plainA);
        Assert.EndsWith("u", plainA);

        // Return to primary screen -> stack preserved, pop restores 0
        vt.Feed("\x1b[?1049l");
        Assert.Equal(KittyKeyboardFlags.DisambiguateEscapeCodes | KittyKeyboardFlags.ReportEventTypes, vt.InputModes.KittyKeyboard);
        vt.Feed("\x1b[<1u");
        Assert.Equal(KittyKeyboardFlags.None, vt.InputModes.KittyKeyboard);
    }

    [Fact]
    public void ModifyOtherKeys_AndWin32InputMode_EncodeAndQueryCorrectly()
    {
        using var vt = new ManagedVtBackend(columns: 60, rows: 10);
        var replies = new List<string>();
        vt.OutputReady += (_, bytes) => replies.Add(Encoding.ASCII.GetString(bytes));

        // Enable modifyOtherKeys level 2 and query
        vt.Feed("\x1b[>4;2m\x1b[?4m");
        Assert.Equal(2, vt.InputModes.ModifyOtherKeysLevel);
        Assert.Equal("\x1b[>4;2m", replies[^1]);

        Assert.Equal("\x1b[27;2;13~", Encoding.ASCII.GetString(vt.EncodeKey(new TerminalKeyEvent("Enter", TerminalKeyModifiers.Shift))));
        Assert.Equal("\x1b[27;5;13~", Encoding.ASCII.GetString(vt.EncodeKey(new TerminalKeyEvent("Enter", TerminalKeyModifiers.Control))));
        Assert.Equal("\x1b[27;5;59~", Encoding.ASCII.GetString(vt.EncodeKey(new TerminalKeyEvent(";", TerminalKeyModifiers.Control))));

        // Reset modifyOtherKeys
        vt.Feed("\x1b[>4m");
        Assert.Equal(0, vt.InputModes.ModifyOtherKeysLevel);

        // ConPTY win32-input-mode (DECSET 9001)
        vt.Feed("\x1b[?9001h");
        Assert.True(vt.InputModes.Win32InputMode);
        Assert.True(TerminalInputEncoder.TryMapPhysicalKeyToWin32(PhysicalKey.KeyA, "a", out ushort vkA, out ushort scA));
        Assert.Equal((ushort)0x41, vkA);
        Assert.True(scA > 0);

        string winPress = Encoding.ASCII.GetString(vt.EncodeKey(new TerminalKeyEvent("a", TerminalKeyModifiers.Control, "a")
        {
            Kind = TerminalKeyEventKind.Press,
            VirtualKey = vkA,
            ScanCode = scA,
        }));
        Assert.StartsWith("\x1b[65;", winPress);
        Assert.Contains(";1;8;1_", winPress); // Kd=1, LeftCtrl=0x08, Rc=1

        string winRelease = Encoding.ASCII.GetString(vt.EncodeKey(new TerminalKeyEvent("Enter")
        {
            Kind = TerminalKeyEventKind.Release,
        }));
        Assert.StartsWith("\x1b[13;", winRelease);
        Assert.EndsWith(";0;0;1_", winRelease); // Kd=0 on release

        vt.Feed("\x1b[?9001l");
        Assert.False(vt.InputModes.Win32InputMode);
    }

    [Fact]
    public void DeviceAttributes_Decrqm_AndOscColorQueries_EmitStandardReplies()
    {
        using var vt = new ManagedVtBackend(columns: 60, rows: 10);
        var replies = new List<string>();
        vt.OutputReady += (_, bytes) => replies.Add(Encoding.ASCII.GetString(bytes));

        vt.Feed("\x1b[c");
        Assert.Equal("\x1b[?62;4;22c", replies[^1]);

        vt.Feed("\x1b[>c");
        Assert.Equal("\x1b[>1;10;0c", replies[^1]);

        vt.Feed("\x1b[=c");
        Assert.StartsWith("\x1bP!|", replies[^1]);
        Assert.EndsWith("\x1b\\", replies[^1]);

        vt.Feed("\x1b[>q");
        Assert.Contains("AwA.Arc.Terminal", replies[^1]);

        vt.Feed("\x1b[5n");
        Assert.Equal("\x1b[0n", replies[^1]);

        vt.Feed("\x1b[3;5H\x1b[?6n");
        Assert.Equal("\x1b[?3;5R", replies[^1]);

        // DECRQM for recognized set, recognized reset, and unrecognized modes
        vt.Feed("\x1b[?1006h\x1b[?1006$p");
        Assert.Equal("\x1b[?1006;1$y", replies[^1]);
        vt.Feed("\x1b[?2026$p");
        Assert.Equal("\x1b[?2026;2$y", replies[^1]);
        vt.Feed("\x1b[?99999$p");
        Assert.Equal("\x1b[?99999;0$y", replies[^1]);

        // OSC 10 / 11 color query
        vt.Palette = new TerminalPalette
        {
            Foreground = new TerminalRgb(0x12, 0x34, 0x56),
            Background = new TerminalRgb(0xAB, 0xCD, 0xEF),
            Cursor = new TerminalRgb(0xFF, 0x00, 0x80),
        };
        vt.Feed("\x1b]10;?\x07");
        Assert.Equal("\x1b]10;rgb:1212/3434/5656\x1b\\", replies[^1]);
        vt.Feed("\x1b]11;?\x1b\\");
        Assert.Equal("\x1b]11;rgb:abab/cdcd/efef\x1b\\", replies[^1]);
    }

    [Fact]
    public void Decset2026_SynchronizedOutput_HoldsAndCoalescesFrameNotifications()
    {
        using var vt = new ManagedVtBackend(columns: 40, rows: 5);
        vt.Feed("BeforeSync");
        int frameEvents = 0;
        vt.FrameChanged += (_, _) => frameEvents++;

        // Begin synchronized update: intermediate feeds must NOT fire FrameChanged and CaptureFrame reports RenderHeld
        vt.Feed("\x1b[?2026h");
        Assert.True(vt.InputModes.SynchronizedOutput);
        Assert.Equal(0, frameEvents);

        vt.Feed("\x1b[1;1HIntermediate1");
        vt.Feed("\x1b[2;1HIntermediate2");
        Assert.Equal(0, frameEvents);

        var held = vt.CaptureFrame();
        Assert.True(held.RenderHeld);
        Assert.Contains("BeforeSync", held.Rows[0].GetPlainText());

        // End synchronized update: fires one coalesced FrameChanged with the final screen state
        vt.Feed("\x1b[?2026l");
        Assert.False(vt.InputModes.SynchronizedOutput);
        Assert.Equal(1, frameEvents);

        var final = vt.CaptureFrame();
        Assert.False(final.RenderHeld);
        Assert.Contains("Intermediate1", final.Rows[0].GetPlainText());
        Assert.Contains("Intermediate2", final.Rows[1].GetPlainText());
    }

    [Fact]
    public void MouseReporting_FocusReporting_AndAlternateScroll_WorkEndToEndInTerminalView()
    {
        using var vt = new ManagedVtBackend(columns: 50, rows: 8, maxScrollback: 100);
        for (int i = 1; i <= 20; i++)
        {
            vt.Feed($"scroll line {i:D2}\r\n");
        }

        var emitted = new List<string>();
        var view = new TerminalView
        {
            Backend = vt,
            Width = 500f,
            Height = 200f,
            OnData = bytes => emitted.Add(Encoding.ASCII.GetString(bytes)),
        };

        using var host = new MediaProtocolHost(600f, 300f);
        host.Mount(view);
        var surface = host.FindBySlot("arc-terminal-surface")!;
        var rect = surface.GetBoundingClientRect();
        var pt = new Point(rect.Left + 30f, rect.Top + 30f);

        // 1. Primary screen wheel scrolls scrollback (no mouse escape emitted)
        long bottomOffset = vt.CaptureFrame().Scrollbar.Offset;
        Assert.True(bottomOffset > 0);
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Wheel, PointerType.Mouse, 1, pt,
            PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(10),
            wheelDeltaY: 120f, preciseWheel: false));
        host.Frame();
        Assert.True(vt.CaptureFrame().Scrollbar.Offset < bottomOffset);
        Assert.Empty(emitted);

        // 2. Alternate screen + default AlternateScrollMode (1007) converts wheel to arrow keys
        vt.Feed("\x1b[?1049h\x1b[?1h");
        host.Frame();
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Wheel, PointerType.Mouse, 1, pt,
            PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(26),
            wheelDeltaY: -120f, preciseWheel: false));
        host.Frame();
        Assert.NotEmpty(emitted);
        Assert.Contains("\x1bOB", emitted[^1]); // Down arrow in application cursor mode

        // 3. DECSET 1002 + 1006 SGR mouse press/drag/release + wheel
        emitted.Clear();
        vt.Feed("\x1b[?1002h\x1b[?1006h");
        host.PointerDown(pt);
        host.PointerMove(new Point(pt.X + 40f, pt.Y + 30f));
        host.PointerUp(new Point(pt.X + 40f, pt.Y + 30f));
        Assert.Contains(emitted, s => s.StartsWith("\x1b[<0;", StringComparison.Ordinal) && s.EndsWith("M", StringComparison.Ordinal));
        Assert.Contains(emitted, s => s.StartsWith("\x1b[<32;", StringComparison.Ordinal) && s.EndsWith("M", StringComparison.Ordinal));
        Assert.Contains(emitted, s => s.StartsWith("\x1b[<0;", StringComparison.Ordinal) && s.EndsWith("m", StringComparison.Ordinal));

        // Wheel under SGR mouse tracking emits button 64/65
        emitted.Clear();
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Wheel, PointerType.Mouse, 1, pt,
            PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(42),
            wheelDeltaY: 120f, preciseWheel: false));
        host.Frame();
        Assert.Contains(emitted, s => s.StartsWith("\x1b[<64;", StringComparison.Ordinal));

        // 4. Focus reporting (DECSET 1004)
        vt.Feed("\x1b[?1004h");
        Assert.Equal("\x1b[I", Encoding.ASCII.GetString(vt.EncodeFocus(true)));
        Assert.Equal("\x1b[O", Encoding.ASCII.GetString(vt.EncodeFocus(false)));
    }

    [Fact]
    public void Osc133ExitCode_Osc52Clipboard_AndBracketedPasteWork()
    {
        using var vt = new ManagedVtBackend(columns: 60, rows: 10);
        var phases = new List<TerminalShellCommandEvent>();
        var clipRequests = new List<TerminalClipboardRequest>();
        vt.ShellCommandChanged += (_, e) => phases.Add(e);
        vt.ClipboardRequested += (_, req) => clipRequests.Add(req);

        vt.Feed("\x1b]133;A\x07$ \x1b]133;B\x07ls\x1b]133;C\x07output\r\n\x1b]133;D;42\x07");
        Assert.Equal(4, phases.Count);
        Assert.Equal(TerminalShellCommandPhase.PromptStart, phases[0].Phase);
        Assert.Equal(TerminalShellCommandPhase.CommandStart, phases[1].Phase);
        Assert.Equal(TerminalShellCommandPhase.CommandExecuted, phases[2].Phase);
        Assert.Equal(TerminalShellCommandPhase.CommandFinished, phases[3].Phase);
        Assert.Equal(42, phases[3].ExitCode);
        Assert.Equal(42, vt.LastCommandExitCode);

        string payload = Convert.ToBase64String(Encoding.UTF8.GetBytes("hello 剪贴板"));
        vt.Feed($"\x1b]52;c;{payload}\x07");
        vt.Feed("\x1b]52;c;?\x1b\\");
        Assert.Equal(2, clipRequests.Count);
        Assert.False(clipRequests[0].IsQuery);
        Assert.Equal("c", clipRequests[0].Selection);
        Assert.Equal("hello 剪贴板", clipRequests[0].Text);
        Assert.True(clipRequests[1].IsQuery);

        // TerminalView.PasteText respects BracketedPasteMode
        byte[]? pasted = null;
        var view = new TerminalView { Backend = vt, OnData = b => pasted = b };
        vt.Feed("\x1b[?2004h");
        view.PasteText("abc");
        Assert.Equal("\x1b[200~abc\x1b[201~", Encoding.UTF8.GetString(pasted!));
    }

    [Fact]
    public void SixelAndKittyGraphics_DecodePlaceRenderAndDeleteCleanly()
    {
        using var vt = new ManagedVtBackend(columns: 40, rows: 12);
        var replies = new List<string>();
        vt.OutputReady += (_, bytes) => replies.Add(Encoding.ASCII.GetString(bytes));

        // 1. Sixel: 4x6 solid red block (#0;2;100;0;0, '!' repeat 4 of '~' = all 6 vertical bits set)
        vt.Feed("\x1bP0;1;0q#0;2;100;0;0!4~\x1b\\");
        var sixelFrame = vt.CaptureFrame();
        Assert.Single(sixelFrame.Images);
        var sixelImg = sixelFrame.Images[0];
        Assert.Equal(4, sixelImg.PixelWidth);
        Assert.Equal(6, sixelImg.PixelHeight);
        Assert.Equal(255, sixelImg.RgbaPixels[0]); // R
        Assert.Equal(0, sixelImg.RgbaPixels[1]);   // G
        Assert.Equal(0, sixelImg.RgbaPixels[2]);   // B
        Assert.Equal(255, sixelImg.RgbaPixels[3]); // A

        // 2. Kitty Graphics query (a=q)
        byte[] onePxRgba = [0, 255, 0, 255];
        string b64OnePx = Convert.ToBase64String(onePxRgba);
        vt.Feed($"\x1b_Gi=77,a=q,f=32,s=1,v=1;{b64OnePx}\x1b\\");
        Assert.Equal("\x1b_Gi=77;OK\x1b\\", replies[^1]);

        // 3. Kitty Graphics zlib-compressed chunked PNG (f=100, o=z, m=1 -> m=0)
        byte[] pngBytes = CreateSolidPng(2, 2, new Color(0f, 0.5f, 1f, 1f));
        byte[] zlibPng = CompressZlib(pngBytes);
        string b64Zlib = Convert.ToBase64String(zlibPng);
        int split = b64Zlib.Length / 2;
        vt.Feed($"\x1b_Ga=T,f=100,o=z,i=88,c=4,r=2,m=1;{b64Zlib[..split]}\x1b\\");
        vt.Feed($"\x1b_Gm=0;{b64Zlib[split..]}\x1b\\");
        Assert.Equal("\x1b_Gi=88;OK\x1b\\", replies[^1]);

        var kittyFrame = vt.CaptureFrame();
        Assert.Equal(2, kittyFrame.Images.Count);
        var kittyImg = kittyFrame.Images[1];
        Assert.Equal(88u, kittyImg.ImageId);
        Assert.Equal(2, kittyImg.PixelWidth);
        Assert.Equal(2, kittyImg.PixelHeight);

        // Render via TerminalView to ensure Bitmap caching and DrawImage succeed headlessly
        var view = new TerminalView { Backend = vt, Width = 400f, Height = 240f };
        using var host = new MediaProtocolHost(480f, 300f);
        host.Mount(view);
        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(MediaProtocolHost.CountNonColorPixels(bmp, Color.White) > 20000);

        // Delete Kitty image 88 (a=d, d=I, i=88)
        vt.Feed("\x1b_Ga=d,d=I,i=88\x1b\\");
        Assert.Single(vt.CaptureFrame().Images);
    }

    [Fact]
    public void TerminalPtySession_RunsRealProcessAndDeliversOutputAndExitCode()
    {
        if (!TerminalPty.IsSupported) return;

        var options = OperatingSystem.IsWindows()
            ? new TerminalPtyOptions
            {
                FileName = "cmd.exe",
                Arguments = ["/c", "echo PTY_ROUNDTRIP_OK & exit 7"],
                Columns = 80,
                Rows = 24,
            }
            : new TerminalPtyOptions
            {
                FileName = "/bin/sh",
                Arguments = ["-c", "printf 'PTY_ROUNDTRIP_OK\\r\\n'; exit 7"],
                Columns = 80,
                Rows = 24,
            };

        using var exited = new ManualResetEventSlim(false);
        int observedExitCode = -1;
        using var session = TerminalPtySession.Start(
            options,
            onExited: (_, code) =>
            {
                observedExitCode = code;
                exited.Set();
            });

        Assert.True(exited.Wait(TimeSpan.FromSeconds(10)), "Timed out waiting for PTY child process to exit.");
        Assert.Equal(7, observedExitCode);

        // Wait briefly for any trailing output bytes to drain into the backend
        var deadline = DateTime.UtcNow.AddSeconds(2);
        bool found = false;
        string lastSnapshot = string.Empty;
        while (DateTime.UtcNow < deadline)
        {
            var frame = session.Backend.CaptureFrame();
            var sb = new StringBuilder();
            for (int r = 0; r < frame.Rows.Length; r++)
            {
                var line = frame.Rows[r].GetPlainText();
                if (!string.IsNullOrWhiteSpace(line))
                {
                    sb.AppendLine(line);
                }
                if (line.Contains("PTY_ROUNDTRIP_OK", StringComparison.Ordinal))
                {
                    found = true;
                    break;
                }
            }
            lastSnapshot = sb.ToString();
            if (found) break;
            Thread.Sleep(25);
        }

        Assert.True(found, $"Expected PTY output 'PTY_ROUNDTRIP_OK' in ManagedVtBackend frame. Actual frame text: '{lastSnapshot}'");
    }

    private static byte[] CreateSolidPng(int width, int height, Color color)
    {
        using var bmp = new Bitmap(new PixelSize(width, height));
        bmp.Clear(color);
        return PngCodec.Encode(bmp);
    }

    private static byte[] CompressZlib(byte[] raw)
    {
        using var ms = new MemoryStream();
        using (var zlib = new ZLibStream(ms, CompressionLevel.Fastest, leaveOpen: true))
        {
            zlib.Write(raw, 0, raw.Length);
        }
        return ms.ToArray();
    }
}
