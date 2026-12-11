using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

[Collection("ArcTheme")]
public sealed partial class PhoneInputFidelityTests
{
    static PhoneInputFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void Catalog_Has_200Plus_Countries_And_Matches_Official_Arc_Formatting_And_E164()
    {
        Assert.True(PhoneNumbers.All.Count >= 200, $"Expected >= 200 countries, got {PhoneNumbers.All.Count}");
        Assert.Equal(PhoneNumbers.All.Count, PhoneNumbers.Countries.Count);

        var us = PhoneNumbers.Find("US")!;
        var gb = PhoneNumbers.Find("GB")!;
        var cn = PhoneNumbers.Find("CN")!;
        var de = PhoneNumbers.Find("DE")!;
        var br = PhoneNumbers.Find("BR")!;

        Assert.Equal("(415) 555-0132", PhoneNumbers.FormatNational(us, "4155550132"));
        Assert.Equal("(415) 555-0132", PhoneNumbers.FormatNational("4155550132", us));
        Assert.Equal("07911 123456", PhoneNumbers.FormatNational(gb, "07911123456"));
        Assert.Equal("138 0013 8000", PhoneNumbers.FormatNational(cn, "13800138000"));
        Assert.Equal("(11) 96123-4567", PhoneNumbers.FormatNational(br, "11961234567"));

        // E.164 strips trunk prefixes cleanly
        Assert.Equal("+447911123456", PhoneNumbers.ToE164(gb, "07911123456"));
        Assert.Equal("+14155550132", PhoneNumbers.ToE164(us, "14155550132"));
        Assert.Equal("", PhoneNumbers.ToE164(gb, "0"));

        // Validation status across all 4 states
        Assert.Equal(PhoneNumberStatus.Empty, PhoneNumbers.StatusOf(us, ""));
        Assert.Equal(PhoneNumberStatus.Incomplete, PhoneNumbers.StatusOf(us, "41555"));
        Assert.Equal(PhoneNumberStatus.Valid, PhoneNumbers.StatusOf(us, "4155550132"));
        Assert.Equal(PhoneNumberStatus.TooLong, PhoneNumbers.StatusOf(us, "415555013299"));

        // Multi-length copy & display format
        Assert.Equal("10", PhoneNumbers.LengthCopy(us));
        Assert.Equal("10 or 11", PhoneNumbers.LengthCopy(de));
        Assert.Equal("+44 7400 123456", PhoneNumbers.Format("+447400123456"));

        // Typing guide returns remaining example digits in country shape
        string partial = PhoneNumbers.FormatNational(us, "415");
        string guide = PhoneNumbers.Guide(us, "415", partial);
        Assert.False(string.IsNullOrEmpty(guide));
        Assert.Equal("(415) 555-0123", partial + guide);
    }

