using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.DataGrid;
using AwA.Arc.RichTextEditor;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Productivity.Tests.Issue24Shortcuts;

[Collection("ProductivityTheme")]
public sealed class PlatformShortcutsTests
{
    [Theory]
    [InlineData(KeyModifiers.None, false, false)]
    [InlineData(KeyModifiers.Meta, true, false)]
    [InlineData(KeyModifiers.Control, false, true)]
    [InlineData(KeyModifiers.Meta | KeyModifiers.Shift, true, false)]
    [InlineData(KeyModifiers.Control | KeyModifiers.Shift, false, true)]
    [InlineData(KeyModifiers.Meta | KeyModifiers.Alt, true, false)]
    [InlineData(KeyModifiers.Control | KeyModifiers.Alt, false, true)]
    [InlineData(KeyModifiers.Control | KeyModifiers.Meta, true, true)]
    [InlineData(KeyModifiers.Alt | KeyModifiers.Shift, false, false)]
    public void HasPrimaryModifier_ModifiersOverload_MatchesAppleVsNonApple(
        KeyModifiers modifiers,
        bool expectedOnApple,
        bool expectedOnNonApple)
    {
        Assert.Equal(expectedOnApple, ArcPlatformShortcuts.HasPrimaryModifier(modifiers, isApple: true));
        Assert.Equal(expectedOnNonApple, ArcPlatformShortcuts.HasPrimaryModifier(modifiers, isApple: false));
    }

    [Fact]
    public void PrimaryModifier_ReturnsMetaOnAppleAndControlElsewhere()
    {
        Assert.Equal(KeyModifiers.Meta, ArcPlatformShortcuts.PrimaryModifier(isApple: true));
        Assert.Equal(KeyModifiers.Control, ArcPlatformShortcuts.PrimaryModifier(isApple: false));
        Assert.Equal(
            ArcPlatformShortcuts.IsApplePlatform ? KeyModifiers.Meta : KeyModifiers.Control,
            ArcPlatformShortcuts.PrimaryModifier());
    }

    [Fact]
    public void HasPrimaryModifier_KeyEventOverload_RespectsPlatformAndGuardsNull()
    {
        Assert.Throws<ArgumentNullException>(() => ArcPlatformShortcuts.HasPrimaryModifier((KeyEvent)null!));

        using var host = new ProductivityHost(320, 120);
        var captured = new List<(KeyModifiers Mods, bool Apple, bool NonApple, bool Current)>();
        var box = new Div
        {
            TabIndex = 0,
            Class = "size-20",
            OnKeyDown = e => captured.Add((
                e.Modifiers,
                ArcPlatformShortcuts.HasPrimaryModifier(e, isApple: true),
                ArcPlatformShortcuts.HasPrimaryModifier(e, isApple: false),
                ArcPlatformShortcuts.HasPrimaryModifier(e))),
        };
        host.Mount(box);

        Element target = host.FindAll(e => e.TabIndex == 0).First();
        target.Focus();
        host.Frame();

        DispatchKey(host, PhysicalKey.KeyA, "a", KeyModifiers.Meta, ms: 16);
        DispatchKey(host, PhysicalKey.KeyA, "a", KeyModifiers.Control, ms: 48);
        DispatchKey(host, PhysicalKey.KeyA, "a", KeyModifiers.Alt | KeyModifiers.Shift, ms: 80);

        Assert.Equal(3, captured.Count);

        // Meta: true on Apple, false on non-Apple
        Assert.True(captured[0].Apple);
        Assert.False(captured[0].NonApple);
        Assert.Equal(ArcPlatformShortcuts.IsApplePlatform, captured[0].Current);

        // Control: false on Apple, true on non-Apple
        Assert.False(captured[1].Apple);
        Assert.True(captured[1].NonApple);
        Assert.Equal(!ArcPlatformShortcuts.IsApplePlatform, captured[1].Current);

        // Alt+Shift: false everywhere
        Assert.False(captured[2].Apple);
        Assert.False(captured[2].NonApple);
        Assert.False(captured[2].Current);
    }

