using System;
using System.Collections.Generic;
using System.Text.Json;
using AwAUI;

namespace AwA.Arc.Planning;

/// <summary>Enforcement policy when a Kanban column reaches or exceeds its <see cref="KanbanColumnDef.WipLimit"/>.</summary>
public enum KanbanWipMode
{
    None,
    Soft,
    Hard,
}

/// <summary>Column definition for <see cref="KanbanView"/>.</summary>
public sealed record KanbanColumnDef(
    string Id,
    string Title,
    int? WipLimit = null,
    KanbanWipMode WipMode = KanbanWipMode.Soft,
    Color? Color = null,
    bool Collapsed = false);

/// <summary>Horizontal swimlane definition for <see cref="KanbanView"/>.</summary>
public sealed record KanbanSwimlaneDef(
    string Id,
    string Title,
    bool Collapsed = false);

/// <summary>Generic card model accepted by <see cref="KanbanView"/> carrying an arbitrary typed payload.</summary>
public sealed record KanbanCard(
    string Id,
    string ColumnId,
    string Title,
    string? SwimlaneId = null,
    string? Subtitle = null,
    IReadOnlyList<string>? Tags = null,
    Color? AccentColor = null,
    int Order = 0,
    object? Payload = null)
{
    /// <summary>Creates a card carrying a strongly typed domain payload.</summary>
    public static KanbanCard Create<T>(
        string id,
        string columnId,
        string title,
        T payload,
        string? swimlaneId = null,
        string? subtitle = null,
        IReadOnlyList<string>? tags = null,
        Color? accentColor = null,
        int order = 0)
        => new(id, columnId, title, swimlaneId, subtitle, tags, accentColor, order, payload);

    /// <summary>Retrieves the strongly typed payload when compatible with <typeparamref name="T"/>.</summary>
    public T? GetPayload<T>() => Payload is T typed ? typed : default;
}

/// <summary>Context passed to <see cref="KanbanView.RenderCard"/>.</summary>
public sealed record KanbanCardContext(
    KanbanCard Card,
    KanbanColumnDef Column,
    string? SwimlaneId,
    int IndexInCell,
    bool IsSelected,
    bool IsGrabbed,
    bool IsDragging);

/// <summary>Event payload emitted on card move/reorder (including blocked Hard WIP attempts).</summary>
public sealed record KanbanCardMoveEvent(
    string CardId,
    string FromColumnId,
    string ToColumnId,
    string? FromSwimlaneId,
    string? ToSwimlaneId,
    int FromIndex,
    int ToIndex,
    bool BlockedByWipLimit);

/// <summary>Event payload emitted when a move hits or exceeds a Soft or Hard WIP limit.</summary>
public sealed record KanbanWipViolationEvent(
    string ColumnId,
    int CurrentCount,
    int Limit,
    KanbanWipMode Mode,
    string CardId,
    bool WasBlocked);

/// <summary>AOT-safe JSON persistence helpers for <see cref="KanbanView"/> layouts and card orders.</summary>
public static class KanbanLayoutSerializer
{
    public const int CurrentVersion = 1;

    /// <summary>Serializes a <see cref="KanbanBoardLayoutSnapshot"/> using the source-generated <see cref="PlanningJsonContext"/>.</summary>
    public static string Serialize(KanbanBoardLayoutSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return JsonSerializer.Serialize(snapshot, PlanningJsonContext.Default.KanbanBoardLayoutSnapshot);
    }

    /// <summary>Deserializes a <see cref="KanbanBoardLayoutSnapshot"/> without reflection.</summary>
    public static KanbanBoardLayoutSnapshot? Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        return JsonSerializer.Deserialize(json, PlanningJsonContext.Default.KanbanBoardLayoutSnapshot);
    }
}
