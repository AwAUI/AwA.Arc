using System;
using System.Collections.Generic;
using AwA.Arc.DataGrid;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Productivity.Tests;

[Collection("ProductivityTheme")]
public sealed class DataGridImeCompositionTests
{
    private static KeyModifiers PrimaryModifier =>
        OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;

    private static void PressKey(ProductivityHost host, PhysicalKey physical, string logical, KeyModifiers modifiers = KeyModifiers.None)
    {
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, physical, modifiers, false, 0, host.Clock.Now, logical));
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, physical, modifiers, false, 0, host.Clock.Now, logical));
        host.Frame();
    }

    [Fact]
    public void DataGrid_TextInlineEditor_CjkImeStartUpdateCommitCancel_AndShortcutGuards()
    {
        using var host = new ProductivityHost(1000, 520);
        var ime = new RecordingTextInputMethod();
        host.Root.Input.TextInputMethod = ime;

        var store = new DataGridStore(
            [
                new DataGridColumn("title", "Title", DataGridColumnType.Text) { Width = 220 },
                new DataGridColumn("other", "Other", DataGridColumnType.Text) { Width = 180 },
            ],
            [
                new DataGridRow("r1", new Dictionary<string, object?> { ["title"] = "Order", ["other"] = "Next" }),
            ]);

        host.Mount(new AwA.Arc.DataGrid.DataGrid { Store = store });

        var cell = Assert.Single(host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "title"));
        host.Click(cell);
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();

        var editor = Assert.Single(host.FindAll(e => e.GetAttribute("aria-label") == "Edit Title"));
        var input = Assert.IsType<InputElement>(editor);
        Assert.Same(input, host.Root.FocusManager.FocusedElement);
        Assert.NotNull(ime.Client);

        var client = ime.Client!;
        // Place caret at end so existing "Order" stays intact while appending CJK composition
        input.SetSelectionRange(input.Value.Length, input.Value.Length);

        // 1. Start + multiple updates (pinyin -> candidate replacement -> caret change)
        client.SetComposition("z", new TextInputRange(1, 1));
        host.Frame();
        Assert.NotNull(client.Composition);
        Assert.Equal("Order", store.GetValue("r1", "title")); // store must stay untouched during draft/composition

        client.SetComposition("zhongw", new TextInputRange(6, 6));
        host.Frame();
        Assert.NotNull(client.Composition);

        client.SetComposition("中文", new TextInputRange(1, 2));
        host.Frame();
        Assert.NotNull(client.Composition);

        // 2. Shortcuts & navigation keys during active composition must NOT cancel/commit/navigate the cell
        PressKey(host, PhysicalKey.Escape, "Escape");
        PressKey(host, PhysicalKey.Tab, "Tab");
        PressKey(host, PhysicalKey.Enter, "Enter");
        PressKey(host, PhysicalKey.KeyZ, "z", PrimaryModifier);
        PressKey(host, PhysicalKey.KeyA, "a", PrimaryModifier);
        Assert.Single(host.FindAll(e => e.GetAttribute("aria-label") == "Edit Title"));
        Assert.Equal("Order", store.GetValue("r1", "title"));

        // 3. Commit CJK text: appears exactly once, exits composition, store still isolated until Enter
        client.Commit("中文");
        host.Frame();
        Assert.Null(client.Composition);
        Assert.Equal("Order中文", input.Value);
        Assert.Equal("Order", store.GetValue("r1", "title"));

        // 4. Cancel / reset composition must clear preedit without altering draft or losing focus
        client.SetComposition("quxiao", new TextInputRange(6, 6));
        host.Frame();
        Assert.NotNull(client.Composition);

        client.SetComposition(string.Empty, default);
        host.Frame();
        Assert.Null(client.Composition);
        Assert.Equal("Order中文", input.Value);
        Assert.Same(input, host.Root.FocusManager.FocusedElement);

        // 5. Explicit Enter after composition commits once to store and restores focus to grid
        PressKey(host, PhysicalKey.Enter, "Enter");
        Assert.Equal("Order中文", store.GetValue("r1", "title"));
        Assert.Empty(host.FindAll(e => e.GetAttribute("aria-label") == "Edit Title"));
        Assert.Equal("grid", host.Root.FocusManager.FocusedElement?.GetAttribute("role"));
    }

    [Fact]
    public void DataGrid_MultilineInlineEditor_CjkImeStartUpdateCommitCancel_AndShortcutGuards()
    {
        using var host = new ProductivityHost(1000, 520);
        var ime = new RecordingTextInputMethod();
        host.Root.Input.TextInputMethod = ime;

        var store = new DataGridStore(
            [new DataGridColumn("notes", "Notes", DataGridColumnType.MultilineText) { Width = 240 }],
            [new DataGridRow("r1", new Dictionary<string, object?> { ["notes"] = "首行\n" })]);

        host.Mount(new AwA.Arc.DataGrid.DataGrid { Store = store });

        var cell = Assert.Single(host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "notes"));
        host.Click(cell);
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();

        var area = Assert.Single(host.FindAll(e => e.GetAttribute("aria-label") == "Edit Notes"));
        Assert.Same(area, host.Root.FocusManager.FocusedElement);
        Assert.NotNull(ime.Client);

        var client = ime.Client!;
        if (area is InputElement areaInput)
        {
            areaInput.SetSelectionRange(areaInput.Value.Length, areaInput.Value.Length);
        }

        // Start + candidate updates
        client.SetComposition("duohang", new TextInputRange(7, 7));
        host.Frame();
        Assert.NotNull(client.Composition);

        client.SetComposition("多行", new TextInputRange(2, 2));
        host.Frame();
        Assert.NotNull(client.Composition);

        // Escape and Primary+Enter during active composition must not close or commit the cell
        PressKey(host, PhysicalKey.Escape, "Escape");
        PressKey(host, PhysicalKey.Enter, "Enter", PrimaryModifier);
        Assert.Single(host.FindAll(e => e.GetAttribute("aria-label") == "Edit Notes"));
        Assert.Equal("首行\n", store.GetValue("r1", "notes"));

        // Commit appears exactly once
        client.Commit("多行说明");
        host.Frame();
        Assert.Null(client.Composition);

        // Cancel a follow-up composition leaves committed text untouched
        client.SetComposition("ceshi", new TextInputRange(5, 5));
        host.Frame();
        client.SetComposition(string.Empty, default);
        host.Frame();
        Assert.Null(client.Composition);

        // Primary+Enter commits multiline draft to store and restores focus to grid
        PressKey(host, PhysicalKey.Enter, "Enter", PrimaryModifier);
        Assert.Equal("首行\n多行说明", store.GetValue("r1", "notes"));
        Assert.Empty(host.FindAll(e => e.GetAttribute("aria-label") == "Edit Notes"));
        Assert.Equal("grid", host.Root.FocusManager.FocusedElement?.GetAttribute("role"));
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
