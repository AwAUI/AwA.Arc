using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class KbdDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("kbd", BuildSpec);

    public static ComponentPageSpec BuildSpec() => new(
        [
            new("Listen for a shortcut", "Press Shift + K to see the keys move together. The shortcut is not consumed.",
                _ => new Kbd { Keys = "shift+k", Listen = true },
                """new Kbd { Keys = "shift+k", Listen = true };""", IsHero: true),
            new("Platform conventions", "The same command on macOS and Windows or Linux.",
                _ => new Div
                {
                    Class = "flex flex-wrap items-center gap-6",
                    Children =
                    [
                        new Kbd { Keys = "mod+shift+p", Platform = KbdPlatform.Mac },
                        new Kbd { Keys = "mod+shift+p", Platform = KbdPlatform.Pc },
                    ],
                },
                """
                new Kbd { Keys = "mod+shift+p", Platform = KbdPlatform.Mac };
                new Kbd { Keys = "mod+shift+p", Platform = KbdPlatform.Pc };
                """),
        ],
        [
            new("Keys", "string", "null", "Shortcut separated by +. Use mod for Command or Control."),
            new("Platform", "KbdPlatform", "Auto", "Select Mac or Pc to override the system convention."),
            new("Listen", "bool", "false", "Depress the caps while the shortcut is held."),
            new("OnTrigger", "Action<KeyEvent>", "null", "Called when the chord matches."),
        ]);
}
