using System;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;
using UITextArea = AwAUI.UI.TextArea;

namespace AwA.Arc;

/// <summary>Arc multi-line textarea with optional row sizing, max length, and character counter.</summary>
public sealed partial class Textarea : Component
{
    private const string BaseClass =
        "w-full rounded-control border border-border-strong bg-surface p-3 text-sm text-foreground " +
        "transition-[border-color,background-color] outline-none placeholder:text-muted " +
        "hover:border-foreground focus-visible:border-foreground " +
        "disabled:pointer-events-none disabled:cursor-not-allowed disabled:bg-surface-muted disabled:opacity-60";

    private ControllableState<string> _value => field ??= new(StringComparer.Ordinal);

    public string? Value { get; set; }
    public Action<string>? ValueChanged { get; set; }
    public string? Placeholder { get; set; }
    public int Rows { get; set; } = 4;
    public int? MaxLength { get; set; }
    public bool ShowCount { get; set; }
    public bool Invalid { get; set; }
    public bool Disabled { get; set; }
    public bool ReadOnly { get; set; }
    public string? Id { get; set; }
    public string? Class { get; set; }
    public Ref<Element>? Ref { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        int rows = Math.Max(1, Rows);
        int minHeight = rows * 22 + 20;
        string current = _value.Sync(Value is not null, Value ?? "", "", ValueChanged);

        var editor = new UITextArea
        {
            Id = Id,
            Value = current,
            Placeholder = Placeholder,
            Disabled = Disabled,
            ReadOnly = ReadOnly,
            Ref = Ref,
            Role = Role.TextBox,
            Style = "min-height: " + minHeight.ToString(CultureInfo.InvariantCulture) + "px",
        };
        editor.Attributes["data-slot"] = "arc-textarea";
        editor.Attributes["rows"] = rows.ToString(CultureInfo.InvariantCulture);
        if (MaxLength is { } maxLen && maxLen >= 0)
        {
            editor.Attributes["maxlength"] = maxLen.ToString(CultureInfo.InvariantCulture);
        }
        if (Invalid)
        {
            editor.Attributes["aria-invalid"] = "true";
            editor.Attributes["data-invalid"] = "true";
        }
        editor.MergeAttributes(Rest);
        editor.Class = ArcParts.Cn(
            BaseClass,
            Invalid ? "border-danger hover:border-danger focus-visible:border-danger" : null,
            editor.Class.Text,
            ShowCount ? null : Class);

        var existingInput = editor.OnInput;
        int? limit = MaxLength;

        editor.OnInput = e =>
        {
            string text = e.Value;
            bool truncated = false;
            if (limit is { } max && max >= 0 && text.Length > max)
            {
                text = text.Substring(0, max);
                truncated = true;
            }
            _value.Set(text);
            if (truncated)
            {
                Invalidate();
            }
            existingInput?.Invoke(e);
        };

        if (!ShowCount)
        {
            return editor;
        }

        int currentCount = current.Length;
        bool atLimit = MaxLength is { } cap && cap >= 0 && currentCount >= cap;
        string countText = MaxLength is { } limitVal && limitVal >= 0
            ? string.Concat(
                currentCount.ToString(CultureInfo.InvariantCulture),
                " / ",
                limitVal.ToString(CultureInfo.InvariantCulture))
            : currentCount.ToString(CultureInfo.InvariantCulture);

        var counter = new UIText(countText)
        {
            Class = ArcParts.Cn("text-right text-xs tabular-nums", atLimit ? "text-danger" : "text-muted"),
        };
        counter.Attributes["data-slot"] = "arc-textarea-count";

        var container = new Div
        {
            Class = ArcParts.Cn("flex w-full flex-col gap-1.5", Class),
            Children = [editor, counter],
        };
        container.Attributes["data-slot"] = "arc-textarea-wrapper";
        return container;
    }
}