    [Fact]
    public void LabelsAndFormatting_MatchAppleGlyphsAndNonAppleCtrlLabels()
    {
        Assert.Equal("⌘", ArcPlatformShortcuts.PrimaryModifierLabel(isApple: true));
        Assert.Equal("Ctrl", ArcPlatformShortcuts.PrimaryModifierLabel(isApple: false));
        Assert.Equal("Command", ArcPlatformShortcuts.PrimaryModifierAccessibleName(isApple: true));
        Assert.Equal("Control", ArcPlatformShortcuts.PrimaryModifierAccessibleName(isApple: false));

        Assert.Equal("⌘B", ArcPlatformShortcuts.FormatPrimaryShortcut("B", isApple: true));
        Assert.Equal("Ctrl+B", ArcPlatformShortcuts.FormatPrimaryShortcut("B", isApple: false));

        Assert.Equal("⇧⌘X", ArcPlatformShortcuts.FormatPrimaryShortcut("X", shift: true, isApple: true));
        Assert.Equal("Ctrl+Shift+X", ArcPlatformShortcuts.FormatPrimaryShortcut("X", shift: true, isApple: false));

        Assert.Equal("⌥⌘K", ArcPlatformShortcuts.FormatPrimaryShortcut("K", alt: true, isApple: true));
        Assert.Equal("Ctrl+Alt+K", ArcPlatformShortcuts.FormatPrimaryShortcut("K", alt: true, isApple: false));

        Assert.Equal("⌥⇧⌘K", ArcPlatformShortcuts.FormatPrimaryShortcut("K", shift: true, alt: true, isApple: true));
        Assert.Equal("Ctrl+Alt+Shift+K", ArcPlatformShortcuts.FormatPrimaryShortcut("K", shift: true, alt: true, isApple: false));

        Assert.Equal("⌘.", ArcPlatformShortcuts.FormatPrimaryShortcut(".", isApple: true));
        Assert.Equal("Ctrl+.", ArcPlatformShortcuts.FormatPrimaryShortcut(".", isApple: false));

        Assert.Throws<ArgumentNullException>(() => ArcPlatformShortcuts.FormatPrimaryShortcut(null!));
        Assert.Throws<ArgumentException>(() => ArcPlatformShortcuts.FormatPrimaryShortcut(string.Empty));
    }

    [Fact]
    public void RichTextEditor_ToolbarTooltips_UsePlatformPrimaryShortcutLabels()
    {
        using var host = new ProductivityHost(1000, 600);
        var editor = new AwA.Arc.RichTextEditor.RichTextEditor
        {
            Markdown = "Hello **world**",
            ShowToolbar = true,
        };
        host.Mount(editor);

        string expectedBold = "Bold (" + ArcPlatformShortcuts.FormatPrimaryShortcut("B") + ")";
        string expectedStrike = "Strikethrough (" + ArcPlatformShortcuts.FormatPrimaryShortcut("X", shift: true) + ")";
        string expectedUndo = "Undo (" + ArcPlatformShortcuts.FormatPrimaryShortcut("Z") + ")";

        Assert.Contains(host.FindAll(e => e.GetAttribute("title") == expectedBold), static _ => true);
        Assert.Contains(host.FindAll(e => e.GetAttribute("title") == expectedStrike), static _ => true);
        Assert.Contains(host.FindAll(e => e.GetAttribute("title") == expectedUndo), static _ => true);
    }

    [Fact]
    public void DataGrid_SelectAllShortcut_AcceptsPrimaryModifierAndRejectsOtherModifier()
    {
        using var host = new ProductivityHost(900, 500);
        var cols = new List<DataGridColumn>
        {
            new("name", "Name", DataGridColumnType.Text) { Width = 180 },
            new("amount", "Amount", DataGridColumnType.Number) { Width = 120 },
        };
        var rows = new List<DataGridRow>
        {
            new("r1", new Dictionary<string, object?> { ["name"] = "Alpha", ["amount"] = 10m }),
            new("r2", new Dictionary<string, object?> { ["name"] = "Beta", ["amount"] = 20m }),
        };
        var store = new DataGridStore(cols, rows);
        var grid = new AwA.Arc.DataGrid.DataGrid
        {
            Store = store,
            Height = 360f,
        };
        host.Mount(grid);

        Element viewport = host.FindAll(e => e.GetAttribute("role") == "grid").First();
        viewport.Focus();
        host.Frame();

        var initialRange = new DataGridCellRange(0, 0, 0, 0);
        Assert.Equal(initialRange, grid.Selection.PrimaryRange);

        KeyModifiers nonPrimary = ArcPlatformShortcuts.IsApplePlatform ? KeyModifiers.Control : KeyModifiers.Meta;
        DispatchKey(host, PhysicalKey.KeyA, "a", nonPrimary, ms: 16);
        Assert.Equal(initialRange, grid.Selection.PrimaryRange);
        Assert.Empty(host.FindAll(e => e.GetAttribute("aria-label") == "Edit Name"));

        KeyModifiers primary = ArcPlatformShortcuts.PrimaryModifier();
        DispatchKey(host, PhysicalKey.KeyA, "a", primary, ms: 48);
        Assert.Equal(new DataGridCellRange(0, 0, rows.Count - 1, cols.Count - 1), grid.Selection.PrimaryRange);
    }

    private static void DispatchKey(ProductivityHost host, PhysicalKey physicalKey, string key, KeyModifiers mods, int ms)
    {
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, physicalKey, mods, false, 0, TimeSpan.FromMilliseconds(ms), key));
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, physicalKey, mods, false, 0, TimeSpan.FromMilliseconds(ms + 16), key));
        host.Frame();
    }
}
