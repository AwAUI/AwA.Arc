using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Blocks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.BlocksAndMobile.Tests;

[Collection("BlocksAndMobile")]
public sealed class GlassSplitSignInTests
{
    [Theory]
    [InlineData(ArcAppearance.Light)]
    [InlineData(ArcAppearance.Dark)]
    public void WideViewport_RendersTwoColumnSplit_GlassArtworkPixels_AndVisibleTestimonial(ArcAppearance appearance)
    {
        using var host = new BlocksAndMobileHost(width: 1040f, height: 840f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });
        host.Mount(new GlassSplitSignIn());

        Assert.Empty(diagnostics);

        var shell = host.FindBySlot("arc-glass-split-shell");
        var media = host.FindBySlot("arc-glass-split-media");
        var side = host.FindBySlot("arc-glass-split-side");
        var artwork = host.FindBySlot("arc-glass-split-artwork");
        var quote = host.FindBySlot("arc-glass-split-quote");

        Assert.NotNull(shell);
        Assert.NotNull(media);
        Assert.NotNull(side);
        Assert.NotNull(artwork);
        Assert.NotNull(quote);

        var shellRect = BoundsOf(shell!);
        var mediaRect = BoundsOf(media!);
        var sideRect = BoundsOf(side!);
        var quoteRect = BoundsOf(quote!);

        Assert.True(shellRect.Height >= 718f, $"Expected split card >= 720px tall, got {shellRect.Height}");
        Assert.True(mediaRect.Width > 320f, $"Expected wide left media column, got {mediaRect.Width}");
        Assert.True(sideRect.Width > 320f, $"Expected wide right form column, got {sideRect.Width}");
        Assert.True(mediaRect.Right <= sideRect.Left + 2f, $"Expected side-by-side split (media right {mediaRect.Right} <= side left {sideRect.Left})");
        Assert.True(quoteRect.Width > 80f && quoteRect.Height > 40f, $"Expected visible testimonial at 1040px, got {quoteRect}");
        Assert.Contains("Sofia Ramirez", quote!.TextContent, StringComparison.Ordinal);

        // Render pixels and verify rich glass artwork colors in top-right + calm base tone in lower-left
        using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
        int nonBg = BlocksAndMobileHost.CountNonColorPixels(bmp, ArcThemeManager.Tokens.Background);
        Assert.True(nonBg > 40_000, $"Expected substantial rendered pixels, got {nonBg}");

        // Sample top-right of media panel (where fanned glass panes + blue-violet/coral/amber live)
        int artDistinctColors = CountColorVarianceInRegion(
            bmp,
            (int)(mediaRect.Left + mediaRect.Width * 0.55f),
            (int)(mediaRect.Top + 10f),
            (int)(mediaRect.Width * 0.42f),
            (int)(mediaRect.Height * 0.72f));
        Assert.True(artDistinctColors >= 24, $"Expected rich optical glass color gradients in top-right, got {artDistinctColors} distinct quantized colors");

