using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Docs;
using AwA.Arc.Gallery.Shell;
using Xunit;

namespace AwA.Arc.Tests;

/// <summary>The documentation language is process-wide, so tests that switch it must not run beside ones that render docs.</summary>
[CollectionDefinition("GalleryLanguage", DisableParallelization = true)]
public sealed class GalleryLanguageCollectionDefinition;

[Collection("GalleryLanguage")]
public sealed class GalleryLanguageTests
{
    [Fact]
    public void LanguageToggle_StoresTheChoiceForTheNextBundle()
    {
        var saved = new List<string>();
        string before = GalleryDocs.CurrentLanguage.Peek();
        GalleryDocs.LanguageSaver = saved.Add;
        try
        {
            using var host = new ArcTestHost(width: 1380f, height: 400f);
            GalleryDocs.CurrentLanguage.Value = GalleryDocLanguages.EnUs;
            host.Mount(new GalleryTopBar { CurrentRoute = GalleryRoute.Home });

            host.Click(host.FindAll(e => e.Tag == "button" && e.TextContent == "EN").First());
            Assert.Equal(GalleryDocLanguages.ZhCn, GalleryDocs.CurrentLanguage.Peek());
            Assert.Equal([GalleryDocLanguages.ZhCn], saved);
        }
        finally
        {
            GalleryDocs.LanguageSaver = null;
            GalleryDocs.CurrentLanguage.Value = before;
        }
    }
}
