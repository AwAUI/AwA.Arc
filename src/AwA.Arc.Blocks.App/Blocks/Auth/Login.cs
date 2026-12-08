using System;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Complete auth showcase with layout switcher (Compact, Centered, Split, Immersive) and Sign in / Sign up mode toggle.</summary>
public sealed partial class Login : Component
{
    private readonly State<string> _layout = new("centered");
    private readonly State<string> _mode = new("signin");

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string layout = _layout.Value;
        string mode = _mode.Value;

        var controls = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                new SegmentedControl
                {
                    Size = ControlSize.Small,
                    Value = layout,
                    ValueChanged = v => _layout.Value = v,
                    Options =
                    [
                        new("compact", "Compact"),
                        new("centered", "Centered"),
                        new("split", "Split"),
                        new("immersive", "Immersive"),
                    ],
                },
                new SegmentedControl
                {
                    Size = ControlSize.Small,
                    Value = mode,
                    ValueChanged = v => _mode.Value = v,
                    Options =
                    [
                        new("signin", "Sign in"),
                        new("signup", "Sign up"),
                    ],
                },
            ],
        };

        Node stage = (layout, mode) switch
        {
            ("compact", "signup") => new Div { Class = "flex justify-center p-6", Children = [new SignupForm()] },
            ("compact", _) => new Div { Class = "flex justify-center p-6", Children = [new SignIn()] },
            ("split", _) => new LoginSplit(),
            ("immersive", _) => new LoginImmersive(),
            (_, "signup") => new Div
            {
                Class = "flex items-center justify-center rounded-surface bg-surface-muted/40 p-8",
                Children = [new SignupForm()],
            },
            _ => new LoginCentered(),
        };

        return BlockParts.Shell(
            "arc-block-login",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("Authentication layouts", "Preview sign-in and sign-up surfaces across four responsive compositions", controls, ArcIcons.Lock),
                new Div { Class = "p-5 bg-surface-muted/20", Children = [stage] },
            ]);
    }
}
