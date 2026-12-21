using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class IndustrialControlsTests
{
    [Fact]
    public void VirtualizingUniformWrapPanel_ComputeColumns_RespectsMinMaxAndGap()
    {
        // (1000 + 12) / (220 + 12) = 1012 / 232 = 4.36 -> 4 columns
        Assert.Equal(4, VirtualizingUniformWrapPanel.ComputeColumns(1000, minItemWidth: 220, columnGap: 12, minColumns: 1, maxColumns: null));

        // Clamps to MinColumns when viewport is narrow
        Assert.Equal(2, VirtualizingUniformWrapPanel.ComputeColumns(300, minItemWidth: 220, columnGap: 12, minColumns: 2, maxColumns: 6));

        // Clamps to MaxColumns on 4K display
        Assert.Equal(6, VirtualizingUniformWrapPanel.ComputeColumns(3840, minItemWidth: 220, columnGap: 12, minColumns: 1, maxColumns: 6));

        // Uniform item width fills entire available width cleanly
        double itemWidth = VirtualizingUniformWrapPanel.ComputeItemWidth(1000, columns: 4, columnGap: 12);
        Assert.Equal(241.0, itemWidth, precision: 3);
    }

    [Fact]
    public void VirtualizingUniformWrapPanel_VirtualizesLargeDatasetAndAdaptsOnResize()
    {
        using var host = new ArcTestHost(width: 960, height: 480);
        var controller = new VirtualizingUniformWrapPanelController();
        var observedColumns = new List<int>();

        host.Mount(() => new Div
        {
            Class = "w-full h-full",
            Children =
            [
                new VirtualizingUniformWrapPanel
                {
                    ItemCount = 2000,
                    MinItemWidth = 220,
                    ItemHeight = 80,
                    ColumnGap = 12,
                    RowGap = 12,
                    MinColumns = 1,
                    MaxColumns = 8,
                    Overscan = 1,
                    RecycleElements = true,
                    Controller = controller,
                    ColumnsChanged = cols => observedColumns.Add(cols),
                    ItemBuilder = i => new Div
                    {
                        Class = "h-full w-full rounded-control border border-border bg-surface p-2",
                        Children = [new UIText($"TAG-{i:D4}")],
                    },
                },
            ],
        });

        var panelEl = host.FindBySlot("arc-virtualizing-wrap-panel");
        Assert.NotNull(panelEl);

        // At 960px width: floor((960 + 12) / (220 + 12)) = 4 columns
        Assert.Equal(4, controller.CurrentColumns);
        Assert.Equal("4", panelEl!.GetAttribute("data-columns"));
        Assert.Equal("2000", panelEl.GetAttribute("data-item-count"));

        // Must virtualize: far fewer than 2000 realized cells
        var initialCells = host.FindAllBySlot("arc-virtualizing-wrap-item");
        Assert.True(initialCells.Count > 0 && initialCells.Count < 60, $"Expected virtualized subset, got {initialCells.Count}");

        // Resize to narrow touchscreen / sidebar open (500px): floor((500 + 12) / 232) = 2 columns
        host.Layout(500, 480);
        Assert.Equal(2, controller.CurrentColumns);
        Assert.Contains(2, observedColumns);

        // Resize to wide 4K-like display (2000px): floor((2000 + 12) / 232) = 8 columns (clamped by MaxColumns)
        host.Layout(2000, 480);
        Assert.Equal(8, controller.CurrentColumns);
        Assert.Contains(8, observedColumns);
    }

    [Fact]
    public void VirtualizingUniformWrapPanel_RecyclesSlotsAndScrollsToIndex()
    {
        using var host = new ArcTestHost(width: 960, height: 400);
        var scroller = new ScrollController();
        var controller = new VirtualizingUniformWrapPanelController();
        int reboundCalls = 0;

        host.Mount(() => new Div
        {
            Class = "w-full h-full",
            Children =
            [
                new VirtualizingUniformWrapPanel
                {
                    ItemCount = 1000,
                    MinItemWidth = 220,
                    ItemHeight = 80,
                    ColumnGap = 12,
                    RowGap = 12,
                    Overscan = 1,
                    RecycleElements = true,
                    ScrollController = scroller,
                    Controller = controller,
                    RecycledItemBuilder = (i, isRebound) =>
                    {
                        if (isRebound) reboundCalls++;
                        return new Div
                        {
                            Class = "h-full w-full",
                            Children = [new UIText($"Param {i}")],
                        };
                    },
                },
            ],
        });

        int initialSlots = controller.TotalSlotCount;
        Assert.True(initialSlots > 0 && initialSlots < 60);

        // Jump far down the grid -> slots should recycle rather than growing proportionally to 1000 items
        scroller.JumpTo(0, 4000);
        host.Frame();

        Assert.True(controller.RecycleCount > 0, "Expected recycling pool to reuse slots on scroll.");
        Assert.True(reboundCalls > 0, "Expected RecycledItemBuilder to receive isRebound=true.");
        Assert.True(controller.TotalSlotCount <= initialSlots + 16, $"Slot pool grew unexpectedly: {controller.TotalSlotCount} vs {initialSlots}");

        // ScrollToIndex should bring target index into realized range
        _ = controller.ScrollToIndex(500, ScrollAlignment.Start, ScrollAnimation.Instant);
        host.Frame();

        var realizedIndices = host.FindAllBySlot("arc-virtualizing-wrap-item")
            .Select(e => int.Parse(e.GetAttribute("data-index")!, System.Globalization.CultureInfo.InvariantCulture))
            .ToList();
        Assert.Contains(500, realizedIndices);
    }

    [Fact]
    public void LazyValueField_IdleFastPathMountsZeroInputsAndRespectsReadOnly()
    {
        using var host = new ArcTestHost(width: 960, height: 600);
        int editStarted = 0;

        host.Mount(() => new Div
        {
            Class = "flex flex-col gap-1",
            Children =
            [
                .. Enumerable.Range(0, 60).Select(i => new LazyValueField
                {
                    DefaultValue = (i * 1.5).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture),
                    Unit = "bar",
                    IsReadOnly = i == 0,
                    EditKind = LazyValueFieldEditKind.Numeric,
                    EditStarted = _ => editStarted++,
                }),
            ],
        });

        // Zero <input> elements mounted while all 60 fields are idle
        Assert.Empty(host.FindAll(e => string.Equals(e.Tag, "input", StringComparison.OrdinalIgnoreCase)));
        var fields = host.FindAllBySlot("arc-lazy-value-field");
        Assert.Equal(60, fields.Count);

        // Clicking read-only field does NOT mount an editor
        host.Click(fields[0]);
        Assert.Equal(0, editStarted);
        Assert.Empty(host.FindAll(e => string.Equals(e.Tag, "input", StringComparison.OrdinalIgnoreCase)));

        // Clicking writable field lazily mounts exactly 1 editor input
        host.Click(fields[1]);
        Assert.Equal(1, editStarted);
        var inputs = host.FindAll(e => string.Equals(e.Tag, "input", StringComparison.OrdinalIgnoreCase));
        Assert.Single(inputs);
    }

    [Fact]
    public void LazyValueField_LifecycleValidationDirtyStateAndProgrammaticControl()
    {
        using var host = new ArcTestHost(width: 640, height: 400);
        var controller = new LazyValueFieldController();
        string polledValue = "42.5";
        string? startedVal = null;
        string? committedVal = null;
        string? canceledVal = null;
        var polledState = new State<string>("42.5");

        host.Mount(() => new Div
        {
            Class = "p-4 w-64",
            Children =
            [
                new LazyValueField
                {
                    Value = polledState.Value,
                    ValueChanged = v =>
                    {
                        polledValue = v;
                        polledState.Value = v;
                    },
                    EditKind = LazyValueFieldEditKind.Numeric,
                    Min = 0,
                    Max = 100,
                    Unit = "°C",
                    Label = "Boiler Temp",
                    CommitOnBlur = false,
                    Controller = controller,
                    EditStarted = v => startedVal = v,
                    Committed = v => committedVal = v,
                    Canceled = v => canceledVal = v,
                },
            ],
        });

        // Begin edit programmatically
        Assert.True(controller.BeginEdit());
        host.Frame();
        Assert.True(controller.IsEditing);
        Assert.Equal("42.5", startedVal);
        Assert.NotNull(controller.InputElement);

        // High-frequency PLC poll updates Value while editing: must NOT clobber draft
        controller.SetDraft("150");
        host.Frame();
        polledState.Value = "43.1";
        host.Frame();
        Assert.Equal("150", controller.Draft);
        Assert.True(controller.IsDirty);
        Assert.True(controller.IsInvalid);

        // Commit blocked while out of range [0, 100]
        Assert.False(controller.Commit());
        host.Frame();
        Assert.True(controller.IsEditing);
        Assert.Null(committedVal);

        // Set valid value and commit
        controller.SetDraft("75.2");
        host.Frame();
        Assert.False(controller.IsInvalid);
        Assert.True(controller.Commit());
        host.Frame();

        Assert.False(controller.IsEditing);
        Assert.Equal("75.2", committedVal);
        Assert.Equal("75.2", polledValue);
        Assert.Empty(host.FindAll(e => string.Equals(e.Tag, "input", StringComparison.OrdinalIgnoreCase)));

        // Re-open and cancel
        Assert.True(controller.BeginEdit());
        host.Frame();
        controller.SetDraft("99");
        host.Frame();
        controller.Cancel();
        host.Frame();

        Assert.False(controller.IsEditing);
        Assert.Equal("75.2", canceledVal);
        Assert.Equal("75.2", polledValue);
    }

    [Fact]
    public void OnScreenKeyboardHost_TouchOnlyActivation_IgnoresMouseAndOpensOnTouch()
    {
        using var host = new ArcTestHost(width: 960, height: 640);
        var oskController = new OnScreenKeyboardHostController();

        host.Mount(() => new OnScreenKeyboardHost
        {
            ActivationMode = OnScreenKeyboardActivationMode.TouchOnly,
            Controller = oskController,
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-4 p-4 w-72",
                    Children =
                    [
                        new Input
                        {
                            Id = "touch-field",
                            Placeholder = "Setpoint",
                            Rest = OnScreenKeyboardInput.Attributes(
                                preset: OnScreenKeyboardPreset.Numeric,
                                min: 0,
                                max: 100,
                                unit: "°C",
                                label: "Boiler Setpoint"),
                        },
                        new Input
                        {
                            Id = "opted-out-field",
                            Placeholder = "Barcode",
                            Rest = OnScreenKeyboardInput.Disabled(),
                        },
                    ],
                },
            ],
        });

        var inputEl = host.FindById("touch-field")!;
        var optedOutEl = host.FindById("opted-out-field")!;

        // Mouse click focuses the input but must NOT open the touch-only keyboard
        host.Click(inputEl);
        Assert.Same(inputEl, host.Focused);
        Assert.False(oskController.IsOpen);
        Assert.Null(host.FindBySlot("arc-osk-host-overlay"));

        // Clear focus, then tap with PointerType.Touch -> must open Numeric keyboard
        inputEl.Blur();
        host.Frame();
        TapTouch(host, inputEl);

        Assert.Same(inputEl, host.Focused);
        Assert.True(oskController.IsOpen);
        Assert.Equal(OnScreenKeyboardPreset.Numeric, oskController.ActivePreset);
        Assert.NotNull(host.FindBySlot("arc-osk-host-overlay"));
        Assert.NotNull(host.FindBySlot("arc-osk-range"));

        // Tapping an opted-out field must close/not open the keyboard
        TapTouch(host, optedOutEl);
        Assert.False(oskController.IsOpen);
    }

    [Fact]
    public void OnScreenKeyboardHost_DispatchesKeysWithoutStealingFocusAndValidatesRange()
    {
        using var host = new ArcTestHost(width: 960, height: 640);
        var oskController = new OnScreenKeyboardHostController();
        int blurCount = 0;
        var textState = new State<string>("");

        host.Mount(() => new OnScreenKeyboardHost
        {
            ActivationMode = OnScreenKeyboardActivationMode.TouchOnly,
            Controller = oskController,
            Children =
            [
                new Div
                {
                    Class = "p-4 w-72",
                    Children =
                    [
                        OnScreenKeyboardInput.Attach(
                            new AwAUI.UI.Input
                            {
                                Id = "num-input",
                                Value = textState.Value,
                                OnInput = e => textState.Value = e.Value,
                                OnBlur = _ => blurCount++,
                            },
                            preset: OnScreenKeyboardPreset.Numeric,
                            min: 0,
                            max: 100,
                            unit: "bar",
                            label: "Pressure"),
                    ],
                },
            ],
        });

        var inputEl = Assert.IsType<InputElement>(host.FindById("num-input"));
        TapTouch(host, inputEl);
        Assert.True(oskController.IsOpen);
        Assert.Same(inputEl, host.Focused);

        // Press keys "1", "5", "0" on the docked OnScreenKeyboard
        TapKeyByLabel(host, "1");
        TapKeyByLabel(host, "5");
        TapKeyByLabel(host, "0");

        // Focus must never have been stolen, and blur must never have fired
        Assert.Same(inputEl, host.Focused);
        Assert.Equal(0, blurCount);
        Assert.Equal("150", inputEl.Value);

        // Out-of-range (150 > 100) must surface validation feedback
        Assert.True(oskController.IsValueInvalid);
        Assert.Contains("100", oskController.ValidationMessage ?? "", StringComparison.Ordinal);
        Assert.NotNull(host.FindBySlot("arc-osk-validation"));

        // Press Backspace -> "15" is back in range [0, 100]
        TapKeyByKind(host, "backspace");
        Assert.Same(inputEl, host.Focused);
        Assert.Equal(0, blurCount);
        Assert.Equal("15", inputEl.Value);
        Assert.False(oskController.IsValueInvalid);
        Assert.Null(host.FindBySlot("arc-osk-validation"));
    }

    [Fact]
    public void OnScreenKeyboardHost_AvoidsCoveredInputNearBottomViewport()
    {
        using var host = new ArcTestHost(width: 800, height: 560);
        var oskController = new OnScreenKeyboardHostController();

        host.Mount(() => new OnScreenKeyboardHost
        {
            ActivationMode = OnScreenKeyboardActivationMode.TouchOnly,
            AvoidanceMode = OnScreenKeyboardAvoidanceMode.Auto,
            Controller = oskController,
            Children =
            [
                new Div
                {
                    Style = "position: relative; width: 100%; height: 560px;",
                    Children =
                    [
                        new Div
                        {
                            Style = "position: absolute; left: 24px; top: 470px; width: 240px;",
                            Children =
                            [
                                new Input
                                {
                                    Id = "bottom-input",
                                    Placeholder = "Bottom Parameter",
                                    Rest = OnScreenKeyboardInput.Attributes(preset: OnScreenKeyboardPreset.Numeric),
                                },
                            ],
                        },
                    ],
                },
            ],
        });

        var inputEl = host.FindById("bottom-input")!;
        Assert.Equal(0.0, oskController.AvoidanceOffset);

        TapTouch(host, inputEl);
        host.Frame();

        Assert.True(oskController.IsOpen);
        Assert.True(oskController.AvoidanceOffset > 0.0,
            $"Expected positive viewport avoidance shift for covered bottom input, got {oskController.AvoidanceOffset}");

        oskController.Hide();
        host.Frame();
        Assert.False(oskController.IsOpen);
        Assert.Equal(0.0, oskController.AvoidanceOffset);
    }

    [Fact]
    public void IndustrialHmiIntegration_VirtualizingGrid_LazyValueField_And_OnScreenKeyboardHost()
    {
        using var host = new ArcTestHost(width: 960, height: 600);
        var gridController = new VirtualizingUniformWrapPanelController();
        var oskController = new OnScreenKeyboardHostController();
        var fieldControllers = new Dictionary<int, LazyValueFieldController>();
        var values = Enumerable.Range(0, 500).Select(i => (i % 100).ToString(System.Globalization.CultureInfo.InvariantCulture)).ToArray();

        host.Mount(() => new OnScreenKeyboardHost
        {
            ActivationMode = OnScreenKeyboardActivationMode.TouchOnly,
            Controller = oskController,
            Children =
            [
                new VirtualizingUniformWrapPanel
                {
                    ItemCount = values.Length,
                    MinItemWidth = 200,
                    ItemHeight = 76,
                    Gap = 8,
                    RecycleElements = true,
                    Controller = gridController,
                    ItemBuilder = i =>
                    {
                        if (!fieldControllers.TryGetValue(i, out var fc))
                        {
                            fc = new LazyValueFieldController();
                            fieldControllers[i] = fc;
                        }
                        int idx = i;
                        return new Div
                        {
                            Class = "flex h-full flex-col justify-between rounded-panel border border-border bg-surface p-2",
                            Children =
                            [
                                new UIText($"TAG-{idx:D3}"),
                                new LazyValueField
                                {
                                    DefaultValue = values[idx],
                                    EditKind = LazyValueFieldEditKind.Numeric,
                                    Min = 0,
                                    Max = 200,
                                    Unit = "RPM",
                                    Label = $"TAG-{idx:D3}",
                                    CommitOnBlur = false,
                                    Controller = fc,
                                    Committed = v => values[idx] = v,
                                },
                            ],
                        };
                    },
                },
            ],
        });

        // 500 PLC tags virtualized -> zero editors mounted while idle
        Assert.Empty(host.FindAll(e => string.Equals(e.Tag, "input", StringComparison.OrdinalIgnoreCase)));
        Assert.True(gridController.CurrentColumns >= 4);

        // Tap first writable cell with Touch -> lazily mounts editor AND auto-opens Numeric touch keyboard!
        var firstField = host.FindAllBySlot("arc-lazy-value-field")[0];
        TapTouch(host, firstField);
        Assert.True(fieldControllers[0].IsEditing);
        Assert.NotNull(fieldControllers[0].InputElement);
        Assert.True(oskController.IsOpen);
        Assert.Equal(OnScreenKeyboardPreset.Numeric, oskController.ActivePreset);

        TapKeyByLabel(host, "8");
        TapKeyByLabel(host, "8");
        TapKeyByKind(host, "enter");

        Assert.False(fieldControllers[0].IsEditing);
        Assert.Equal("88", values[0]);
    }

    private static void TapTouch(ArcTestHost host, Element element)
    {
        var center = element.GetBoundingClientRect().Center;
        var now = host.Clock.Now + TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Down, PointerType.Touch, 10, center, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, now));
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Up, PointerType.Touch, 10, center, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, now + TimeSpan.FromMilliseconds(16)));
        host.Frame();
    }

    private static void TapKeyByLabel(ArcTestHost host, string label)
    {
        var keys = host.FindAllBySlot("arc-osk-key");
        var match = keys.First(k => string.Equals(k.TextContent, label, StringComparison.Ordinal));
        TapTouch(host, match);
    }

    private static void TapKeyByKind(ArcTestHost host, string kind)
    {
        var keys = host.FindAllBySlot("arc-osk-key");
        var match = keys.First(k => string.Equals(k.GetAttribute("data-kind"), kind, StringComparison.OrdinalIgnoreCase));
        TapTouch(host, match);
    }
}
