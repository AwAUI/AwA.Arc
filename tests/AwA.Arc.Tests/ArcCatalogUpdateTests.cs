using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Shell;
using AwA.Arc.Special;
using AwAUI.UI;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class ArcCatalogUpdateTests
{
    static ArcCatalogUpdateTests() => new ArcGalleryApp().Initialize();

    [Theory]
    [InlineData("kbd", "arc-kbd-cap")]
    [InlineData("form-field", "arc-form-field-control")]
    [InlineData("quantity-morph", "arc-quantity-add")]
    [InlineData("shatter-button", "arc-shatter-button")]
    [InlineData("card-mirror-form", "arc-card-mirror-test-card")]
    [InlineData("observability-trace", "arc-observability-trace")]
    [InlineData("notification-preferences", "arc-notif-matrix")]
    public void GalleryRouteRendersInteractiveExample(string slug, string slot)
    {
        Assert.NotNull(GalleryCatalog.FindBySlug(slug));
        using var host = new ArcTestHost(width: 1440, height: 1000);
        host.Mount(new GalleryShell { InitialPage = slug });
        host.AdvanceClock(500);
        if (Environment.GetEnvironmentVariable("ARC_REVIEW_DIR") is { Length: > 0 } path)
            host.SavePng(Path.Combine(path, slug + ".png"));
        Assert.NotNull(host.FindBySlot(slot));
        if (slug == "observability-trace")
        {
            var descriptions = host.FindAll(e => e is DrawingSurfaceElement && e.GetAttribute("role") == "img")
                .Select(e => e.GetAttribute("aria-label"));
            Assert.Contains(descriptions, text => text is not null && text.Contains("payments.charge") && text.Contains("503"));
        }
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void QuantityStopsAtLimitAndRemovesLastItem()
    {
        List<int> changes = [];
        List<QuantityRefuseReason> refusals = [];
        using var host = new ArcTestHost();
        host.Mount(new QuantityMorph { Max = 2, ValueChanged = changes.Add, OnRefuse = refusals.Add });
        void Press(string button)
        {
            host.Click(host.FindBySlot("arc-quantity-" + button)!);
            host.AdvanceClock(600);
        }
        Press("add");
        Press("plus");
        Press("plus");
        Assert.Equal(QuantityRefuseReason.Max, Assert.Single(refusals));
        Press("minus");
        Press("minus");
        Assert.Equal(new[] { 1, 2, 1, 0 }, changes);
        Assert.NotNull(host.FindBySlot("arc-quantity-add"));
    }

    [Fact]
    public void ShatterRequiresConfirmationAndCanBeRestored()
    {
        var deleted = new State<bool>(false);
        using var host = new ArcTestHost();
        host.Mount(() => new Shatter
        {
            Shattered = deleted.Value,
            OnShatteredChange = value => deleted.Value = value,
            Child = new ShatterButton(),
        });
        host.Click(host.FindBySlot("arc-shatter-button")!);
        Assert.False(deleted.Peek());
        Assert.Equal("true", host.FindBySlot("arc-shatter-button")!.GetAttribute("data-armed"));
        host.Click(host.FindBySlot("arc-shatter-button")!);
        host.AdvanceClock(1600);
        Assert.True(deleted.Peek());
        deleted.Value = false;
        host.Frame();
        host.AdvanceClock(1600);
        Assert.Null(host.FindBySlot("arc-shatter-shards"));
        Assert.Equal("false", host.FindBySlot("arc-shatter-button")!.GetAttribute("data-armed"));
    }

    [Fact]
    public void FieldLinksTheInputToTheErrorAndCounter()
    {
        using var host = new ArcTestHost();
        host.Mount(new FormField
        {
            Id = "workspace", Label = "Workspace", Required = true,
            MaxLength = 12, Error = "Unavailable", Child = new AwAUI.UI.Input(),
        });
        var input = host.FindById("workspace")!;
        Assert.Equal("true", input.GetAttribute("aria-invalid"));
        Assert.Equal("true", input.GetAttribute("aria-required"));
        Assert.Equal("workspace-message workspace-count", input.GetAttribute("aria-describedby"));
        host.Click(host.FindBySlot("arc-form-field-label")!);
        Assert.Same(input, host.Focused);
    }

    [Theory]
    [InlineData("4242424242424242", CardBrand.Visa, "4242 4242 4242 4242")]
    [InlineData("5555555555554444", CardBrand.Mastercard, "5555 5555 5555 4444")]
    [InlineData("378282246310005", CardBrand.Amex, "3782 822463 10005")]
    public void TestCardsUseNetworkSpecificGrouping(string digits, CardBrand brand, string formatted)
    {
        Assert.Equal(brand, CardMirrorForm.DetectBrand(digits));
        Assert.Equal(formatted, CardMirrorForm.FormatCardNumber(digits, brand));
    }
}
