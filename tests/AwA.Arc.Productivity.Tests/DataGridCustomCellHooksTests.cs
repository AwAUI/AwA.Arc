using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc.DataGrid;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Productivity.Tests;

[Collection("ProductivityTheme")]
public sealed class DataGridCustomCellHooksTests
{
    private static void PressKey(ProductivityHost host, PhysicalKey physical, string logical, KeyModifiers modifiers = KeyModifiers.None)
    {
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, physical, modifiers, false, 0, host.Clock.Now, logical));
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, physical, modifiers, false, 0, host.Clock.Now, logical));
        host.Frame();
    }

    [Fact]
    public void CustomCellTemplate_RendersBadgeProgressAndActions_AndFallsBackWhenNull()
    {
        using var host = new ProductivityHost(1100, 560);
        var store = new DataGridStore(
        [
            new DataGridColumn("status", "Status", DataGridColumnType.Text)
            {
                Width = 260,
                CellTemplate = ctx =>
                {
                    // Return null on row 2 to verify fallback to built-in renderer
                    if (ctx.Row.Id == "r2") return null;

                    var badge = new Span($"CUSTOM:{ctx.FormattedValue}:{(ctx.IsSelected ? "sel" : "idle")}")
                    {
                        Class = "min-w-0 truncate rounded-pill bg-accent-subtle px-2 py-0.5 text-xs text-accent",
                    };
                    badge.Attributes["data-slot"] = "custom-status-badge";

                    var approveBtn = new UIButton("Approve")
                    {
                        Class = "shrink-0 text-xs text-foreground cursor-pointer",
                        OnPointerDown = e => e.StopPropagation(),
                        OnClick = e =>
                        {
                            e.StopPropagation();
                            ctx.SetValue("Approved");
                        },
                    };
                    approveBtn.Attributes["data-slot"] = "custom-approve-btn";

                    return new Div
                    {
                        Class = "flex w-full items-center justify-between gap-2",
                        Children = [badge, approveBtn],
                    };
                },
            },
            new DataGridColumn("progress", "Progress", DataGridColumnType.Number)
            {
                Width = 160,
                CellTemplate = ctx =>
                {
                    decimal pct = ctx.Value is decimal d ? d : 0m;
                    var bar = new Div
                    {
                        Class = "h-2 rounded-full bg-accent",
                        Style = FormattableString.Invariant($"width: {pct:0}%;"),
                    };
                    bar.Attributes["data-slot"] = "custom-progress-bar";
                    bar.Attributes["data-pct"] = pct.ToString("0", CultureInfo.InvariantCulture);
                    return bar;
                },
            },
        ],
        [
            new DataGridRow("r1", new Dictionary<string, object?> { ["status"] = "Pending", ["progress"] = 65m }),
            new DataGridRow("r2", new Dictionary<string, object?> { ["status"] = "FallbackBuiltIn", ["progress"] = 90m }),
        ]);

        host.Mount(new AwA.Arc.DataGrid.DataGrid { Store = store });

        // Row 1 cell (0, 0) is active/selected by default; Row 2 returned null and fell back to built-in text rendering
        var customBadges = host.FindAllBySlot("custom-status-badge");
        Assert.Single(customBadges);
        Assert.Contains("CUSTOM:Pending:sel", customBadges[0].TextContent, StringComparison.Ordinal);

        var r2Cell = host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "status")[1];
        Assert.Contains("FallbackBuiltIn", r2Cell.TextContent, StringComparison.Ordinal);
        var r2Rect = r2Cell.GetBoundingClientRect();
        host.ClickPoint(new Point(r2Rect.Left + r2Rect.Width * 0.5f, r2Rect.Top + r2Rect.Height * 0.5f));
        Assert.Contains("CUSTOM:Pending:idle", host.FindBySlot("custom-status-badge")!.TextContent, StringComparison.Ordinal);

        var bars = host.FindAllBySlot("custom-progress-bar");
        Assert.Equal(2, bars.Count);
        Assert.Equal("65", bars[0].GetAttribute("data-pct"));
        Assert.Equal("90", bars[1].GetAttribute("data-pct"));

        // Clicking inline action button mutates store with full undo support
        var approveBtn = host.FindBySlot("custom-approve-btn")!;
        var approveRect = approveBtn.GetBoundingClientRect();
        host.ClickPoint(new Point(approveRect.Left + approveRect.Width * 0.5f, approveRect.Top + approveRect.Height * 0.5f));
        Assert.Equal("Approved", store.GetValue("r1", "status"));
        Assert.Contains("CUSTOM:Approved", host.FindBySlot("custom-status-badge")!.TextContent, StringComparison.Ordinal);
        Assert.True(store.CanUndo);
        store.Undo();
        Assert.Equal("Pending", store.GetValue("r1", "status"));
    }

    [Fact]
    public void CustomCellEditorTemplate_SupportsDraftValidationCommitCancelUndoAndFocusRestoration()
    {
        using var host = new ProductivityHost(1100, 560);
        int cellChangeEvents = 0;
        var store = new DataGridStore(
        [
            new DataGridColumn("score", "Score", DataGridColumnType.Number)
            {
                Width = 180,
                Validator = val => val is decimal d && d is >= 0m and <= 100m
                    ? DataGridValidationResult.Ok
                    : DataGridValidationResult.Error("Score must be 0..100"),
                CellEditorTemplate = ctx =>
                {
                    var input = new UIInput
                    {
                        Ref = ctx.EditorRef,
                        Value = ctx.DraftText,
                        Class = "h-7 w-full rounded-[4px] border border-accent bg-surface px-1.5 text-xs text-foreground outline-none",
                        OnInput = e => ctx.UpdateDraft(e.Value),
                        OnSubmit = _ => ctx.Commit(DataGridNavigationKey.Enter),
                        OnKeyDown = ctx.HandleKeyDown,
                    };
                    input.Attributes["data-slot"] = "custom-score-editor";
                    input.Attributes["aria-label"] = "Custom Score Editor";
                    return input;
                },
            },
            new DataGridColumn("note", "Note", DataGridColumnType.Text) { Width = 180 },
        ],
        [
            new DataGridRow("r1", new Dictionary<string, object?> { ["score"] = 42m, ["note"] = "Alpha" }),
            new DataGridRow("r2", new Dictionary<string, object?> { ["score"] = 88m, ["note"] = "Beta" }),
        ]);

        host.Mount(new AwA.Arc.DataGrid.DataGrid
        {
            Store = store,
            OnCellsChanged = (_, _) => cellChangeEvents++,
        });

        var scoreCells = host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "score");
        var noteCells = host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "note");

        // 1. Start editing via F2 -> custom editor auto-focuses
        host.Click(scoreCells[0]);
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();

        var editorEl = Assert.Single(host.FindAllBySlot("custom-score-editor"));
        Assert.Same(editorEl, host.Root.FocusManager.FocusedElement);

        // 2. Invalid value (150) fails validation: store is untouched, editor stays open, switching cell is blocked
        host.Root.Input.DispatchTextInput("150");
        host.Frame();
        PressKey(host, PhysicalKey.Enter, "Enter");
        Assert.Equal(42m, store.GetValue("r1", "score"));
        Assert.Equal(0, cellChangeEvents);
        Assert.NotNull(host.FindBySlot("custom-score-editor"));
        Assert.Contains("Score must be 0..100", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        // Attempting to click another cell while invalid must stay in edit mode without corrupting store
        host.Click(noteCells[0]);
        Assert.Equal(42m, store.GetValue("r1", "score"));
        Assert.NotNull(host.FindBySlot("custom-score-editor"));

        // 3. Escape cancels without mutating store and restores focus to grid viewport
        PressKey(host, PhysicalKey.Escape, "Escape");
        Assert.Equal(42m, store.GetValue("r1", "score"));
        Assert.Null(host.FindBySlot("custom-score-editor"));
        Assert.Equal("grid", host.Root.FocusManager.FocusedElement?.GetAttribute("role"));

        // 4. Direct typing starts custom editor, valid value commits once on Tab and restores focus + moves right
        PressKey(host, PhysicalKey.Digit7, "7");
        host.Frame();
        var editor2 = Assert.Single(host.FindAllBySlot("custom-score-editor"));
        Assert.Same(editor2, host.Root.FocusManager.FocusedElement);
        host.Root.Input.DispatchTextInput("5");
        host.Frame();
        PressKey(host, PhysicalKey.Tab, "Tab");

        Assert.Equal(75m, store.GetValue("r1", "score"));
        Assert.Equal(1, cellChangeEvents);
        Assert.Null(host.FindBySlot("custom-score-editor"));
        Assert.Equal("grid", host.Root.FocusManager.FocusedElement?.GetAttribute("role"));

        // 5. Undo / Redo roundtrip works through DataGridStore
        Assert.NotNull(store.Undo());
        Assert.Equal(42m, store.GetValue("r1", "score"));
        Assert.NotNull(store.Redo());
        Assert.Equal(75m, store.GetValue("r1", "score"));
    }

    [Fact]
    public void CustomCellEditorTemplate_StructuredDraftValue_PreservesDraftAcrossVirtualizationAndPinnedColumns()
    {
        using var host = new ProductivityHost(900, 420);
        var cols = new List<DataGridColumn>
        {
            new DataGridColumn("priority", "Priority", DataGridColumnType.Number)
            {
                Width = 180,
                PinSide = DataGridPinSide.Left,
                CellTemplate = ctx =>
                {
                    var tag = new Span($"P:{ctx.Value}") { Class = "text-xs font-medium" };
                    tag.Attributes["data-slot"] = "pinned-priority-cell";
                    return tag;
                },
                CellEditorTemplate = ctx =>
                {
                    decimal current = ctx.DraftValue is decimal d ? d : 1m;
                    var incBtn = new UIButton($"Draft={current:0}")
                    {
                        Ref = ctx.EditorRef,
                        Class = "h-7 px-2 text-xs border border-accent bg-surface cursor-pointer",
                        OnPointerDown = e => e.StopPropagation(),
                        OnClick = e =>
                        {
                            e.StopPropagation();
                            ctx.UpdateDraftValue(current + 1m);
                        },
                        OnKeyDown = ctx.HandleKeyDown,
                    };
                    incBtn.Attributes["data-slot"] = "structured-priority-inc";

                    var saveBtn = new UIButton("Save")
                    {
                        Class = "h-7 px-2 text-xs bg-accent text-accent-foreground cursor-pointer",
                        OnPointerDown = e => e.StopPropagation(),
                        OnClick = e =>
                        {
                            e.StopPropagation();
                            ctx.Commit(null);
                        },
                    };
                    saveBtn.Attributes["data-slot"] = "structured-priority-save";

                    return new Div
                    {
                        Class = "flex items-center gap-1",
                        Children = [incBtn, saveBtn],
                    };
                },
            },
        };
        for (int c = 0; c < 10; c++)
        {
            cols.Add(new DataGridColumn($"c{c}", $"Col {c}", DataGridColumnType.Text) { Width = 140 });
        }

        var rows = new List<DataGridRow>(80);
        for (int r = 0; r < 80; r++)
        {
            var values = new Dictionary<string, object?> { ["priority"] = (decimal)(r % 3 + 1) };
            for (int c = 0; c < 10; c++) values[$"c{c}"] = $"R{r}-C{c}";
            rows.Add(new DataGridRow($"r{r}", values));
        }

        var store = new DataGridStore(cols, rows);
        var grid = new AwA.Arc.DataGrid.DataGrid { Store = store, Height = 320f, ViewportWidth = 760 };
        host.Mount(grid);

        // Pinned column renders custom template across visible rows
        Assert.NotEmpty(host.FindAllBySlot("pinned-priority-cell"));

        // Enter custom structured editor on row 0 (pinned left), increment draft twice (1 -> 3)
        var firstPriorityCell = host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "priority")[0];
        host.Click(firstPriorityCell);
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();

        Assert.Same(host.FindBySlot("structured-priority-inc"), host.Root.FocusManager.FocusedElement);
        host.Click(host.FindBySlot("structured-priority-inc")!);
        host.Click(host.FindBySlot("structured-priority-inc")!);
        Assert.Equal("Draft=3", host.FindBySlot("structured-priority-inc")!.TextContent);
        Assert.Equal(1m, store.GetValue("r0", "priority")); // still draft only

        // Scroll far down so row 0 is virtualized out, then scroll back to top
        var scroller = Assert.Single(host.FindAll(e => e.GetAttribute("role") == "grid"));
        scroller.ScrollController.JumpTo(0, 1600);
        host.Frame();
        host.Frame();
        Assert.Null(host.FindBySlot("structured-priority-inc"));

        scroller.ScrollController.JumpTo(0, 0);
        host.Frame();
        host.Frame();

        // Draft value (3) must still be preserved after virtualization recycle
        Assert.Equal("Draft=3", host.FindBySlot("structured-priority-inc")!.TextContent);

        // Commit writes exactly once to store and restores focus to grid
        host.Click(host.FindBySlot("structured-priority-save")!);
        Assert.Equal(3m, store.GetValue("r0", "priority"));
        Assert.Null(host.FindBySlot("structured-priority-inc"));
        Assert.Equal("grid", host.Root.FocusManager.FocusedElement?.GetAttribute("role"));
    }

    [Fact]
    public void BuiltInRichEditors_FocusOnOpen_AndRestoreGridFocusOnCancelOrCommit()
    {
        using var host = new ProductivityHost(1100, 560);
        var store = new DataGridStore(
        [
            new DataGridColumn("notes", "Notes", DataGridColumnType.MultilineText) { Width = 200 },
            new DataGridColumn("qty", "Qty", DataGridColumnType.Number) { Width = 160, UseStepper = true },
            new DataGridColumn("lookup", "Owner", DataGridColumnType.Lookup) { Width = 180, SelectOptions = ["Alice", "Bob", "Carol"] },
            new DataGridColumn("avatar", "Avatar", DataGridColumnType.Image) { Width = 180 },
        ],
        [
            new DataGridRow("r1", new Dictionary<string, object?>
            {
                ["notes"] = "Line 1",
                ["qty"] = 5m,
                ["lookup"] = "Alice",
                ["avatar"] = "https://example.com/a.png",
            }),
        ]);

        host.Mount(new AwA.Arc.DataGrid.DataGrid { Store = store });

        // 1. MultilineText focuses TextArea and restores grid focus on Escape
        var notesCell = Assert.Single(host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "notes"));
        host.Click(notesCell);
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();
        var notesArea = Assert.Single(host.FindAll(e => e.GetAttribute("aria-label") == "Edit Notes"));
        Assert.Same(notesArea, host.Root.FocusManager.FocusedElement);
        PressKey(host, PhysicalKey.Escape, "Escape");
        Assert.Equal("grid", host.Root.FocusManager.FocusedElement?.GetAttribute("role"));

        // 2. Numeric stepper focuses its InputElement and restores grid focus on Escape
        var qtyCell = Assert.Single(host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "qty"));
        host.Click(qtyCell);
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();
        Assert.IsType<InputElement>(host.Root.FocusManager.FocusedElement);
        PressKey(host, PhysicalKey.Escape, "Escape");
        Assert.Equal("grid", host.Root.FocusManager.FocusedElement?.GetAttribute("role"));

        // 3. Lookup focuses its search InputElement and restores grid focus on Escape
        var lookupCell = Assert.Single(host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "lookup"));
        host.Click(lookupCell);
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();
        Assert.IsType<InputElement>(host.Root.FocusManager.FocusedElement);
        PressKey(host, PhysicalKey.Escape, "Escape");
        Assert.Equal("grid", host.Root.FocusManager.FocusedElement?.GetAttribute("role"));

        // 4. Image URI editor focuses its InputElement and restores grid focus on Escape
        var avatarCell = Assert.Single(host.FindAll(e => e.GetAttribute("role") == "gridcell" && e.GetAttribute("data-col-key") == "avatar"));
        host.Click(avatarCell);
        PressKey(host, PhysicalKey.F2, "F2");
        host.Frame();
        Assert.IsType<InputElement>(host.Root.FocusManager.FocusedElement);
        PressKey(host, PhysicalKey.Escape, "Escape");
        Assert.Equal("grid", host.Root.FocusManager.FocusedElement?.GetAttribute("role"));
    }
}