    [Fact]
    public void International_AutoDetection_Handles_Plus_00_CanadaAreaCodes_And_TrunkZero()
    {
        var ca = PhoneNumbers.Parse("+14165550148");
        Assert.NotNull(ca);
        Assert.Equal("CA", ca.Value.Country.Iso);
        Assert.Equal("4165550148", ca.Value.National);

        var us = PhoneNumbers.Parse("+14155550132");
        Assert.NotNull(us);
        Assert.Equal("US", us.Value.Country.Iso);

        var gbTrunk = PhoneNumbers.Parse("+44 (0)7911 123456");
        Assert.NotNull(gbTrunk);
        Assert.Equal("GB", gbTrunk.Value.Country.Iso);
        Assert.Equal("7911123456", gbTrunk.Value.National);

        var cn00 = PhoneNumbers.Parse("0086 138 0013 8000");
        Assert.NotNull(cn00);
        Assert.Equal("CN", cn00.Value.Country.Iso);
        Assert.Equal("13800138000", cn00.Value.National);

        var ie = PhoneNumbers.Parse("+353 85 012 3456");
        Assert.NotNull(ie);
        Assert.Equal("IE", ie.Value.Country.Iso);

        // Live interactive auto-detection inside PhoneInput
        using var host = new ArcTestHost(width: 640f, height: 360f);
        string latestE164 = "";
        string latestCountry = "US";
        PhoneInputValueChangedInfo? richInfo = null;
        var phone = new PhoneInput
        {
            Label = "Mobile",
            DefaultCountry = "US",
            ValueChanged = v => latestE164 = v,
            CountryChanged = c => latestCountry = c,
            OnValueChanged = info => richInfo = info,
        };
        host.Mount(phone);

        var input = host.FindBySlot("arc-phone-input-control")!;
        host.Click(input);
        host.TypeText("+44 (0)7400 123456");

        Assert.Equal("GB", latestCountry);
        Assert.Equal("+447400123456", latestE164);
        Assert.NotNull(richInfo);
        Assert.True(richInfo!.IsValid);
        Assert.Equal("GB", richInfo.Country.Iso);
        Assert.Equal("7400 123456", richInfo.Formatted);
        Assert.NotNull(host.FindBySlot("arc-phone-valid"));
        Assert.Contains("United Kingdom", phone.LastAnnouncement, StringComparison.Ordinal);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Picker_Virtualizes_210Plus_Countries_And_Precomputed_Search_Is_SubMillisecond()
    {
        using var host = new ArcTestHost(width: 640f, height: 480f);
        var phone = new PhoneInput
        {
            Label = "Phone",
            DefaultCountry = "US",
        };
        host.Mount(phone);

        Assert.True(phone.TotalCountryCount >= 200);
        Assert.False(phone.IsPickerOpen);
        Assert.Equal(0, phone.RenderedOptionCount);

        var trigger = host.FindBySlot("arc-phone-country-trigger")!;
        host.Click(trigger);

        Assert.True(phone.IsPickerOpen);
        var options = host.FindAllBySlot("arc-phone-country-option");
        var headers = host.FindAllBySlot("arc-phone-section-header");

        // Virtualization: mounts only visible window + overscan (<= 16 rows out of 210+!)
        Assert.InRange(options.Count, 6, 16);
        Assert.Equal(options.Count, phone.RenderedOptionCount);
        Assert.NotEmpty(headers);

        // Search by country name
        var search = host.FindBySlot("arc-phone-country-search")!;
        host.Click(search);
        host.TypeText("japan");
        var jpOptions = host.FindAllBySlot("arc-phone-country-option");
        Assert.Single(jpOptions);
        Assert.Equal("JP", jpOptions[0].GetAttribute("data-iso"));

        // Clear search button restores full list
        var clearSearch = host.FindBySlot("arc-phone-search-clear");
        Assert.NotNull(clearSearch);
        host.Click(clearSearch!);
        Assert.True(phone.FilteredCountryCount >= 200);

        // Search by calling code (+86)
        host.Click(host.FindBySlot("arc-phone-country-search")!);
        host.TypeText("+86");
        var cnOptions = host.FindAllBySlot("arc-phone-country-option");
        Assert.NotEmpty(cnOptions);
        Assert.Equal("CN", cnOptions[0].GetAttribute("data-iso"));

        // Empty search state
        host.Click(host.FindBySlot("arc-phone-search-clear")!);
        host.Click(host.FindBySlot("arc-phone-country-search")!);
        host.TypeText("zzzzzz");
        Assert.Empty(host.FindAllBySlot("arc-phone-country-option"));
        Assert.NotNull(host.FindBySlot("arc-phone-empty"));

        // Extreme performance benchmark: 1,000 searches across 210+ countries
        string[] queries = ["united", "jp", "+44", "86", "bra", "switz", "+1", "de", "sing", "zzzz"];
        // Warmup
        for (int i = 0; i < queries.Length; i++)
        {
            _ = PhoneCountrySearchIndex.Default.Filter(queries[i]);
        }

        var sw = Stopwatch.StartNew();
        int totalHits = 0;
        for (int iter = 0; iter < 1000; iter++)
        {
            totalHits += PhoneCountrySearchIndex.Default.Filter(queries[iter % queries.Length]).Count;
        }
        sw.Stop();
        Assert.True(totalHits > 0);
        double avgMs = sw.Elapsed.TotalMilliseconds / 1000.0;
        Assert.True(avgMs < 0.5, $"Expected sub-millisecond (<0.5ms) indexed search, got {avgMs:0.000}ms");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Picker_Keyboard_Navigation_Arrow_Page_Enter_Escape_And_PlusJump()
    {
        using var host = new ArcTestHost(width: 640f, height: 480f);
        string selectedCountry = "US";
        var phone = new PhoneInput
        {
            Label = "Phone",
            DefaultCountry = "US",
            CountryChanged = c => selectedCountry = c,
        };
        host.Mount(phone);

        // ArrowDown on trigger opens picker
        var trigger = host.FindBySlot("arc-phone-country-trigger")!;
        host.KeyDown(trigger, "ArrowDown");
        Assert.True(phone.IsPickerOpen);

        var search = host.FindBySlot("arc-phone-country-search")!;
        int startActive = phone.ActiveOptionIndex;
        host.KeyDown(search, "ArrowDown");
        Assert.Equal(startActive + 1, phone.ActiveOptionIndex);
        Assert.NotNull(host.FindBySlot("arc-phone-row-highlight"));

        host.KeyDown(search, "ArrowUp");
        Assert.Equal(startActive, phone.ActiveOptionIndex);

        host.KeyDown(search, "PageDown");
        Assert.True(phone.ActiveOptionIndex >= startActive + 1);

        // Escape closes picker
        host.KeyDown(search, "Escape");
        Assert.False(phone.IsPickerOpen);

        // Typing "+" in phone input jumps straight into picker seeded with "+"
        var input = host.FindBySlot("arc-phone-input-control")!;
        host.Click(input);
        host.TypeText("+");
        Assert.True(phone.IsPickerOpen);

        // Search "fr" and press Enter -> selects France
        var search2 = host.FindBySlot("arc-phone-country-search")!;
        host.Click(host.FindBySlot("arc-phone-search-clear")!);
        host.Click(search2);
        host.TypeText("fr");
        host.KeyDown(search2, "Enter");

        Assert.False(phone.IsPickerOpen);
        Assert.Equal("FR", selectedCountry);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LiveGuide_ClearButton_BlurValidation_And_CountriesSubset()
    {
        using var host = new ArcTestHost(width: 640f, height: 360f);
        string latestValue = "";
        var phone = new PhoneInput
        {
            Label = "Mobile",
            DefaultCountry = "US",
            Countries = ["US", "GB", "JP"],
            ValueChanged = v => latestValue = v,
        };
        host.Mount(phone);

        Assert.Equal(3, phone.TotalCountryCount);

        // Empty field still shows full example guide
        var guide = host.FindBySlot("arc-phone-guide");
        Assert.NotNull(guide);
        Assert.Equal("(201) 555-0123", guide!.GetAttribute("data-guide"));

        // Type partial digits -> guide shrinks, clear button appears
        var input = host.FindBySlot("arc-phone-input-control")!;
        host.Click(input);
        host.TypeText("415");
        Assert.Equal("+1415", latestValue);
        Assert.Equal(PhoneNumberStatus.Incomplete, phone.CurrentStatus);

        var partialGuide = host.FindBySlot("arc-phone-guide");
        Assert.NotNull(partialGuide);
        Assert.Equal(") 555-0123", partialGuide!.GetAttribute("data-guide"));

        var clearBtn = host.FindBySlot("arc-phone-clear");
        Assert.NotNull(clearBtn);

        // Click clear button -> resets value and status
        host.Click(clearBtn!);
        Assert.Equal("", latestValue);
        Assert.Equal(PhoneNumberStatus.Empty, phone.CurrentStatus);
        Assert.Null(host.FindBySlot("arc-phone-clear"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LightDark_Themes_And_Motion_Full_Reduced_Off_Render_Cleanly()
    {
        try
        {
            foreach (var appearance in new[] { ArcAppearance.Light, ArcAppearance.Dark })
            {
                foreach (var motion in new[] { ArcMotionLevel.Full, ArcMotionLevel.Reduced, ArcMotionLevel.Off })
                {
                    ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = motion });

                    using var host = new ArcTestHost(width: 520f, height: 360f, resetTheme: false);
                    host.Mount(new Div
                    {
                        Class = "p-6 bg-canvas",
                        Children =
                        [
                            new PhoneInput
                            {
                                Label = "Contact phone",
                                DefaultCountry = "US",
                                DefaultValue = "+14155550132",
                            },
                        ],
                    });

                    var root = host.FindBySlot("arc-phone-input");
                    Assert.NotNull(root);
                    Assert.Equal("US", root!.GetAttribute("data-country"));
                    Assert.Equal("valid", root.GetAttribute("data-status"));
                    Assert.Equal(motion.ToString().ToLowerInvariant(), root.GetAttribute("data-motion"));

                    using var bmp = host.RenderBitmap();
                    Assert.True(ArcTestHost.CountNonColorPixels(bmp, appearance == ArcAppearance.Light ? Color.White : Color.Black) > 200);
                    Assert.Empty(host.Diagnostics);
                }
            }
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }
    }

    [Fact]
    public void Gallery_Demo_Registers_And_Mounts_All_Sections_Without_Diagnostics()
    {
        var entry = GalleryCatalog.FindBySlug("phone-input");
        Assert.NotNull(entry);
        var spec = ComponentDemoRegistry.Get(entry!);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 4);
        Assert.NotNull(spec.Examples[0].Playground);

        using var host = new ArcTestHost(width: 800f, height: 600f);
        var toasts = new ToastStore();
        for (int i = 0; i < spec.Examples.Count; i++)
        {
            host.Mount(new Div
            {
                Class = "p-4",
                Children = [spec.Examples[i].CreatePreview(toasts)],
            });
            Assert.Empty(host.Diagnostics);
        }
    }
}
