using System;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using EditorPosition = AwA.Arc.Editor.TextPosition;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class ImeCompositionCoverageTests
{
    private static KeyModifiers PrimaryModifier =>
        OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;

    private static void DispatchKey(ArcTestHost host, PhysicalKey physical, string logical, KeyModifiers modifiers = KeyModifiers.None)
    {
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, physical, modifiers, false, 0, host.Clock.Now, logical));
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, physical, modifiers, false, 0, host.Clock.Now, logical));
        host.Frame();
    }

    [Fact]
    public void Input_CjkImeComposition_StartUpdateCommitCancel_AndShortcutGuards()
    {
        using var host = new ArcTestHost(width: 640f, height: 240f);
        var ime = new RecordingTextInputMethod();
        host.Root.Input.TextInputMethod = ime;

        var state = new State<string>("Hello ");
        int submitCount = 0;

        host.Mount(() => new Div
        {
            Class = "p-4 w-[360px]",
            Children =
            [
                new Input
                {
                    Value = state.Value,
                    ValueChanged = v => state.Value = v,
                    OnSubmit = _ => submitCount++,
                },
            ],
        });

        var inputEl = Assert.IsType<InputElement>(host.FindBySlot("arc-input-control"));
        inputEl.Focus();
        inputEl.SetSelectionRange(inputEl.Value.Length, inputEl.Value.Length);
        host.Frame();

        Assert.NotNull(ime.Client);
        var client = ime.Client!;

        // 1. Composition start + multiple candidate/caret updates
        client.SetComposition("n", new TextInputRange(1, 1));
        host.Frame();
        Assert.NotNull(client.Composition);

        client.SetComposition("nihao", new TextInputRange(5, 5));
        host.Frame();
        Assert.NotNull(client.Composition);

        client.SetComposition("你好", new TextInputRange(1, 2));
        host.Frame();
        Assert.NotNull(client.Composition);

        // 2. Enter during active composition must not prematurely fire OnSubmit
        DispatchKey(host, PhysicalKey.Enter, "Enter");
        Assert.Equal(0, submitCount);

        // 3. Commit CJK candidate: appears exactly once, clears preedit, advances caret
        client.Commit("你好");
        host.Frame();
        Assert.Null(client.Composition);
        Assert.Equal("Hello 你好", inputEl.Value);
        Assert.Equal("Hello 你好", state.Value);
        Assert.Equal("Hello 你好".Length, inputEl.SelectionStart);
        Assert.Equal("Hello 你好".Length, inputEl.SelectionEnd);

        // 4. Cancel composition clears preedit and preserves committed content + focus
        client.SetComposition("shijie", new TextInputRange(6, 6));
        host.Frame();
        Assert.NotNull(client.Composition);

        client.SetComposition(string.Empty, default);
        host.Frame();
        Assert.Null(client.Composition);
        Assert.Equal("Hello 你好", inputEl.Value);
        Assert.Equal("Hello 你好", state.Value);
        Assert.Same(inputEl, host.Root.FocusManager.FocusedElement);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Textarea_CjkImeComposition_StartUpdateCommitCancel_PreservesMultilineContent()
    {
        using var host = new ArcTestHost(width: 640f, height: 320f);
        var ime = new RecordingTextInputMethod();
        host.Root.Input.TextInputMethod = ime;

        var state = new State<string>("第一行\n");
        host.Mount(() => new Div
        {
            Class = "p-4 w-[420px]",
            Children =
            [
                new Textarea
                {
                    Value = state.Value,
                    ValueChanged = v => state.Value = v,
                    Rows = 4,
                },
            ],
        });

        var areaEl = host.FindBySlot("arc-textarea");
        Assert.NotNull(areaEl);
        areaEl!.Focus();
        if (areaEl is InputElement input)
        {
            input.SetSelectionRange(input.Value.Length, input.Value.Length);
        }
        host.Frame();

        Assert.NotNull(ime.Client);
        var client = ime.Client!;

        // 1. Start + multiple updates
        client.SetComposition("z", new TextInputRange(1, 1));
        host.Frame();
        Assert.NotNull(client.Composition);

        client.SetComposition("zhongwen", new TextInputRange(8, 8));
        host.Frame();
        Assert.NotNull(client.Composition);

        client.SetComposition("中文测试", new TextInputRange(2, 4));
        host.Frame();
        Assert.NotNull(client.Composition);

        // 2. Commit once without loss or duplication
        client.Commit("中文测试");
        host.Frame();
        Assert.Null(client.Composition);
        Assert.Equal("第一行\n中文测试", state.Value);

        // 3. Cancel clears preedit and keeps multiline content and focus intact
        client.SetComposition("quxiao", new TextInputRange(6, 6));
        host.Frame();
        Assert.NotNull(client.Composition);

        client.SetComposition(string.Empty, default);
        host.Frame();
        Assert.Null(client.Composition);
        Assert.Equal("第一行\n中文测试", state.Value);
        Assert.Same(areaEl, host.Root.FocusManager.FocusedElement);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CodeEditor_CjkImeComposition_StartUpdateCommitCancel_AndShortcutGuards()
    {
        using var host = new ArcTestHost(width: 820f, height: 360f);
        var ime = new RecordingTextInputMethod();
        host.Root.Input.TextInputMethod = ime;

        CodeEditor? editor = null;
        host.Mount(new CodeEditor
        {
            Text = "var label = \"\";",
            LanguageId = "csharp",
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var surfaceEl = host.FindBySlot("arc-code-editor")!;
        host.Click(surfaceEl);
        editor!.SetPosition(new EditorPosition(1, 14)); // inside ""
        host.Frame();

        Assert.Same(editor.Surface.TextInputClient, ime.Client);
        var client = ime.Client!;
        var caretBefore = client.GetCaretRect();

        // 1. Start + multiple updates (pinyin -> candidate replacement -> caret change)
        client.SetComposition("h", new TextInputRange(1, 1));
        host.Frame();
        Assert.True(editor.IsImeComposing);
        Assert.Equal("h", editor.Surface.TextInputClient.PreeditText);

        client.SetComposition("hanyu", new TextInputRange(5, 5));
        host.Frame();
        Assert.Equal("hanyu", editor.Surface.TextInputClient.PreeditText);
        Assert.True(client.GetCaretRect().Left >= caretBefore.Left);

        client.SetComposition("汉语", new TextInputRange(1, 2));
        host.Frame();
        Assert.Equal("汉语", editor.Surface.TextInputClient.PreeditText);

        // 2. Shortcuts & navigation keys during active composition must be suppressed (no newline, no indent, no select-all/undo corruption)
        string textBeforeKeys = editor.GetText();
        DispatchKey(host, PhysicalKey.Enter, "Enter");
        DispatchKey(host, PhysicalKey.Tab, "Tab");
        DispatchKey(host, PhysicalKey.ArrowLeft, "ArrowLeft");
        DispatchKey(host, PhysicalKey.KeyA, "a", PrimaryModifier);
        DispatchKey(host, PhysicalKey.KeyC, "c", PrimaryModifier);
        DispatchKey(host, PhysicalKey.KeyV, "v", PrimaryModifier);
        DispatchKey(host, PhysicalKey.KeyZ, "z", PrimaryModifier);
        DispatchKey(host, PhysicalKey.Escape, "Escape");
        Assert.Equal(textBeforeKeys, editor.GetText());
        Assert.True(editor.IsImeComposing);

        // 3. Commit inserts CJK text exactly once and advances caret cleanly
        client.Commit("汉语");
        host.Frame();
        Assert.False(editor.IsImeComposing);
        Assert.Null(client.Composition);
        Assert.Equal("var label = \"汉语\";", editor.GetText());
        Assert.Equal(new EditorPosition(1, 16), editor.GetPosition());

        // 4. Cancel composition clears preedit without mutating document or caret
        client.SetComposition("shanchu", new TextInputRange(7, 7));
        host.Frame();
        Assert.True(editor.IsImeComposing);

        client.SetComposition(string.Empty, default);
        host.Frame();
        Assert.False(editor.IsImeComposing);
        Assert.Null(client.Composition);
        Assert.Equal("var label = \"汉语\";", editor.GetText());
        Assert.Equal(new EditorPosition(1, 16), editor.GetPosition());
        Assert.Empty(host.Diagnostics);
    }

    private sealed class RecordingTextInputMethod : TextInputMethod
    {
        public int ShowCount { get; private set; }
        public int NotifyCount { get; private set; }
        public int ResetCount { get; private set; }

        protected override void OnClientChanged(ITextInputClient? oldClient, ITextInputClient? newClient) { }
        public override void Show() => ShowCount++;
        public override void NotifyStateChanged() => NotifyCount++;
        public override void ResetComposition() => ResetCount++;
    }
}
