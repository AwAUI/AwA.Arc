using System;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal enum MascotKind { Pebble, Pixel, Ghost, Cube, Spark }

/// <summary>
/// Drives only the scenario changes. The native mascot retains its own animation
/// phase, pointer tracking and pose interpolation even when a pose is pinned.
/// </summary>
internal sealed partial class MascotPreview : Component
{
    private readonly record struct Step(int Pose, int HoldMs);
    private static readonly Step[] s_pebble =
    [
        new(0, 2600), new(1, 2300), new(2, 2600), new(3, 3600),
        new(4, 2300), new(0, 1800), new(2, 1700), new(5, 2000),
    ];
    private static readonly Step[] s_ghost =
    [
        new(0, 2600), new(1, 2200), new(2, 2600), new(3, 3600),
        new(4, 2300), new(0, 1600), new(2, 1700), new(5, 2100),
    ];
    private static readonly Step[] s_cube =
        [new(0, 2400), new(1, 2800), new(2, 3200), new(3, 2300), new(4, 1700)];
    private static readonly Step[] s_spark =
        [new(0, 1800), new(1, 2800), new(2, 3600), new(3, 2200)];
    private static readonly Step[] s_pixel =
    [
        new(0, 1800), new(1, 2400), new(2, 3200), new(3, 2000),
        new(0, 1400), new(1, 2000), new(4, 2200),
    ];
    private static readonly string[] s_six = ["Idle", "Listening", "Thinking", "Writing", "Done", "Error"];
    private static readonly string[] s_five = ["Idle", "Thinking", "Writing", "Done", "Error"];
    private static readonly string[] s_auto = ["Auto", .. s_five];
    private static readonly string[] s_labels = ["Ready", "Listening", "Thinking", "Writing a reply", "Reply ready", "Reply failed"];
    private static readonly string[] s_cubeLabels = ["Ask Atlas anything", "Thinking", "Writing the release notes", "Release notes ready", "Repository unavailable"];
    private static readonly string[] s_pixelLabels = ["Ready when you are", "Thinking it through", "Writing the reply", "Reply ready", "Try again"];

    public required MascotKind Kind { get; init; }
    private readonly State<int> _pose = new(0);
    private readonly State<bool> _narrow = new(false);
    private readonly State<bool> _playing = new(true);
    private readonly Ref<Element> _stage = new();
    private int _index;

    private Step[] Tour => Kind switch
    {
        MascotKind.Cube => s_cube,
        MascotKind.Ghost => s_ghost,
        MascotKind.Spark => s_spark,
        MascotKind.Pixel => s_pixel,
        _ => s_pebble,
    };

    private void Select(int pose)
    {
        _playing.Value = false;
        _pose.Value = pose;
        _index = Array.FindIndex(Tour, step => step.Pose == pose);
    }

    private void Next()
    {
        if (!_playing.Peek()) return;
        if (_stage.Current is { } stage && Root?.ViewportSize is { Height: > 0 } viewport)
        {
            var rect = stage.GetBoundingClientRect();
            if (rect.Bottom <= 0 || rect.Top >= viewport.Height) return;
        }
        _index = (_index + 1) % Tour.Length;
        _pose.Value = Tour[_index].Pose;
    }

    protected override Node Build()
    {
        int pose = _pose.Value;
        bool fullMotion = ArcThemeManager.MotionLevel == ArcMotionLevel.Full;
        bool playing = _playing.Value && fullMotion;
        UseEffect(() =>
        {
            if (!playing || Root?.Clock is not { } clock) return null;
            IDisposable? timer = null;
            void Tick()
            {
                Next();
                // A visible transition replaces this effect. Poll only while off screen.
                if (_pose.Peek() == pose && _playing.Peek())
                    timer = clock.Schedule(TimeSpan.FromMilliseconds(400), Tick);
            }
            int ms = _index < 0 ? 1800 : Tour[_index].HoldMs;
            timer = clock.Schedule(TimeSpan.FromMilliseconds(ms), Tick);
            return () => timer?.Dispose();
        }, playing, pose);

        bool pixel = Kind == MascotKind.Pixel;
        bool spark = Kind == MascotKind.Spark;
        bool cube = Kind == MascotKind.Cube;
        bool ghost = Kind == MascotKind.Ghost;
        Node character = Kind switch
        {
            MascotKind.Cube => new CubeMascot { Status = (CubeMascotStatus)pose, Size = 160, AssistantName = "Atlas" },
            MascotKind.Ghost => new GhostMascot { Status = (GhostMascotStatus)pose, Size = 152, AssistantName = "Atlas", ShowStatusLabel = false },
            MascotKind.Pixel => new PixelMascot { Status = (PixelMascotStatus)pose, Scale = 6, HeadOnly = true, AssistantName = "Atlas", ShowStatusLabel = false },
            MascotKind.Spark => new AiSpark { Status = (AiSparkStatus)pose, Size = 120, Luminescence = false },
            _ => AiMascotSamples.CreateAtlas((AiMascotStatus)pose),
        };
        var stage = new Div
        {
            Ref = _stage,
            Class = "relative flex w-full shrink-0 items-center justify-center " + (pixel ? "h-36" : spark ? "h-[240px]" : ghost ? "h-[200px]" : "h-[208px]"),
            Children = [character, AiPreview.WidthProbe(width => _narrow.Value = width < 455)],
        };
        stage.Attributes["data-slot"] = "ai-mascot-stage";
        var labels = cube ? s_cubeLabels : pixel ? s_pixelLabels : s_labels;
        var caption = new Div
        {
            Class = pixel ? "flex h-8 items-end justify-center" : ghost
                ? "flex h-9 items-start justify-center" : "flex h-10 items-start justify-center pt-1",
            Children =
            [
                new TextShimmer
                {
                    Text = labels[pose],
                    IsActive = !pixel && pose > 0 && pose < (cube ? 3 : 4),
                    Class = "text-[13px] leading-5 text-secondary",
                },
            ],
        };
        var controls = new Div
        {
            Class = "flex w-full min-w-0 items-center gap-2 " + (ghost || cube
                ? "justify-between border-t border-border-subtle px-1 pt-2"
                : pixel ? "justify-center mt-6" : "justify-center"),
            Children =
            [
                AiPreview.Tabs(pixel ? s_auto : spark || cube ? s_five : s_six,
                    pixel ? playing ? 0 : pose + 1 : pose,
                    index =>
                    {
                        if (pixel && index == 0) _playing.Value = true;
                        else Select(pixel ? index - 1 : index);
                    }, "Assistant state"),
            ],
        };
        if (_narrow.Value) controls.Attributes["data-ai-compact"] = "true";
        if (!pixel && fullMotion)
        {
            var toggle = AiPreview.Action(playing ? "Pause" : "Play", playing ? ArcIcons.Pause : ArcIcons.Play,
                () => _playing.Value = !playing, iconOnly: !cube || _narrow.Value);
            toggle.Attributes["data-slot"] = "ai-mascot-playback";
            controls.Children.Add(toggle);
        }

        var card = new Div
        {
            Class = spark ? "flex w-full max-w-[580px] flex-col items-center pb-6"
                : pixel ? "flex w-full flex-col items-center py-6"
                : "flex w-full max-w-[560px] flex-col items-center rounded-[20px] border border-border bg-surface p-2",
            Children = [stage],
        };
        if (!spark) card.Children.Add(caption);
        card.Children.Add(controls);
        return card;
    }
}
