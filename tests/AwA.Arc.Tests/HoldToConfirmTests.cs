using AwAUI.UI;
using AwAUI.Platform;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class HoldToConfirmTests
{
    [Fact]
    public void DisabledDuringHold_CancelsAndAllowsFreshPress()
    {
        using var host = new ArcTestHost();
        int confirmations = 0;
        var disabled = new State<bool>(false);
        host.Mount(() => new HoldToConfirm
        {
            HoldDurationMs = 300, Disabled = disabled.Value, OnConfirm = () => confirmations++
        });
        var button = host.FindBySlot("arc-hold-to-confirm")!;
        var center = button.GetBoundingClientRect().Center;
        host.PointerDown(center);
        host.AdvanceClock(100);
        disabled.Value = true;
        host.Frame();
        host.AdvanceClock(320);
        Assert.Equal("idle", button.GetAttribute("data-state"));
        Assert.Equal(0, confirmations);
        host.PointerUp(center);
        disabled.Value = false;
        host.Frame();
        host.PointerDown(center);
        host.AdvanceClock(320);
        Assert.Equal(1, confirmations);
    }

    [Fact]
    public void MissingClock_DoesNotConfirmImmediately()
    {
        using var host = new ArcTestHost();
        int confirmations = 0;
        host.Mount(new HoldToConfirm { OnConfirm = () => confirmations++ });
        var button = host.FindBySlot("arc-hold-to-confirm")!;
        host.Root.Clock = null;
        host.PointerDown(button.GetBoundingClientRect().Center);
        Assert.Equal(0, confirmations);
        Assert.Equal("idle", button.GetAttribute("data-state"));
    }

    [Theory]
    [InlineData(ArcMotionLevel.Full, "pointer")]
    [InlineData(ArcMotionLevel.Full, " ")]
    [InlineData(ArcMotionLevel.Full, "Enter")]
    [InlineData(ArcMotionLevel.Reduced, "pointer")]
    [InlineData(ArcMotionLevel.Off, "pointer")]
    public void InterruptedPress_RequiresANewFullDuration(ArcMotionLevel motion, string input)
    {
        using var host = new ArcTestHost();
        ArcTheme.Apply(t => t.Motion(motion));
        int confirmations = 0;
        host.Mount(new HoldToConfirm { HoldDurationMs = 300, OnConfirm = () => confirmations++ });
        var button = host.FindBySlot("arc-hold-to-confirm")!;
        var center = button.GetBoundingClientRect().Center;
        host.MoveTo(center);
        button.Focus();
        host.Frame();

        void Press(bool down)
        {
            if (input == "pointer")
            {
                if (down) host.PointerDown(center);
                else host.PointerUp(center);
                return;
            }
            host.Root.Input.DispatchKey(new RawKeyEvent(down ? RawKeyEventType.Down : RawKeyEventType.Up,
                input == " " ? PhysicalKey.Space : PhysicalKey.Enter, KeyModifiers.None, false, 0, host.Clock.Now, input));
        }

        void Wait(int ms)
        {
            for (int i = 0; i < ms; i += 20) host.AdvanceClock(20);
        }

        Press(true);
        Wait(200);
        Press(false);
        Wait(20);
        Press(true);
        Wait(280);
        Assert.Equal(0, confirmations);
        Assert.Equal("holding", button.GetAttribute("data-state"));
        Wait(60);
        Press(false);
        Wait(400);
        Assert.Equal(1, confirmations);
        Assert.Equal("confirmed", button.GetAttribute("data-state"));
    }
}
