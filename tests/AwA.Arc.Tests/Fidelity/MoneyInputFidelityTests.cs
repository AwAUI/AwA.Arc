using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

[Collection("ArcTheme")]
public sealed class MoneyInputFidelityTests
{
    [Fact]
    public void Tokens_Catalog_And_MultiPrecisionCurrencies_MatchOfficialSpecification()
    {
        // 1:1 TKCode.Arc MoneyInputToken geometry constants
        Assert.Equal(76.0, MoneyInputTokens.ShellHeight);
        Assert.Equal(18.0, MoneyInputTokens.ShellPaddingLeft);
        Assert.Equal(8.0, MoneyInputTokens.ShellPaddingRight);
        Assert.Equal(43.2, MoneyInputTokens.AmountLineHeight, precision: 6);
        Assert.Equal(36.0, MoneyInputTokens.CurrencyButtonHeight);
        Assert.Equal(256.0, MoneyInputTokens.MenuWidth);
        Assert.Equal(288.0, MoneyInputTokens.MenuListMaxHeight);
        Assert.Equal(36.0, MoneyInputTokens.OptionMinHeight);
        Assert.Equal(14.0, MoneyInputTokens.OptionRadius);
        Assert.Equal(22.0, MoneyInputTokens.OptionSymbolWidth);
        Assert.Equal(30.0, MoneyInputTokens.ChipHeight);
        Assert.Equal(0.45, MoneyInputTokens.ChipMutedOpacity);
        Assert.Equal(1400, MoneyInputTokens.FlashDurationMs);

        // Light & Dark OKLCH palettes resolve distinct tones
        var light = MoneyInputTokens.ResolvePalette(
            ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Light }));
        var dark = MoneyInputTokens.ResolvePalette(
            ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Dark }));
        Assert.False(light.IsDark);
        Assert.True(dark.IsDark);
        Assert.NotEqual(light.Foreground, dark.Foreground);
        Assert.NotEqual(light.GhostDigitColor, dark.GhostDigitColor);
        Assert.NotEqual(light.HighlightFill, dark.HighlightFill);

        // Multi-precision ISO 4217 catalog: 0-decimal, 2-decimal, 3-decimal
        Assert.Equal(0, MoneyCurrencies.Lookup("JPY").Digits);
        Assert.Equal(0, MoneyCurrencies.Lookup("KRW").Digits);
        Assert.Equal(0, MoneyCurrencies.Lookup("VND").Digits);
        Assert.Equal(2, MoneyCurrencies.Lookup("USD").Digits);
        Assert.Equal(2, MoneyCurrencies.Lookup("EUR").Digits);
        Assert.Equal(2, MoneyCurrencies.Lookup("GBP").Digits);
        Assert.Equal(2, MoneyCurrencies.Lookup("CNY").Digits);
        Assert.Equal(3, MoneyCurrencies.Lookup("KWD").Digits);
        Assert.Equal(3, MoneyCurrencies.Lookup("BHD").Digits);
        Assert.True(MoneyCurrencies.AllCodes.Count >= 40);

        // Minor-unit conversions across 0/2/3 decimals
        Assert.Equal(1250L, MoneyCurrencies.ToMinorUnits(12.50m, "USD"));
        Assert.Equal(1250L, MoneyCurrencies.ToMinorUnits(1250m, "JPY"));
        Assert.Equal(12345L, MoneyCurrencies.ToMinorUnits(12.345m, "KWD"));
        Assert.Equal(12.345m, MoneyCurrencies.FromMinorUnits(12345L, "KWD"));

        // CLDR currency spacing & culture suffix placement
        var chf = MoneyCurrencies.Resolve("CHF", CultureInfo.GetCultureInfo("en-US"));
        Assert.Equal("CHF\u00A012.50", chf.Format(12.5m));
        Assert.False(chf.IsSuffix);

        var eurDe = MoneyCurrencies.Resolve("EUR", CultureInfo.GetCultureInfo("de-DE"));
        Assert.True(eurDe.IsSuffix);
        Assert.EndsWith("€", eurDe.Format(1234.50m), StringComparison.Ordinal);
    }

    [Fact]
    public void Draft_LiveGrouping_CaretPreservation_And_PasteParsing()
    {
        // Live grouping & caret preservation
        var s1 = MoneyInputDraft.Sanitize("123456.7", caret: 5, group: ',', dec: '.', digits: 2);
        Assert.NotNull(s1);
        Assert.Equal("123456.7", s1!.Value.Draft);
        Assert.Equal(5, s1.Value.Before);
        string display = MoneyInputDraft.Display(s1.Value.Draft, ',', '.');
        Assert.Equal("123,456.7", display);
        Assert.Equal(6, MoneyInputDraft.PositionAfter(display, s1.Value.Before, '.'));

        // Refuses too many fraction digits & too many integer digits
        Assert.Null(MoneyInputDraft.Sanitize("12.345", caret: 6, group: ',', dec: '.', digits: 2));
        Assert.NotNull(MoneyInputDraft.Sanitize("12.345", caret: 6, group: ',', dec: '.', digits: 3));
        Assert.Null(MoneyInputDraft.Sanitize("1234567890123", caret: 13, group: ',', dec: '.', digits: 2));

        // Settle & Convert across minor digits
        Assert.Equal("12.50", MoneyInputDraft.Settle("12.5", 2));
        Assert.Equal("12.500", MoneyInputDraft.Settle("12.5", 3));
        Assert.Equal("12", MoneyInputDraft.Convert("12.56", 0));
        Assert.Equal("12.56", MoneyInputDraft.Convert("12.567", 2));

        // Ghost parts & tail
        var parts = new List<MoneyInputPart>();
        MoneyInputDraft.Parts("12.5", 2, ',', '.', parts);
        Assert.Equal(5, parts.Count); // '1', '2', '.', '5', ghost '0'
        Assert.False(parts[0].Ghost);
        Assert.True(parts[^1].Ghost);
        Assert.Equal("0", MoneyInputDraft.GhostTail("12.5", 2, '.'));
        Assert.Equal(".00", MoneyInputDraft.GhostTail("12", 2, '.'));

        // Paste parsing across US, European, and 3-decimal formats
        Assert.Equal("1234.56", MoneyInputDraft.ParsePaste("$1,234.56", 2));
        Assert.Equal("1234.56", MoneyInputDraft.ParsePaste("1.234,56 €", 2));
        Assert.Equal("1234.5", MoneyInputDraft.ParsePaste("1234.5", 2));
        Assert.Equal("12.345", MoneyInputDraft.ParsePaste("12.345 KWD", 3));
        Assert.Null(MoneyInputDraft.ParsePaste("abc", 2));
    }

    [Fact]
    public void InteractiveSearchableCurrencyMenu_LazySubtree_KeyboardNav_And_Conversion()
    {
        using var host = new ArcTestHost(width: 640f, height: 420f);
        MoneyInput? control = null;
        MoneyInputCurrencyChange? lastCurrChange = null;
        MoneyInputValueChange? lastValChange = null;

        host.Mount(new MoneyInput
        {
            Label = "Amount",
            DefaultValue = 42.75m,
            DefaultCurrency = "USD",
            Currencies = ["USD", "EUR", "GBP", "JPY", "KWD", "BHD"],
            OnCurrencyChanged = c => lastCurrChange = c,
            OnValueChanged = v => lastValChange = v,
            OnReady = m => control = m,
        });

        Assert.NotNull(control);

        // Lazy on-demand menu: when closed, ZERO options are mounted!
        Assert.False(control!.IsCurrencyMenuOpen);
        Assert.Equal(0, control.SubtreeStats.MountedOptions);
        Assert.Empty(host.FindAllBySlot("arc-money-currency-option"));

        // Open currency menu via trigger click
        var trigger = host.FindBySlot("arc-money-currency-trigger");
        Assert.NotNull(trigger);
        host.Click(trigger!);
        Assert.True(control.IsCurrencyMenuOpen);
        Assert.Equal(6, control.SubtreeStats.MountedOptions);

        // Filter via searchable input
        var search = host.FindBySlot("arc-money-currency-search");
        Assert.NotNull(search);
        host.Click(search!);
        host.TypeText("dinar");
        var filteredOptions = host.FindAllBySlot("arc-money-currency-option");
        Assert.Equal(2, filteredOptions.Count); // KWD + BHD

        // Select KWD (3 decimals)
        var kwdOpt = filteredOptions.First(e => e.GetAttribute("data-currency-code") == "KWD");
        host.Click(kwdOpt);
        Assert.False(control.IsCurrencyMenuOpen);
        Assert.Equal(0, control.SubtreeStats.MountedOptions);
        Assert.NotNull(lastCurrChange);
        Assert.Equal("USD", lastCurrChange!.OldCurrency);
        Assert.Equal("KWD", lastCurrChange.NewCurrency);
        Assert.Equal(MoneyInputCurrencyChangeSource.Menu, lastCurrChange.ChangeSource);
        Assert.Equal("3", host.FindBySlot("arc-money-input")?.GetAttribute("data-digits"));

        // Re-open and test keyboard navigation -> select JPY (0 decimals, converts 42.75 -> 42)
        control.OpenCurrencyMenu();
        host.Frame();
        var list = host.FindBySlot("arc-money-currency-list");
        Assert.NotNull(list);
        host.KeyDown(list!, PhysicalKey.Home, "Home");
        host.KeyDown(list!, PhysicalKey.ArrowDown, "ArrowDown"); // EUR
        host.KeyDown(list!, PhysicalKey.ArrowDown, "ArrowDown"); // GBP
        host.KeyDown(list!, PhysicalKey.ArrowDown, "ArrowDown"); // JPY
        host.KeyDown(list!, PhysicalKey.Enter, "Enter");

        Assert.False(control.IsCurrencyMenuOpen);
        Assert.Equal("JPY", lastCurrChange.NewCurrency);
        Assert.NotNull(lastValChange);
        Assert.Equal(42m, lastValChange!.NewValue);
        Assert.Equal(MoneyInputChangeSource.Currency, lastValChange.ChangeSource);
        Assert.Equal(42L, control.MinorUnits);
    }

    [Fact]
    public void QuickAddChips_ArrowStepping_Shift10x_And_RangeValidation()
    {
        using var host = new ArcTestHost(width: 640f, height: 360f);
        MoneyInput? control = null;
        var changes = new List<MoneyInputValueChange>();

        host.Mount(new MoneyInput
        {
            Label = "Budget",
            DefaultValue = 50m,
            DefaultCurrency = "USD",
            Minimum = 20m,
            Maximum = 120m,
            Step = 5m,
            OnValueChanged = c => changes.Add(c),
            OnReady = m => control = m,
        });

        Assert.NotNull(control);
        Assert.Equal("$20.00 to $120.00", control!.RangeText);

        var input = host.FindBySlot("arc-money-input-control")!;

        // ArrowUp (+5 -> 55)
        host.KeyDown(input, PhysicalKey.ArrowUp, "ArrowUp");
        Assert.Equal(55m, changes[^1].NewValue);
        Assert.Equal(MoneyInputChangeSource.Key, changes[^1].ChangeSource);

        // Shift+ArrowUp (+50 -> 105)
        host.KeyDown(input, PhysicalKey.ArrowUp, "ArrowUp", KeyModifiers.Shift);
        Assert.Equal(105m, changes[^1].NewValue);

        // Quick-add chip +$50 clamps at 120m and marks chips at-limit
        var chips = host.FindAllBySlot("arc-money-quick-add");
        Assert.Equal(3, chips.Count);
        host.Click(chips[1]); // +$50 -> clamped to 120m
        Assert.Equal(120m, changes[^1].NewValue);
        Assert.Equal(MoneyInputChangeSource.Chip, changes[^1].ChangeSource);
        Assert.Equal("true", host.FindAllBySlot("arc-money-quick-add")[0].GetAttribute("data-at-limit"));

        // Paste text below minimum ($15.00), focus then blur -> built-in minimum error
        host.Click(input);
        control.PasteText("$15.00", replaceWhole: true);
        host.Frame();
        Assert.Equal(15m, changes[^1].NewValue);
        Assert.Equal(MoneyInputChangeSource.Paste, changes[^1].ChangeSource);

        // Blur by focusing trigger or clearing focus
        input.Blur();
        host.Frame();
        Assert.Equal("The minimum is $20.00", control.ShownError);
    }

    [Fact]
    public void ImperativeRefusalKick_SymbolSwap_ZeroDomRebuilds_And_ZeroIdleTimers()
    {
        using var host = new ArcTestHost(width: 640f, height: 360f);
        MoneyInput? control = null;

        host.Mount(new MoneyInput
        {
            Label = "Cap",
            DefaultValue = 100m,
            DefaultCurrency = "USD",
            Maximum = 100m,
            MotionLevel = ArcMotionLevel.Full,
            OnReady = m => control = m,
        });

        Assert.NotNull(control);
        Assert.Equal(0, control!.SubtreeStats.ActiveAnimationTimers);

        // Trigger refusal kick at maximum (already at 100m)
        control.StepBy(10m);
        host.Frame();
        Assert.True(control.IsKicking);
        Assert.True(control.IsLimitFlashing);

        // Advance clock through spring kick frames (288ms) -> imperative frames increment, ZERO DOM rebuilds!
        int buildsAfterRefuse = control.SubtreeStats.DomBuilds;
        for (int i = 0; i < 18; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.True(control.SubtreeStats.ImperativeFrames > 0);
        Assert.Equal(buildsAfterRefuse, control.SubtreeStats.DomBuilds);

        // Advance past kick + 1400ms flash -> ZERO idle timers remain!
        host.AdvanceClock(1600);
        Assert.False(control.IsKicking);
        Assert.False(control.IsLimitFlashing);
        Assert.Equal(0, control.SubtreeStats.ActiveAnimationTimers);

        // Motion Off: zero timers on refusal kick
        using var offHost = new ArcTestHost(width: 640f, height: 360f);
        MoneyInput? offControl = null;
        offHost.Mount(new MoneyInput
        {
            Label = "Off",
            DefaultValue = 100m,
            Maximum = 100m,
            MotionLevel = ArcMotionLevel.Off,
            OnReady = m => offControl = m,
        });
        offControl!.StepBy(10m);
        offHost.Frame();
        Assert.False(offControl.IsKicking);
        Assert.Equal(0, offControl.SubtreeStats.ImperativeFrames);

        // Disposing host unmounts component and clears any active timers
        offHost.Dispose();
        Assert.Equal(0, offControl.SubtreeStats.ActiveAnimationTimers);
    }

    [Fact]
    public void GalleryDemo_RegistersMoneyInput_And_RendersInLightAndDarkThemes()
    {
        var entry = GalleryCatalog.AllComponents.Single(c => c.Slug == "money-input");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 3);
        Assert.NotNull(spec.Examples[0].Playground);

        var playground = spec.Examples[0].Playground!;
        var defaults = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var knob in playground.Knobs)
        {
            defaults[knob.Name] = knob.DefaultValue;
        }

        var toasts = new ToastStore();

        // Light theme render
        using (var lightHost = new ArcTestHost(width: 640f, height: 360f))
        {
            ArcThemeManager.ApplyToRoot(lightHost.Root, ArcThemeState.Default with { Appearance = ArcAppearance.Light });
            lightHost.Mount(playground.CreatePreview(defaults, toasts));
            Assert.NotEmpty(lightHost.FindAllBySlot("arc-money-input"));
            using var bmpLight = lightHost.RenderBitmap();
            Assert.True(ArcTestHost.CountNonColorPixels(bmpLight, Color.White) > 500);
        }

        // Dark theme render
        using (var darkHost = new ArcTestHost(width: 640f, height: 360f))
        {
            ArcThemeManager.ApplyToRoot(darkHost.Root, ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            darkHost.Mount(playground.CreatePreview(defaults, toasts));
            Assert.NotEmpty(darkHost.FindAllBySlot("arc-money-input"));
            using var bmpDark = darkHost.RenderBitmap();
            Assert.True(ArcTestHost.CountNonColorPixels(bmpDark, Color.Black) > 500);
        }
    }
}
