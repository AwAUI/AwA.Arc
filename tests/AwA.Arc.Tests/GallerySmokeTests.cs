using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Shell;
using AwAUI;

namespace AwA.Arc.Tests;

/// <summary>
/// Headless end-to-end smoke tests verifying the ArcGallery-replicated layout:
/// Home view, /components Atlas, 280px Sidebar + Component Page + Right TOC, Appearance popover,
/// and mounting every single registered component & docs page without runtime errors.
/// </summary>
[Collection("ArcTheme")]
public sealed class GallerySmokeTests
{
    static GallerySmokeTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void GalleryShell_RendersHome_ComponentsAtlas_And_ExplorerWithSidebarAndToc()
    {
        using var host = new ArcTestHost(width: 1380f, height: 880f);
        host.Mount(new GalleryShell());

        // 1. Starts on Home view (full-width aurora hero, no sidebar)
        Assert.Contains("Browse components", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Assert.Contains("Every example is live", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        using var homeBmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(homeBmp, Color.White) > 5000);

        // 2. Navigate to /components Atlas via TopBar
        var componentsNav = host.FindAll(e => e.Tag == "button" && e.TextContent == "Components").First();
        host.Click(componentsNav);
        Assert.Contains("Filter components", host.Root.RootElement.TextContent + host.FindAll(e => e.Tag == "input").FirstOrDefault()?.GetAttribute("placeholder"), StringComparison.Ordinal);
        Assert.Contains("Buttons", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        // 3. Click a visible top-row component tile ("Button") -> opens 280px Sidebar + PageView + Right TOC
        var buttonTile = host.FindAll(e => e.Tag == "button" && e.TextContent == "Button").First();
        host.Click(buttonTile);
        Assert.Contains("On this page", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Assert.Contains("Implemented", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Assert.Contains("dotnet add package AwA.Arc", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Assert.Contains("API reference", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        using var pageBmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(pageBmp, Color.White) > 5000);
    }

    [Fact]
    public void GalleryCatalog_AllRegisteredPages_HaveSpecsAndMountCleanly()
    {
        var allEntries = GalleryCatalog.Docs.Concat(GalleryCatalog.AllComponents).ToList();
        Assert.True(allEntries.Count >= 80);

        using var host = new ArcTestHost(width: 1280f, height: 840f);
        var toasts = new ToastStore();

        foreach (var entry in allEntries)
        {
            var spec = ComponentDemoRegistry.Get(entry);
            Assert.True(spec.Examples.Count > 0, $"Missing preview examples for {entry.Slug}");
            host.Mount(new GalleryPageView { Key = entry.Slug, Entry = entry, Toasts = toasts });
            Assert.Contains(entry.Title, host.Root.RootElement.TextContent, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void GalleryToc_ExternalUiArcLink_IsClickableAndInvokesCallbackWithUrl()
    {
        using var host = new ArcTestHost(width: 1380f, height: 880f);
        string? openedUrl = null;

        host.Mount(new GalleryToc
        {
            Sections = ["Default", "Vertical", "API reference"],
            ActiveIndex = 0,
            UiArcSlug = "resizable-panels",
            OnOpenExternal = url => openedUrl = url,
        });

        var externalLink = host.FindBySlot("toc-external-link");
        Assert.NotNull(externalLink);
        Assert.Equal("button", externalLink.Tag);
        Assert.Contains("uiarc.dev/components/resizable-panels", externalLink.TextContent, StringComparison.Ordinal);

        host.Click(externalLink);
        Assert.Equal("https://uiarc.dev/components/resizable-panels", openedUrl);
    }
}