        // Verify lower-left corner luminance matches light vs dark theme
        var lowerLeft = SamplePixel(bmp, (int)(mediaRect.Left + 18f), (int)(mediaRect.Bottom - 18f));
        if (appearance == ArcAppearance.Light)
        {
            Assert.True(lowerLeft.R > 215 && lowerLeft.G > 215 && lowerLeft.B > 220,
                $"Expected airy light alabaster calm lower-left, got ({lowerLeft.R},{lowerLeft.G},{lowerLeft.B})");
        }
        else
        {
            Assert.True(lowerLeft.R < 45 && lowerLeft.G < 45 && lowerLeft.B < 55,
                $"Expected nocturnal dark calm lower-left, got ({lowerLeft.R},{lowerLeft.G},{lowerLeft.B})");
        }
    }

    [Theory]
    [InlineData(ArcAppearance.Light)]
    [InlineData(ArcAppearance.Dark)]
    public void NarrowViewport_CollapsesToSingleColumn_With112pxTopStrip_AndHiddenTestimonial(ArcAppearance appearance)
    {
        using var host = new BlocksAndMobileHost(width: 480f, height: 760f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });
        host.Mount(new GlassSplitSignIn());

        Assert.Empty(diagnostics);

        var media = host.FindBySlot("arc-glass-split-media");
        var side = host.FindBySlot("arc-glass-split-side");
        var quote = host.FindBySlot("arc-glass-split-quote");

        Assert.NotNull(media);
        Assert.NotNull(side);
        Assert.NotNull(quote);

        var mediaRect = BoundsOf(media!);
        var sideRect = BoundsOf(side!);
        var quoteRect = BoundsOf(quote!);

        Assert.InRange(mediaRect.Height, 108f, 116f);
        Assert.True(mediaRect.Bottom <= sideRect.Top + 2f, $"Expected stacked layout (media bottom {mediaRect.Bottom} <= side top {sideRect.Top})");
        Assert.True(quoteRect.Width <= 0.5f || quoteRect.Height <= 0.5f, $"Expected testimonial hidden below 760px, got {quoteRect}");

        using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
        int stripColors = CountColorVarianceInRegion(
            bmp,
            (int)(mediaRect.Left + mediaRect.Width * 0.35f),
            (int)(mediaRect.Top + 4f),
            (int)(mediaRect.Width * 0.60f),
            (int)(mediaRect.Height - 8f));
        Assert.True(stripColors >= 12, $"Expected middle glass stack rendered in 112px strip, got {stripColors} quantized colors");
    }

    [Fact]
    public void BlankAndInvalidEmail_AndShortPassword_ShowAccessibleInlineErrors_WithoutAW1005()
    {
        using var host = new BlocksAndMobileHost(width: 1040f, height: 780f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        host.Mount(new GlassSplitSignIn { DefaultEmail = "" });
        Assert.Empty(diagnostics);

        var emailInput = (InputElement)host.FindBySlot("arc-glass-split-email-input")!;
        var passwordInput = (InputElement)host.FindBySlot("arc-glass-split-password-input")!;
        var submitBtn = FindAction(host, "submit")!;

        Assert.Equal("", emailInput.Value);

        // 1. Blank email + blank password
        host.Click(submitBtn);
        AdvanceFrames(host, 20);

        Assert.Equal("true", emailInput.GetAttribute("aria-invalid"));
        Assert.False(string.IsNullOrEmpty(emailInput.GetAttribute("aria-describedby")));
        Assert.Equal("true", passwordInput.GetAttribute("aria-invalid"));
        Assert.False(string.IsNullOrEmpty(passwordInput.GetAttribute("aria-describedby")));

        var errors = host.FindAllBySlot("arc-glass-split-error");
        Assert.Contains(errors, e => e.TextContent.Contains("Enter your email address", StringComparison.Ordinal));
        Assert.Contains(errors, e => e.TextContent.Contains("Enter your password", StringComparison.Ordinal));

        // 2. Invalid email + short password
        TypeIntoInput(host, emailInput, "invalid-email");
        TypeIntoInput(host, passwordInput, "abc123");
        host.Click(submitBtn);
        AdvanceFrames(host, 20);

        errors = host.FindAllBySlot("arc-glass-split-error");
        Assert.Contains(errors, e => e.TextContent.Contains("Enter a valid email address", StringComparison.Ordinal));
        Assert.Contains(errors, e => e.TextContent.Contains("at least 8 characters", StringComparison.Ordinal));

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void DefaultSignIn_RejectsPasswordLiteral_AndAcceptsValidEightCharPassword_ThenResets()
    {
        using var host = new BlocksAndMobileHost(width: 1040f, height: 780f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        var block = new GlassSplitSignIn();
        host.Mount(block);

        var passwordInput = (InputElement)host.FindBySlot("arc-glass-split-password-input")!;
        var submitBtn = FindAction(host, "submit")!;

        // 1. "password" is rejected after 0.9s simulated request
        TypeIntoInput(host, passwordInput, "password");
        host.Click(submitBtn);

        Assert.Equal("true", FindAction(host, "submit")!.GetAttribute("aria-busy"));

        host.Clock.Advance(TimeSpan.FromMilliseconds(950));
        AdvanceFrames(host, 25);

        Assert.Null(host.FindBySlot("arc-glass-split-signed-in"));
        var errors = host.FindAllBySlot("arc-glass-split-error");
        Assert.Contains(errors, e => e.TextContent.Contains("That email and password don't match.", StringComparison.Ordinal));
        Assert.Equal("true", host.FindBySlot("arc-glass-split-password-input")!.GetAttribute("aria-invalid"));

        // 2. Any other 8+ character password succeeds after 0.9s and transitions to signed-in state
        passwordInput = (InputElement)host.FindBySlot("arc-glass-split-password-input")!;
        ClearAndTypeIntoInput(host, passwordInput, "northwind2026");
        host.Click(FindAction(host, "submit")!);

        host.Clock.Advance(TimeSpan.FromMilliseconds(950));
        host.Frame();

        var signedIn = host.FindBySlot("arc-glass-split-signed-in");
        Assert.NotNull(signedIn);
        Assert.Equal("status", signedIn!.GetAttribute("role"));
        Assert.Contains("maya@northwind.com", signedIn.TextContent, StringComparison.Ordinal);
        Assert.NotNull(host.FindBySlot("arc-glass-split-tick"));

        // Advance tick draw animation through completion and verify zero idle timers
        AdvanceFrames(host, 60);
        Assert.Equal(1.0, block.TickProgress, precision: 2);
        Assert.False(block.IsTickAnimating);

        // 3. Preview reset button returns to sign-in form
        host.Click(FindAction(host, "reset")!);
        AdvanceFrames(host, 20);
        Assert.Null(host.FindBySlot("arc-glass-split-signed-in"));
        Assert.NotNull(host.FindBySlot("arc-glass-split-form"));

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void PasswordVisibilityToggle_FlipsAriaPressed_AndInputType()
    {
        using var host = new BlocksAndMobileHost(width: 1040f, height: 780f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        host.Mount(new GlassSplitSignIn());

        var toggle = host.FindBySlot("arc-glass-split-password-toggle")!;
        var input = host.FindBySlot("arc-glass-split-password-input")!;

        Assert.Equal("button", toggle.Tag.ToLowerInvariant());
        Assert.Equal("false", toggle.GetAttribute("aria-pressed"));
        Assert.Equal("Show password", toggle.GetAttribute("aria-label"));
        Assert.Equal("password", input.GetAttribute("type"));

        host.Click(toggle);
        AdvanceFrames(host, 15);

        toggle = host.FindBySlot("arc-glass-split-password-toggle")!;
        input = host.FindBySlot("arc-glass-split-password-input")!;
        Assert.Equal("true", toggle.GetAttribute("aria-pressed"));
        Assert.Equal("Hide password", toggle.GetAttribute("aria-label"));
        Assert.Equal("text", input.GetAttribute("type"));

        host.Click(toggle);
        AdvanceFrames(host, 15);

        toggle = host.FindBySlot("arc-glass-split-password-toggle")!;
        input = host.FindBySlot("arc-glass-split-password-input")!;
        Assert.Equal("false", toggle.GetAttribute("aria-pressed"));
        Assert.Equal("password", input.GetAttribute("type"));

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void ForgotPassword_InvokesCallback_AndAnnouncesResetConfirmationInFootnote()
    {
        using var host = new BlocksAndMobileHost(width: 1040f, height: 780f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        bool forgotCalled = false;
        host.Mount(new GlassSplitSignIn { OnForgotPassword = () => forgotCalled = true });

        var forgotBtn = host.FindBySlot("arc-glass-split-forgot")!;
        host.Click(forgotBtn);
        AdvanceFrames(host, 15);

        Assert.True(forgotCalled);
        var footnote = host.FindBySlot("arc-glass-split-footnote")!;
        Assert.Equal("polite", footnote.GetAttribute("aria-live"));
        Assert.Contains("Reset link sent", footnote.TextContent, StringComparison.Ordinal);
        Assert.Contains("maya@northwind.com", footnote.TextContent, StringComparison.Ordinal);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void ProviderFlow_ShowsBusyOnClickedProvider_DisablesSiblingButtons_AndCompletes()
    {
        using var host = new BlocksAndMobileHost(width: 1040f, height: 780f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        var tcs = new TaskCompletionSource();
        var invokedProviders = new List<string>();

        host.Mount(new GlassSplitSignIn
        {
            OnProvider = p =>
            {
                invokedProviders.Add(p);
                return tcs.Task;
            },
        });

        var googleBtn = FindProvider(host, "google")!;
        host.Click(googleBtn);

        Assert.Equal(["google"], invokedProviders);
        googleBtn = FindProvider(host, "google")!;
        var githubBtn = FindProvider(host, "github")!;
        var submitBtn = FindAction(host, "submit")!;

        Assert.Equal("true", googleBtn.GetAttribute("aria-busy"));
        Assert.Equal("", githubBtn.GetAttribute("data-disabled"));
        Assert.Equal("", submitBtn.GetAttribute("data-disabled"));

        // Clicking disabled sibling provider while busy does nothing
        host.Click(githubBtn);
        Assert.Equal(["google"], invokedProviders);

        tcs.SetResult();
        host.Frame();
        AdvanceFrames(host, 20);

        var signedIn = host.FindBySlot("arc-glass-split-signed-in");
        Assert.NotNull(signedIn);
        Assert.Contains("Google", signedIn!.TextContent, StringComparison.Ordinal);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Customization_EmptyProviders_HiddenQuote_CustomImage_AndReducedMotion_WorkCleanly()
    {
        using var host = new BlocksAndMobileHost(width: 1040f, height: 780f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });

        var block = new GlassSplitSignIn
        {
            Brand = "Northwind",
            Title = "Sign in to Northwind",
            Providers = [],
            ShowQuote = false,
            Image = new GlassSplitImage("/light.webp", "/dark.webp"),
        };
        host.Mount(block);

        Assert.Null(host.FindBySlot("arc-glass-split-providers"));
        Assert.Null(host.FindBySlot("arc-glass-split-divider"));
        Assert.Null(host.FindBySlot("arc-glass-split-quote"));
        Assert.Null(host.FindBySlot("arc-glass-split-artwork"));

        var img = host.FindBySlot("arc-glass-split-image");
        Assert.NotNull(img);
        Assert.Equal("/light.webp", img!.GetAttribute("src"));
        Assert.Equal("", img.GetAttribute("alt"));

        // Reduced motion draws tick immediately at 1.0 without starting animation timer
        var passwordInput = (InputElement)host.FindBySlot("arc-glass-split-password-input")!;
        TypeIntoInput(host, passwordInput, "validpass99");
        host.Click(FindAction(host, "submit")!);
        host.Clock.Advance(TimeSpan.FromMilliseconds(950));
        host.Frame();

        Assert.NotNull(host.FindBySlot("arc-glass-split-signed-in"));
        Assert.Equal(1.0, block.TickProgress);
        Assert.False(block.IsTickAnimating);
        Assert.DoesNotContain(diagnostics, d => string.Equals(d.Code, "AW1005", StringComparison.Ordinal));
    }

    private static Element? FindAction(BlocksAndMobileHost host, string action)
        => host.FindAll(e => string.Equals(e.GetAttribute("data-glass-split-action"), action, StringComparison.Ordinal)).FirstOrDefault();

    private static Element? FindProvider(BlocksAndMobileHost host, string provider)
        => host.FindAll(e => string.Equals(e.GetAttribute("data-provider"), provider, StringComparison.Ordinal)).FirstOrDefault();

    private static Rect BoundsOf(Element el)
    {
        var r = el.BoundingRect;
        return r.IsFinite && r.Width > 0f ? r : el.GetBoundingClientRect();
    }

    private static void TypeIntoInput(BlocksAndMobileHost host, InputElement input, string text)
    {
        input.Focus();
        host.Frame();
        host.Root.Input.DispatchTextInput(text);
        host.Frame();
    }

    private static void ClearAndTypeIntoInput(BlocksAndMobileHost host, InputElement input, string text)
    {
        input.Focus();
        host.Frame();
        int len = input.Value?.Length ?? 0;
        for (int i = 0; i < len + 2; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Root.Input.DispatchKey(new RawKeyEvent(
                RawKeyEventType.Down,
                PhysicalKey.Backspace,
                KeyModifiers.None,
                isRepeat: false,
                nativeCode: 0,
                host.Clock.Now,
                "Backspace"));
        }
        host.Frame();
        host.Root.Input.DispatchTextInput(text);
        host.Frame();
    }

    private static void AdvanceFrames(BlocksAndMobileHost host, int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
    }

    private static (byte R, byte G, byte B) SamplePixel(Bitmap bmp, int x, int y)
    {
        int cx = Math.Clamp(x, 0, bmp.Width - 1);
        int cy = Math.Clamp(y, 0, bmp.Height - 1);
        var row = bmp.GetRow(cy);
        int i = cx * 4;
        return (row[i], row[i + 1], row[i + 2]);
    }

    private static int CountColorVarianceInRegion(Bitmap bmp, int x0, int y0, int w, int h)
    {
        int startX = Math.Clamp(x0, 0, bmp.Width - 1);
        int startY = Math.Clamp(y0, 0, bmp.Height - 1);
        int endX = Math.Clamp(x0 + w, startX, bmp.Width);
        int endY = Math.Clamp(y0 + h, startY, bmp.Height);
        var buckets = new HashSet<int>();
        for (int y = startY; y < endY; y += 3)
        {
            var row = bmp.GetRow(y);
            for (int x = startX; x < endX; x += 3)
            {
                int i = x * 4;
                int key = ((row[i] >> 4) << 8) | ((row[i + 1] >> 4) << 4) | (row[i + 2] >> 4);
                buckets.Add(key);
            }
        }
        return buckets.Count;
    }
}
