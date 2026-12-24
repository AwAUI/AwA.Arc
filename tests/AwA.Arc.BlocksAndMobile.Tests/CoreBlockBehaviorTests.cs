using AwA.Arc.Blocks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.BlocksAndMobile.Tests;

/// <summary>Regressions for controls that looked alive but did nothing, or did the wrong thing.</summary>
[Collection("BlocksAndMobile")]
public sealed class CoreBlockBehaviorTests
{
    // ---- OtpInput

    [Fact]
    public void Otp_AllSixCells_FitInsideTheCard()
    {
        using var host = Mount(new OtpInput());
        var card = host.FindBySlot("arc-block-otp-input")!.GetBoundingClientRect();
        Assert.Equal(6, Cells(host).Count);
        Assert.All(Cells(host), c =>
        {
            var cell = c.GetBoundingClientRect();
            Assert.Equal(44f, cell.Width, 0.5f);
            Assert.True(cell.Left >= card.Left && cell.Right <= card.Right, $"A cell at {cell.Left}..{cell.Right} leaves the card.");
        });
    }

    [Fact]
    public void Otp_TypingIntoAFilledCell_ReplacesOnlyThatCell()
    {
        using var host = Mount(new OtpInput());
        host.Click(host.FindButtonByText("Paste 482916")!);
        Assert.Equal("482916", Code(host));

        host.Click(Cells(host)[3]);
        Type(host, "5");
        Assert.Equal("482516", Code(host));
        Assert.Same(Cells(host)[4], host.Root.FocusManager.FocusedElement);
    }

