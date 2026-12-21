using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Planning;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class KanbanViewDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("kanban-view", BuildSpec);

    private static readonly KanbanColumnDef[] s_columns =
    [
        new("todo", "To Do", WipMode: KanbanWipMode.None),
        new("doing", "In Progress", WipLimit: 2, WipMode: KanbanWipMode.Hard),
        new("review", "Review", WipLimit: 1, WipMode: KanbanWipMode.Soft),
        new("done", "Done"),
    ];

    private static readonly KanbanCard[] s_cards =
    [
        new("c1", "todo", "Audit AOT warnings", Order: 0),
        new("c2", "todo", "Draft release notes", Order: 1),
        new("c3", "doing", "Ship Gallery pages", Order: 0),
        new("c4", "review", "Verify localization guide", Order: 0),
        new("c5", "done", "Tag 0.3.0-preview.5", Order: 0),
    ];

    public static ComponentPageSpec BuildSpec()
    {
        ArcPlanningControls.Register();
        return new(
            [
                new(
                    "Kanban board with WIP limits",
                    "Drag or keyboard-reorder cards (Alt+Arrows / Space+Arrows) across columns with soft warning and hard blocking WIP limits.",
                    toasts => new KanbanView
                    {
                        Class = "w-full",
                        Columns = s_columns,
                        Cards = s_cards,
                        OnWipLimitExceeded = v => toasts.Show(new ToastOptions
                        {
                            Title = v.WasBlocked ? "WIP limit blocked move" : "WIP limit warning",
                            Description = $"Column '{v.ColumnId}' limit reached",
                            Tone = v.WasBlocked ? ToastTone.Danger : ToastTone.Warning,
                            DurationMs = 2200,
                        }),
                    },
                    """
                    using AwA.Arc.Planning;

                    ArcPlanningControls.Register();
                    new KanbanView
                    {
                        Columns =
                        [
                            new("todo", "To Do"),
                            new("doing", "In Progress", WipLimit: 2, WipMode: KanbanWipMode.Hard),
                            new("review", "Review", WipLimit: 1, WipMode: KanbanWipMode.Soft),
                        ],
                        Cards = cards,
                        OnCardMove = e => PersistMove(e),
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Columns", "IReadOnlyList<KanbanColumnDef>?", "null", "Column definitions with optional soft/hard WIP limits."),
                new("Swimlanes", "IReadOnlyList<KanbanSwimlaneDef>?", "null", "Optional horizontal swimlane partitions."),
                new("Cards", "IReadOnlyList<KanbanCard>?", "null", "Ordered cards placed by column and swimlane."),
                new("RenderCard", "Func<KanbanCardContext, Node>?", "null", "Optional custom card template."),
                new("OnCardMove / OnWipLimitExceeded", "Action<...>", "null", "Callbacks for move events and WIP violations."),
            ]);
    }
}
