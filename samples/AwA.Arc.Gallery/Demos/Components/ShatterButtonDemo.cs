using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class ShatterButtonDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("shatter-button", BuildSpec);

    public static ComponentPageSpec BuildSpec() => new(
        [
            new("Delete a draft", "Press Delete twice to break the row into shards. Undo brings the same draft back.",
                _ => new DraftRow(),
                """
                new Shatter
                {
                    Shattered = deleted.Value,
                    OnShatteredChange = value => deleted.Value = value,
                    Child = new ShatterButton(),
                };
                // Set deleted.Value = false to restore the row.
                """, IsHero: true),
            new("Confirmation only", "Outside a Shatter wrapper the button just asks for confirmation. Press Escape to cancel.",
                _ => new ShatterButton { Child = "Archive", ConfirmLabel = "Archive draft?" },
                """new ShatterButton { Child = "Archive", ConfirmLabel = "Archive draft?" };"""),
        ],
        [
            new("Confirm", "bool", "true", "Require a second press to commit."),
            new("TimeoutMs", "int", "3000", "Time before the confirmation resets."),
            new("OnConfirm", "Action", "null", "Run after the final press."),
            new("Shatter.Shattered", "bool?", "null", "Set false to reassemble the content."),
            new("Shatter.Pieces", "int", "16", "Number of fragments."),
        ]);

    private sealed partial class DraftRow : Component
    {
        private readonly State<bool> _deleted = new(false);

        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-md flex-col gap-3",
            Children =
            [
                new Shatter
                {
                    Shattered = _deleted.Value,
                    OnShatteredChange = value => _deleted.Value = value,
                    Child = new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-3 rounded-panel border border-border bg-surface p-4",
                        Children = [new Span("Release notes.md"), new ShatterButton()],
                    },
                },
                new Div
                {
                    Class = "flex items-center justify-between gap-2 text-sm text-secondary",
                    Children =
                    [
                        new Span(_deleted.Value ? "Draft deleted" : "1 draft"),
                        new AwA.Arc.Button { Disabled = !_deleted.Value, OnClick = _ => _deleted.Value = false, Children = ["Undo"] },
                    ],
                },
            ],
        };
    }
}
