using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Planning.Tests;

[Collection("PlanningTheme")]
public sealed class KanbanViewTests
{
    [Fact]
    public void KanbanView_EnforcesSoftAndHardWipLimits()
    {
        var cols = new List<KanbanColumnDef>
        {
            new("todo", "To Do", WipMode: KanbanWipMode.None),
            new("doing", "Doing", WipLimit: 1, WipMode: KanbanWipMode.Hard),
            new("review", "Review", WipLimit: 1, WipMode: KanbanWipMode.Soft),
        };
        var cards = new List<KanbanCard>
        {
            new("c1", "todo", "Task 1", Order: 0),
            new("c2", "todo", "Task 2", Order: 1),
            new("c3", "doing", "In Progress", Order: 0),
            new("c4", "review", "Under Review", Order: 0),
        };

        var violations = new List<KanbanWipViolationEvent>();
        var board = new KanbanView
        {
            Columns = cols,
            Cards = cards,
            OnWipLimitExceeded = v => violations.Add(v),
            RenderCard = ctx =>
            {
                var el = new Div { Children = [new AwAUI.UI.Text("CUSTOM:" + ctx.Card.Title)] };
                el.Attributes["data-slot"] = "custom-card-tpl";
                return el;
            },
        };

        using var host = new PlanningHost();
        host.Mount(board);

        // Custom template rendered
        Assert.Equal(4, host.FindAllBySlot("custom-card-tpl").Count);

        // Hard WIP rejects cross-column move
        var hardMove = board.TryMoveCard("c1", "doing");
        Assert.True(hardMove.BlockedByWipLimit);
        Assert.Equal("todo", board.CurrentCards.First(c => c.Id == "c1").ColumnId);
        Assert.Equal("doing", board.BlockedColumnId);
        Assert.Contains(violations, v => v.ColumnId == "doing" && v.WasBlocked);

        // Soft WIP allows cross-column move and records warning violation
        var softMove = board.TryMoveCard("c1", "review");
        Assert.False(softMove.BlockedByWipLimit);
        Assert.Equal("review", board.CurrentCards.First(c => c.Id == "c1").ColumnId);
        Assert.Contains(violations, v => v.ColumnId == "review" && !v.WasBlocked);
    }

    [Fact]
    public void KanbanView_SupportsKeyboardMoveAndJsonPersistence()
    {
        var cols = new List<KanbanColumnDef>
        {
            new("a", "Backlog"),
            new("b", "Active"),
        };
        var lanes = new List<KanbanSwimlaneDef>
        {
            new("p1", "High"),
            new("p2", "Normal"),
        };
        var cards = new List<KanbanCard>
        {
            KanbanCard.Create("k1", "a", "One", 101, swimlaneId: "p1", order: 0),
            KanbanCard.Create("k2", "a", "Two", 102, swimlaneId: "p1", order: 1),
            KanbanCard.Create("k3", "b", "Three", 103, swimlaneId: "p2", order: 0),
        };

        var board = new KanbanView { Columns = cols, Swimlanes = lanes, Cards = cards };
        using var host = new PlanningHost();
        host.Mount(board);

        // Direct Alt+ArrowDown reorders within column/swimlane
        Assert.True(board.HandleCardKeyDown("k1", "ArrowDown", KeyModifiers.Alt));
        Assert.Equal(["k2", "k1"], board.GetColumnCardIds("a", "p1"));

        // Space pick + ArrowRight + Space drop
        Assert.True(board.HandleCardKeyDown("k2", " ", KeyModifiers.None));
        Assert.Equal("k2", board.GrabbedCardId);
        Assert.True(board.HandleCardKeyDown("k2", "ArrowRight", KeyModifiers.None));
        Assert.Equal("b", board.CurrentCards.First(c => c.Id == "k2").ColumnId);
        Assert.True(board.HandleCardKeyDown("k2", " ", KeyModifiers.None));
        Assert.Null(board.GrabbedCardId);

        // Escape cancels pick-and-move and restores origin
        Assert.True(board.HandleCardKeyDown("k1", " ", KeyModifiers.None));
        Assert.True(board.HandleCardKeyDown("k1", "ArrowRight", KeyModifiers.None));
        Assert.True(board.HandleCardKeyDown("k1", "Escape", KeyModifiers.None));
        Assert.Equal("a", board.CurrentCards.First(c => c.Id == "k1").ColumnId);

        // AOT-safe JSON persistence round-trip
        board.ToggleColumnCollapsed("b");
        string json = board.SerializeLayoutJson();
        Assert.Contains("\"cardOrderBySwimlane\"", json, StringComparison.Ordinal);

        var restored = new KanbanView { Columns = cols, Swimlanes = lanes, Cards = cards };
        using var host2 = new PlanningHost();
        host2.Mount(restored);
        Assert.True(restored.ApplyLayoutJson(json));
        Assert.Equal("b", restored.CurrentCards.First(c => c.Id == "k2").ColumnId);
        Assert.Equal(101, restored.CurrentCards.First(c => c.Id == "k1").GetPayload<int>());
    }
}