    [Fact]
    public void Otp_BackspaceArrowsAndPaste_MoveThroughTheCells()
    {
        using var host = Mount(new OtpInput());
        host.Click(Cells(host)[0]);
        Type(host, "1");
        Type(host, "2");
        Assert.Equal("12", Code(host));

        Key(host, PhysicalKey.Backspace, "Backspace");
        Assert.Equal("1", Code(host));
        Assert.Same(Cells(host)[1], host.Root.FocusManager.FocusedElement);

        Key(host, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Same(Cells(host)[0], host.Root.FocusManager.FocusedElement);
        Key(host, PhysicalKey.End, "End");
        Assert.Same(Cells(host)[5], host.Root.FocusManager.FocusedElement);

        Type(host, "482916");
        Assert.Equal("482916", Code(host));
    }

    [Fact]
    public void Otp_Enter_SubmitsACompleteCode()
    {
        string? verified = null;
        using var host = Mount(new OtpInput { OnVerify = c => verified = c });
        host.Click(Cells(host)[0]);
        Key(host, PhysicalKey.Enter, "Enter");
        Assert.Null(verified);
        Type(host, "482916");
        Key(host, PhysicalKey.Enter, "Enter");
        Assert.Equal("482916", verified);
    }

    // ---- TwoFactorSetup

    [Fact]
    public void TwoFactor_RejectsLetters_AndDoneWaitsForSavedCodes()
    {
        int done = 0;
        using var host = Mount(new TwoFactorSetup { OnDone = () => done++ });
        while (host.FindButtonByText("Verify & enable") is null)
        {
            host.Click(host.FindButtonByText("Continue") ?? host.FindButtonByText("Next")!);
        }

        host.Click(host.FindAll(e => e.Tag == "input").Last());
        Type(host, "abcdef");
        host.Click(host.FindButtonByText("Verify & enable")!);
        Assert.Contains("Enter a 6-digit confirmation code.", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        host.Click(host.FindButtonByText("Fill demo code")!);
        host.Click(host.FindButtonByText("Verify & enable")!);
        host.Click(host.FindButtonByText("Done")!);
        Assert.Equal(0, done);

        host.Click(host.FindAll(e => e.GetAttribute("data-slot") == "arc-checkbox").First());
        host.Click(host.FindButtonByText("Done")!);
        Assert.Equal(1, done);
    }

    // ---- AppShell

    [Fact]
    public void CommandPalette_Enter_RunsTheHighlightedRowOnce()
    {
        var ran = new List<string>();
        using var host = Mount(new CommandPalette
        {
            // Group A is split, so the grouped list and the source order differ.
            Commands = [new("a1", "First", "A"), new("b1", "Second", "B"), new("a2", "Third", "A")],
            OnExecute = c => ran.Add(c.Id),
        });
        host.Click(host.FindAll(e => e.Tag == "input").First());
        Key(host, PhysicalKey.ArrowDown, "ArrowDown");
        Key(host, PhysicalKey.Enter, "Enter");
        Assert.Equal(["a2"], ran);
    }

    [Fact]
    public void NotificationCenter_FollowsIsUnread()
    {
        static AwA.Arc.Blocks.NotificationCenter.NotificationEntry Entry(string id, bool unread)
            => new(id, "Title " + id, "Summary", "Detail", "Maya Lin", "now", "Today", false, unread, BlockStatusTone.Accent, ArcIcons.Flag);
        using var host = Mount(new AwA.Arc.Blocks.NotificationCenter { Items = [Entry("x", true), Entry("y", false), Entry("n4", true)] });
        Assert.Contains("2 unread updates", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        host.Click(host.FindButtonByText("Mark read")!);
        Assert.Contains("1 unread updates", host.Root.RootElement.TextContent, StringComparison.Ordinal);

        var details = host.FindAll(e => e.GetAttribute("aria-label") == "Details for Title x").Single();
        Assert.Equal("false", details.GetAttribute("aria-expanded"));
        host.Click(details);
        Assert.Equal("true", host.FindAll(e => e.GetAttribute("aria-label") == "Details for Title x").Single().GetAttribute("aria-expanded"));
    }

    [Fact]
    public void PageHeader_NoticeGivesTheContributorsTheirPlaceBack()
    {
        using var host = Mount(new PageHeader());
        Assert.NotNull(host.FindBySlot("arc-avatar-group"));
        host.Click(host.FindButtonByText("New issue")!);
        Assert.Null(host.FindBySlot("arc-avatar-group"));
        Advance(host, 170);
        Assert.NotNull(host.FindBySlot("arc-avatar-group"));
    }

    // ---- Showpieces

    [Fact]
    public void RevenueGlobe_ReplayAdvancesAtItsStatedSpeed()
    {
        RevenueGlobe? globe = null;
        using var host = Mount(new RevenueGlobe { MotionLevel = ArcMotionLevel.Full, InitialHour = 0, AutoPlay = false, OnReady = g => globe = g });
        globe!.TogglePlayback();
        Advance(host, 600);
        // 600 ticks of 1/60s at 0.42 h/s
        Assert.InRange(globe.ActiveHour, 3, 4);
    }

    [Fact]
    public void RevenueGlobe_ReducedMotion_OffersNoReplay()
    {
        using var host = Mount(new RevenueGlobe { MotionLevel = ArcMotionLevel.Reduced });
        Assert.Null(host.FindButtonByText("Replay"));
    }

    [Theory]
    [InlineData("helix")]
    [InlineData("carousel")]
    public void LayoutMorph_ClosingACard_RestsWhereItStarted(string mode)
    {
        LayoutMorph? morph = null;
        using var host = Mount(new LayoutMorph { MotionLevel = ArcMotionLevel.Full, InitialMode = mode, OnReady = m => morph = m });
        Advance(host, 240);
        morph!.SelectCardById(LayoutMorph.DefaultItems[2].Id, openDetail: true);
        Advance(host, 240);
        using var opened = host.RenderBitmap();
        morph.SelectCardById(LayoutMorph.DefaultItems[2].Id, openDetail: true);
        Advance(host, 240);
        using var closed = host.RenderBitmap();

        // The same card never opened, only selected.
        LayoutMorph? still = null;
        using var reference = Mount(new LayoutMorph { MotionLevel = ArcMotionLevel.Off, InitialMode = mode, OnReady = m => still = m });
        still!.SelectCardById(LayoutMorph.DefaultItems[2].Id, openDetail: true);
        reference.Frame();
        still.SelectCardById(LayoutMorph.DefaultItems[2].Id, openDetail: true);
        using var expected = reference.RenderBitmap();

        Assert.True(Difference(opened, expected) > 0.02, "Opening must change the stage.");
        Assert.True(Difference(closed, expected) < 0.005, $"The card rests in a different place ({Difference(closed, expected):P2}).");
    }

    [Fact]
    public void ActivityTerrain_ReducedMotion_ShowsTheSameHoverCard()
    {
        static Bitmap Hovered(ArcMotionLevel level)
        {
            using var host = Mount(new ActivityTerrain { MotionLevel = level });
            Advance(host, 300);
            host.Hover(Stage(host));
            Advance(host, 120);
            return host.RenderBitmap();
        }

        using var reduced = Hovered(ArcMotionLevel.Reduced);
        using var full = Hovered(ArcMotionLevel.Full);
        Assert.True(Difference(reduced, full) < 0.003, $"The settled pictures differ by {Difference(reduced, full):P2}.");
    }

    [Fact]
    public void ExplodedView_OpeningOnALayer_HighlightsThatLayer()
    {
        static (Bitmap Picture, Rect Stage) Open(int layer)
        {
            ExplodedView? view = null;
            using var host = Mount(new ExplodedView { MotionLevel = ArcMotionLevel.Full, OnReady = v => view = v });
            view!.SetExplodePercent(0);
            Advance(host, 200);
            view.SelectLayer(ExplodedView.DefaultLayers[layer].Id);
            Advance(host, 200);
            return (host.RenderBitmap(), Stage(host).GetBoundingClientRect());
        }

        // Both open at 75%, so inside the stage only the highlighted layer can differ.
        var (first, stage) = Open(0);
        var (last, _) = Open(ExplodedView.DefaultLayers.Count - 1);
        using (first)
        using (last)
        {
            Assert.True(Difference(first, last, stage) > 0.005, "Every layer opened with the same one highlighted.");
        }
    }

    private static BlocksAndMobileHost Mount(Node node)
    {
        var host = new BlocksAndMobileHost(width: 960f, height: 900f);
        host.Mount(node);
        return host;
    }

    private static List<Element> Cells(BlocksAndMobileHost host)
        => host.FindAll(e => e.GetAttribute("aria-label")?.StartsWith("Digit ", StringComparison.Ordinal) == true);

    private static string Code(BlocksAndMobileHost host)
        => string.Concat(Cells(host).Select(c => ((InputElement)c).Value));

    private static void Type(BlocksAndMobileHost host, string text)
    {
        host.Root.Input.DispatchTextInput(text);
        host.Frame();
    }

    private static void Key(BlocksAndMobileHost host, PhysicalKey key, string logical)
    {
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, key, KeyModifiers.None, isRepeat: false, nativeCode: 0, host.Clock.Now, logical));
        host.Frame();
    }

    private static void Advance(BlocksAndMobileHost host, int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16.7));
            host.Frame();
        }
    }

    private static Element Stage(BlocksAndMobileHost host)
        => host.FindAll(e => e is DrawingSurfaceElement && e.GetBoundingClientRect().Height > 200).First();

    /// <summary>Share of visibly different pixels, over the whole picture or one region of it.</summary>
    private static double Difference(Bitmap a, Bitmap b, Rect? region = null)
    {
        var r = region ?? new Rect(0, 0, a.Width, a.Height);
        int left = Math.Max(0, (int)r.Left), right = Math.Min(a.Width, (int)r.Right);
        int top = Math.Max(0, (int)r.Top), bottom = Math.Min(a.Height, (int)r.Bottom);
        int changed = 0;
        for (int y = top; y < bottom; y++)
        {
            var ra = a.GetRow(y);
            var rb = b.GetRow(y);
            for (int x = left * 4; x < right * 4; x += 4)
            {
                if (Math.Abs(ra[x] - rb[x]) + Math.Abs(ra[x + 1] - rb[x + 1]) + Math.Abs(ra[x + 2] - rb[x + 2]) > 24) changed++;
            }
        }
        return changed / (double)((right - left) * (bottom - top));
    }
}
