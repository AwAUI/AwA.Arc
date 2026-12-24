using System.Globalization;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests;

/// <summary>
/// Components that animate through style overrides must rest in their final state once the motion settles. Clearing an override
/// is not enough: when the node was built mid-animation it still carries that frame (hidden, shifted, clipped) in its own style.
/// </summary>
[Collection("ArcTheme")]
public sealed class SettledMotionStyleTests
{
    [Fact]
    public void VoiceTranscript_StreamedWords_RestVisible()
    {
        var text = new State<string>("Booked.");
        using var host = Mount(() => new VoiceTranscript { Text = text.Value, Turn = 1 });

        text.Value = "Booked. A table for four";
        Settle(host);

        var words = host.FindAll(static e => e.Tag == "span" && e.Parent?.GetAttribute("data-slot") == "arc-voice-transcript-current");
        Assert.Equal(5, words.Count);
        Assert.All(words, AssertVisible);
    }

    [Fact]
    public void VoiceTranscript_NextTurn_RestsVisibleAndInPlace()
    {
        var turn = new State<int>(1);
        using var host = Mount(() => new VoiceTranscript { Text = turn.Value == 1 ? "First turn" : "Second turn", Turn = turn.Value });
        float top = host.FindBySlot("arc-voice-transcript-current")!.GetBoundingClientRect().Top;

        turn.Value = 2;
        Settle(host);

        var current = host.FindBySlot("arc-voice-transcript-current")!;
        Assert.Equal("Second turn", current.TextContent);
        AssertVisible(current);
        Assert.Equal(top, current.GetBoundingClientRect().Top, 0.5f);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NowPlaying_NextTrack_ShowsTheNewTitle(bool expanded)
    {
        NowPlaying? player = null;
        using var host = Mount(() => new NowPlaying { DefaultIsExpanded = expanded, OnReady = p => player = p });

        // Twice: the two stacked text faces take turns.
        for (int i = 0; i < 2; i++)
        {
            player!.Next();
            Settle(host);

            string slot = expanded ? "arc-now-playing-info" : "arc-now-playing-toggle";
            string title = player.CurrentTrack!.Title;
            var shown = host.FindBySlot(slot)!.Children.OfType<Element>().Single(e => e.TextContent.StartsWith(title, StringComparison.Ordinal));
            AssertVisible(shown);
            Assert.Contains(Effective(shown, "filter"), new[] { null, "none" });
        }
    }

    [Fact]
    public void NowPlaying_LeavingCompact_MakesNextUsable()
    {
        NowPlaying? player = null;
        using var host = Mount(() => new NowPlaying { OnReady = p => player = p }, width: 340f);
        var next = host.FindBySlot("arc-now-playing-next")!;
        Assert.Equal("hidden", Effective(next, "visibility"));

        host.Layout(700f, 640f);
        Settle(host);
        next = host.FindBySlot("arc-now-playing-next")!;
        AssertVisible(next);
        Assert.NotEqual("-1", next.GetAttribute("tabindex"));

        string title = player!.CurrentTrack!.Title;
        var center = next.GetBoundingClientRect().Center;
        host.PointerDown(center);
        host.PointerUp(center);
        Assert.NotEqual(title, player.CurrentTrack!.Title);
    }

    [Fact]
    public void NowPlaying_PulledClosed_ReturnsToItsPlace()
    {
        NowPlaying? player = null;
        using var host = Mount(() => new NowPlaying { OnReady = p => player = p });
        float top = host.FindBySlot("arc-now-playing")!.GetBoundingClientRect().Top;
        player!.Expand();
        Settle(host);

        var grab = host.FindBySlot("arc-now-playing-artwork")!.GetBoundingClientRect().Center;
        host.PointerDown(grab);
        for (int i = 1; i <= 10; i++)
        {
            host.PointerMove(new Point(grab.X, grab.Y + 20f * i));
            Run(host, 2);
        }
        Assert.True(host.FindBySlot("arc-now-playing")!.GetBoundingClientRect().Top > top + 20f);
        host.PointerUp(new Point(grab.X, grab.Y + 200f));
        Run(host, 250);

        var root = host.FindBySlot("arc-now-playing")!;
        Assert.Equal("false", root.GetAttribute("data-expanded"));
        Assert.Equal(top, root.GetBoundingClientRect().Top, 0.5f);
    }

    [Fact]
    public void StretchRefresh_PullToRefresh_ReturnsTheListToTheTop()
    {
        StretchRefresh? list = null;
        using var host = Mount(() => new StretchRefresh { SimulatedLatency = TimeSpan.FromMilliseconds(480), OnReady = c => list = c });
        var sheet = host.FindBySlot("arc-stretch-refresh-sheet")!;
        var rest = sheet.GetBoundingClientRect();

        var start = new Point(rest.Center.X, rest.Top + 40f);
        host.PointerDown(start);
        host.PointerMove(new Point(start.X, start.Y + 200f));
        Run(host, 20);
        host.PointerUp(new Point(start.X, start.Y + 200f));
        Run(host, 240);

        Assert.Equal(StretchRefreshState.Idle, list!.State);
        Assert.Equal(rest.Top, sheet.GetBoundingClientRect().Top, 0.5f);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MorphNav_LeavingCompact_ShowsTheBrandName(bool rebuildWhileCompact)
    {
        var compact = new State<bool>(false);
        var revision = new State<int>(0);
        using var host = Mount(
            () => new MorphNav { BrandName = "Lantern", IsCompact = compact.Value, Class = $"rev-{revision.Value}" },
            width: 1100f);

        compact.Value = true;
        Settle(host);
        if (rebuildWhileCompact)
        {
            revision.Value++;
            Settle(host);
        }
        compact.Value = false;
        Settle(host);

        var name = host.FindAll(static e => e.TextContent == "Lantern").Last();
        AssertVisible(name);
    }

    [Fact]
    public void UndoToast_Dismissed_ShowsTheReopenTrigger()
    {
        UndoToast? toast = null;
        using var host = Mount(() => new UndoToast { ShowReopenTrigger = true, OnReady = t => toast = t });

        toast!.Dismiss();
        Settle(host);
        var reopen = host.FindBySlot("arc-undo-toast-reopen")!;
        AssertVisible(reopen);

        host.Click(reopen);
        Settle(host);
        Assert.True(toast.IsShowing);
        Assert.Equal(0f, reopen.GetBoundingClientRect().Width);
    }

    [Fact]
    public void TicketTear_ControlledReset_BringsTheStubBack()
    {
        var torn = new State<bool>(false);
        int tornCount = 0;
        using var host = Mount(() => new TicketTear
        {
            ShowActionFooter = false,
            IsTorn = torn.Value,
            OnTorn = () =>
            {
                tornCount++;
                torn.Value = true;
            },
        });
        var stub = host.FindBySlot("arc-ticket-tear-stub")!;

        host.KeyDown(stub, "Enter");
        Settle(host);
        Assert.Equal("gone", host.FindBySlot("arc-ticket-tear")!.GetAttribute("data-phase"));

        torn.Value = false;
        Settle(host);
        Assert.Equal("attached", host.FindBySlot("arc-ticket-tear")!.GetAttribute("data-phase"));
        AssertVisible(host.FindBySlot("arc-ticket-tear-stub-content")!);
        Assert.NotEqual("none", Effective(stub, "pointer-events"));

        host.KeyDown(stub, "Enter");
        Settle(host);
        Assert.Equal(2, tornCount);
    }

    [Fact]
    public void SourceCards_Expanded_GivesTheGridItsFullHeight()
    {
        using var host = Mount(() => new SourceCards());

        host.Click(host.FindBySlot("arc-source-cards-expand")!);
        Settle(host);

        float grid = host.FindBySlot("arc-source-cards-grid")!.GetBoundingClientRect().Height;
        float box = host.FindBySlot("arc-source-cards-grid-box")!.GetBoundingClientRect().Height;
        Assert.True(grid > 100f, $"Expected more than one row of cards, got {grid}px.");
        Assert.Equal(grid, box, 0.5f);
    }

    [Fact]
    public void PageCurl_RebuiltDuringTheTease_ShowsThePagesAgain()
    {
        var revision = new State<int>(0);
        using var host = new SpecialTestHost(width: 900f, height: 640f);
        host.Mount(() => new Div { Class = "p-6 w-full h-full bg-background", Children = [new PageCurl { Class = $"rev-{revision.Value}" }] });
        host.Frame();
        var pages = host.FindAll(static e => (e.GetAttribute("style") ?? "").StartsWith("z-index: 10;", StringComparison.Ordinal)).Single();

        // The opening tease lifts the corner and lands on the same spread, so nothing rebuilds the pages afterwards.
        for (int i = 0; i < 30 && Effective(pages, "opacity") != "0"; i++) host.AdvanceClock(16);
        Assert.Equal("0", Effective(pages, "opacity"));
        revision.Value++;
        host.Frame();
        Assert.Contains("opacity: 0", pages.GetAttribute("style"), StringComparison.Ordinal);
        Run(host, 200);

        Assert.True(pages.IsAttached);
        AssertVisible(pages);
    }

    private static SpecialTestHost Mount(Func<Node> render, float width = 640f)
    {
        var host = new SpecialTestHost(width: width, height: 640f);
        host.Mount(() => new Div { Class = "p-6 w-full h-full bg-background", Children = [render()] });
        Settle(host);
        return host;
    }

    private static void Run(SpecialTestHost host, int frames)
    {
        for (int i = 0; i < frames; i++) host.AdvanceClock(16);
    }

    private static void Settle(SpecialTestHost host)
    {
        host.Frame();
        Run(host, 120);
    }

    private static IEnumerable<Element> Self(Element element)
        => element.Children.OfType<Element>().SelectMany(Self).Prepend(element);

    private static void AssertVisible(Element element)
    {
        var rect = element.GetBoundingClientRect();
        Assert.True(rect.Width > 1f && rect.Height > 1f, $"'{element.TextContent}' has no size ({rect.Width} x {rect.Height}).");
        for (Element? e = element; e is not null; e = e.Parent)
        {
            double opacity = double.Parse(Effective(e, "opacity") ?? "1", CultureInfo.InvariantCulture);
            Assert.True(opacity > 0.99, $"'{element.TextContent}' rests at opacity {opacity}.");
            Assert.NotEqual("hidden", Effective(e, "visibility"));
            Assert.NotEqual("none", Effective(e, "display"));
            Assert.NotEqual("0px", Effective(e, "max-width"));
        }
    }

    /// <summary>The inline value in effect: a runtime override wins over the style the node was built with.</summary>
    private static string? Effective(Element element, string property)
    {
        if (element.GetStyleOverride(property) is { } value) return value;
        string? result = null;
        foreach (string declaration in (element.GetAttribute("style") ?? "").Split(';'))
        {
            int colon = declaration.IndexOf(':');
            if (colon > 0 && declaration.AsSpan(0, colon).Trim().SequenceEqual(property)) result = declaration[(colon + 1)..].Trim();
        }
        return result;
    }
}
