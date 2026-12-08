using System;
using System.Collections.Generic;
using AwAUI.Tailwind;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Shared Arc input shell used by text fields, special inputs, pickers, and select triggers:
/// a 1px <c>border-border-strong</c> border on <c>bg-surface</c> with <c>rounded-control</c> corners,
/// optional <see cref="Prefix"/> and <see cref="Suffix"/> slots, and the Arc hover/focus/invalid/disabled/readonly state language.
/// </summary>
public sealed partial class FieldFrame : Component
{
    private static readonly Cva<FieldVariant, ControlSize> Variants = new(
        "inline-flex w-full min-w-0 items-center rounded-control transition-[border-color,background-color,box-shadow] outline-none",
        new Dictionary<FieldVariant, string>
        {
            [FieldVariant.Outline] = "border border-border-strong bg-surface hover:border-foreground focus-within:border-foreground",
            [FieldVariant.Ghost] = "border border-transparent bg-transparent hover:bg-surface-muted focus-within:border-border focus-within:bg-surface",
        },
        new Dictionary<ControlSize, string>
        {
            [ControlSize.Small] = "min-h-[var(--arc-control-sm)] gap-2 px-3 text-[13px]",
            [ControlSize.Medium] = "min-h-[var(--arc-control-md)] gap-2.5 px-3.5 text-sm",
            [ControlSize.Large] = "min-h-[var(--arc-control-lg)] gap-2.5 px-4 text-[15px]",
        });

    /// <summary>Optional content rendered before the main editor (icon, currency, country trigger).</summary>
    public Node? Prefix { get; set; }

    /// <summary>Optional content rendered after the main editor (clear, reveal, unit, chevron).</summary>
    public Node? Suffix { get; set; }

    /// <summary>Control height preset (Small 36px, Medium 44px, Large 50px).</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Visual chrome variant (Outline or Ghost).</summary>
    public FieldVariant Variant { get; set; } = FieldVariant.Outline;

    /// <summary>Highlights the frame border with the danger semantic token.</summary>
    public bool Invalid { get; set; }

    /// <summary>Dims and disables pointer interaction on the frame.</summary>
    public bool Disabled { get; set; }

    /// <summary>Marks the frame as read-only (suppresses hover border emphasis).</summary>
    public bool ReadOnly { get; set; }

    /// <summary>Explicitly marks the frame as focus-active when focus is managed externally.</summary>
    public bool FocusActive { get; set; }

    /// <summary>Additional Tailwind classes merged onto the frame.</summary>
    public string? Class { get; set; }

    /// <summary>Main editor content inside the frame.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Optional element ref forwarded to the frame container.</summary>
    public Ref<Element>? Ref { get; set; }

    /// <summary>Optional pointer-down handler on the frame container.</summary>
    public Action<PointerEvent>? OnPointerDown { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string frameClass = Variants.Of(
            Variant,
            Size,
            TailwindMerge.Cn(
                ReadOnly ? "hover:border-border-strong" : null,
                FocusActive && !Invalid ? "border-foreground" : null,
                Invalid ? "border-danger hover:border-danger focus-within:border-danger" : null,
                Disabled ? "pointer-events-none bg-surface-muted opacity-50" : null,
                Class));

        var content = new NodeList();
        if (Prefix is not null)
        {
            var prefixSlot = new Div { Class = "flex shrink-0 items-center text-secondary", Children = [Prefix] };
            prefixSlot.Attributes["data-slot"] = "arc-field-frame-prefix";
            content.Add(prefixSlot);
        }

        var body = new Div { Class = "flex min-w-0 flex-1 items-center", Children = Children ?? new NodeList() };
        body.Attributes["data-slot"] = "arc-field-frame-content";
        content.Add(body);

        if (Suffix is not null)
        {
            var suffixSlot = new Div { Class = "flex shrink-0 items-center text-secondary", Children = [Suffix] };
            suffixSlot.Attributes["data-slot"] = "arc-field-frame-suffix";
            content.Add(suffixSlot);
        }

        var root = ArcParts.Style(
            new Div
            {
                Ref = Ref,
                OnPointerDown = OnPointerDown,
                Children = content,
            },
            "arc-field-frame",
            frameClass,
            null,
            Rest);

        root.Attributes["data-variant"] = Variant == FieldVariant.Ghost ? "ghost" : "outline";
        root.Attributes["data-size"] = Size switch
        {
            ControlSize.Small => "sm",
            ControlSize.Large => "lg",
            _ => "md",
        };
        if (FocusActive) root.Attributes["data-focus-active"] = "true";
        if (Invalid) root.Attributes["data-invalid"] = "true";
        if (Disabled) root.Attributes["data-disabled"] = "true";
        if (ReadOnly) root.Attributes["data-readonly"] = "true";
        return root;
    }
}
